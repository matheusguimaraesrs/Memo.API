using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Infra.Repositories;
using Memo.Infra.Services;
using Memo.Infra.Tests.DbContext;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Tests.Repositories;

public sealed class SaleRepositoryTests
{
    [Fact]
    public async Task Should_Persist_And_Soft_Delete_Installment_Plan()
    {
        await using var context = DbContextFactory.Create();
        var repository = new SaleRepository(context, new PaginationService());
        var sale = new Sale(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(Guid.NewGuid(), 1, 10m)],
            10m);

        repository.Add(sale);
        await context.SaveChangesAsync(CancellationToken.None);

        sale.CreateInstallmentPlan(2, new DateOnly(2026, 12, 10));
        repository.Update(sale);
        context.ChangeTracker.DetectChanges();
        context.ChangeTracker.Entries<Installment>()
            .Should().OnlyContain(entry => entry.State == EntityState.Added);
        await context.SaveChangesAsync(CancellationToken.None);

        Sale? loadedSale = await repository.GetByIdAsync(sale.Id, CancellationToken.None);
        loadedSale.Should().NotBeNull();
        loadedSale!.Installments.Should().HaveCount(2);
        loadedSale.Installments.Sum(installment => installment.InstallmentValue)
            .Should().Be(sale.Amount);

        loadedSale.RemoveInstallmentPlan();
        repository.Update(loadedSale);
        await context.SaveChangesAsync(CancellationToken.None);

        List<Installment> deletedInstallments = await context.Installments
            .IgnoreQueryFilters()
            .Where(installment => installment.SaleId == sale.Id)
            .ToListAsync();
        deletedInstallments.Should().HaveCount(2);
        deletedInstallments.Should().OnlyContain(installment => installment.IsDeleted);
    }
}
