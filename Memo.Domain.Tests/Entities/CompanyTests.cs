using FluentAssertions;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Xunit;

namespace Memo.Domain.Tests.Entities;

public sealed class CompanyTests
{
    private static Company CreateCompany(string name = "test name")
    {
        return new Company(name, 80);
    }
    
    [Fact]
    public void Create_WithValidParameters()
    {
        Company company = CreateCompany();

        company.Should().NotBeNull();
        company.Id.Should().NotBeEmpty();
        company.Name.Should().Be("test name");
        company.CommissionPercentage.Should().Be(80);
        
        //Audit tests
        company.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
        company.UpdatedBy.Should().BeNull();
        company.UpdatedAt.Should().BeNull();
        company.IsDeleted.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithInvalidParameters(string? invalidName)
    {
        Action action = () => CreateCompany(invalidName!);
        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_WithValidParameters()
    {
        Company company = CreateCompany();
        company.Update("New Name", 70);

        company.Name.Should().Be("New Name");
        company.CommissionPercentage.Should().Be(70);
    }

    [Theory]
    [InlineData("")]
    [InlineData("    ")]
    [InlineData(null)]
    public void Upadate_WithInvalidParameters(string? invalidName)
    {
        Company company = CreateCompany();

        Action action = () => company.Update(invalidName!, 70);
        action.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Create_WithInvalidCommission(int commission)
    {
        Action action = () => new Company("test name", commission);
        action.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Update_WithInvalidCommission(int commission)
    {
        Company company = CreateCompany();

        Action action = () => company.Update("New Name", commission);

        action.Should().Throw<DomainException>();
        company.CommissionPercentage.Should().Be(80);
    }

    [Fact]
    public void SoftDelete_WithValidParameters()
    {
        Company company = CreateCompany();

        string admin = "admin";
        var auditable = (IAuditable)company;
        
        auditable.SoftDelete(admin);

        company.IsDeleted.Should().BeTrue();
        company.DeletedBy.Should().Be(admin);
        company.DeletedAt.Should().NotBeNull();
        company.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }
}