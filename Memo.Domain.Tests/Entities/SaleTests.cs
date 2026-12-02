using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Xunit;

namespace Memo.Domain.Tests.Entities;

public sealed class SaleTests
{
    [Fact]
    public void Constructor_CalculatesAmountAndCommissionFromItems()
    {
        var customerId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var items = new[]
        {
            new SaleItem(productId, 2, 12.50m),
            new SaleItem(Guid.NewGuid(), 1, 5m),
        };

        var sale = new Sale(
            customerId,
            companyId,
            sellerId,
            DateTime.UtcNow,
            TypeSale.SALE,
            items,
            10m);

        sale.Amount.Should().Be(30m);
        sale.Commission.Should().Be(3m);
        sale.Items.Should().HaveCount(2);
        sale.Items.Should().OnlyContain(item => item.SaleId == sale.Id);
    }

    [Fact]
    public void Constructor_FreeSampleHasZeroAmountAndCommission()
    {
        var sale = new Sale(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.FREE_SAMPLE,
            [new SaleItem(Guid.NewGuid(), 3, 12.50m)],
            10m);

        sale.Amount.Should().Be(0m);
        sale.Commission.Should().Be(0m);
        sale.Items.Single().UnitPrice.Should().Be(12.50m);
    }

    [Fact]
    public void CreateInstallmentPlan_DistributesRemainderToLastInstallment()
    {
        Sale sale = CreateSale(amount: 10m);

        IReadOnlyCollection<Installment> installments =
            sale.CreateInstallmentPlan(3, new DateOnly(2026, 1, 31));

        installments.Select(installment => installment.InstallmentValue)
            .Should().Equal(3.33m, 3.33m, 3.34m);
        installments.Sum(installment => installment.InstallmentValue).Should().Be(sale.Amount);
        installments.Select(installment => installment.DueDate)
            .Should().Equal(new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31));
        installments.Should().OnlyContain(installment => installment.SaleId == sale.Id);
    }

    [Fact]
    public void CreateInstallmentPlan_RejectsFreeSample()
    {
        Sale sale = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.FREE_SAMPLE,
            [new SaleItem(Guid.NewGuid(), 1, 10m)],
            10m);

        Action action = () => sale.CreateInstallmentPlan(1, new DateOnly(2026, 1, 1));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateInstallmentPlan_RejectsMoreThanTwelveInstallments()
    {
        Sale sale = CreateSale(amount: 120m);

        Action action = () => sale.CreateInstallmentPlan(13, new DateOnly(2026, 1, 1));

        action.Should().Throw<DomainException>()
            .WithMessage("A quantidade de parcelas deve estar entre 1 e 12.");
    }

    [Fact]
    public void Update_RejectsAmountChangeWhenInstallmentPlanExists()
    {
        Sale sale = CreateSale(amount: 10m);
        sale.CreateInstallmentPlan(2, new DateOnly(2026, 1, 1));

        Action action = () => sale.Update(
            sale.CustomerId,
            sale.CompanyId,
            sale.SellerId,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(Guid.NewGuid(), 1, 11m)],
            10m);

        action.Should().Throw<DomainException>();
        sale.Amount.Should().Be(10m);
    }

    [Fact]
    public void RemoveInstallmentPlan_RejectsPaidInstallments()
    {
        Sale sale = CreateSale(amount: 10m);
        Installment installment = sale.CreateInstallmentPlan(1, new DateOnly(2026, 1, 1)).Single();
        installment.MarkAsPaid(DateTimeOffset.UtcNow);

        Action action = sale.RemoveInstallmentPlan;

        action.Should().Throw<DomainException>();
        sale.Installments.Should().ContainSingle();
    }

    [Fact]
    public void MarkAsUnpaid_ClearsPaidStatus()
    {
        Sale sale = CreateSale(amount: 10m);
        Installment installment = sale.CreateInstallmentPlan(1, new DateOnly(2026, 1, 1)).Single();
        installment.MarkAsPaid(DateTimeOffset.UtcNow);

        installment.MarkAsUnpaid();

        installment.IsPaid.Should().BeFalse();
        installment.PaidAt.Should().BeNull();
    }

    [Fact]
    public void MarkAsUnpaid_RejectsInstallmentThatIsAlreadyUnpaid()
    {
        Sale sale = CreateSale(amount: 10m);
        Installment installment = sale.CreateInstallmentPlan(1, new DateOnly(2026, 1, 1)).Single();

        Action action = installment.MarkAsUnpaid;

        action.Should().Throw<DomainException>()
            .WithMessage("A parcela não está marcada como paga.");
    }

    [Fact]
    public void EnsureCanBeDeleted_RejectsSaleWithPaidInstallments()
    {
        Sale sale = CreateSale(amount: 10m);
        Installment installment = sale.CreateInstallmentPlan(1, new DateOnly(2026, 1, 1)).Single();
        installment.MarkAsPaid(DateTimeOffset.UtcNow);

        Action action = sale.EnsureCanBeDeleted;

        action.Should().Throw<DomainException>();
    }

    private static Sale CreateSale(decimal amount) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        DateTime.UtcNow,
        TypeSale.SALE,
        [new SaleItem(Guid.NewGuid(), 1, amount)],
        10m);
}
