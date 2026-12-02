using FluentAssertions;
using Memo.Domain.Entities;
using Memo.Infra.Persistence;
using Memo.Infra.Repositories;
using Memo.Infra.Services;
using Memo.Infra.Tests.DbContext;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Tests.Repositories;

public sealed class CompanyRepositoryTests
{
    private static Company CreateCompany(string name = "test company")
    {
        return new Company(name, 80);
    }

    private static CompanyRepository CreateRepository(AppDbContext context)
    {
        return new CompanyRepository(context, new PaginationService());
    }

    [Fact]
    public async Task Should_Create_Company()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var company = CreateCompany();

        var result = repository.Add(company);
        await context.SaveChangesAsync(CancellationToken.None);

        result.Should().BeSameAs(company);
        var savedCompany = await context.Companies.FindAsync(company.Id);
        savedCompany.Should().NotBeNull();
    }

    [Fact]
    public async Task Should_Return_Company_By_Id()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var company = CreateCompany();

        repository.Add(company);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetByIdAsync(company.Id,  CancellationToken.None);

        result.Should().NotBeNull();
        result!.Id.Should().Be(company.Id);
    }

    [Fact]
    public async Task Should_Return_Null_When_Company_Does_Not_Exist()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);

        var result = await repository.GetByIdAsync(Guid.NewGuid(),  CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Should_Return_Paged_Companies()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        repository.Add(CreateCompany("Zebra"));
        repository.Add(CreateCompany("alpha"));
        repository.Add(CreateCompany("Beta"));
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetPagedAsync(1, 20, CancellationToken.None);
        
        result.Items.Should().HaveCount(3);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.TotalItems.Should().Be(3);
        result.TotalPages.Should().Be(1);
        result.Items.Select(company => company.Name).Should().Equal("alpha", "Beta", "Zebra");
    }

    [Fact]
    public async Task Should_Update_Company()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var company = CreateCompany();

        repository.Add(company);
        await context.SaveChangesAsync(CancellationToken.None);
        
        company.Update("Updated name", 70);
        repository.Update(company);
        await context.SaveChangesAsync(CancellationToken.None);

        var updatedCompany = await repository.GetByIdAsync(company.Id,  CancellationToken.None);
        updatedCompany!.Name.Should().Be(company.Name);
        updatedCompany.CommissionPercentage.Should().Be(company.CommissionPercentage);
    }
    
    [Fact]
    public async Task Should_Soft_Delete_Company()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var company = CreateCompany();
        repository.Add(company);
        await context.SaveChangesAsync(CancellationToken.None);

        repository.Delete(company);
        await context.SaveChangesAsync(CancellationToken.None);

        var deletedCompany = await repository.GetByIdAsync(company.Id,  CancellationToken.None);
        deletedCompany.Should().BeNull();
        deletedCompany = await context.Companies
             .IgnoreQueryFilters()
             .SingleAsync(c => c.Id == company.Id);
         deletedCompany.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Should_Return_Soft_Deleted_Company_For_History()
    {
        await using var context = DbContextFactory.Create();
        var repository = CreateRepository(context);
        var company = CreateCompany();
        repository.Add(company);
        await context.SaveChangesAsync(CancellationToken.None);

        repository.Delete(company);
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await repository.GetByIdIncludingDeletedAsync(company.Id, CancellationToken.None);

        result.Should().NotBeNull();
        result!.IsDeleted.Should().BeTrue();
    }
}