using FluentAssertions;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Xunit;

namespace Memo.Domain.Tests.Entities;

public sealed class ProductTests
{
    private static Product CreateProduct(
        string name = "Test product",
        string description = "Test description",
        decimal weightKg = 25m,
        Guid? companyId = null,
        string code = "245",
        string line = "FARINHA 25kg")
    {
        return new Product(
            code,
            line,
            name,
            description,
            weightKg,
            companyId ?? Guid.NewGuid());
    }

    [Fact]
    public void Create_WithValidParameters()
    {
        Guid companyId = Guid.NewGuid();

        Product product = CreateProduct(companyId: companyId);

        product.Id.Should().NotBeEmpty();
        product.Name.Should().Be("Test product");
        product.Description.Should().Be("Test description");
        product.WeightKg.Should().Be(25m);
        product.Code.Should().Be("245");
        product.Line.Should().Be("FARINHA 25kg");
        product.CompanyId.Should().Be(companyId);
        product.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
        product.UpdatedAt.Should().BeNull();
        product.UpdatedBy.Should().BeNull();
        product.IsDeleted.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithInvalidName(string? name)
    {
        Action action = () => CreateProduct(name: name!);

        action.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithOptionalDescription(string? description)
    {
        Product product = CreateProduct(description: description!);

        product.Description.Should().Be(description);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithInvalidWeight(int weightKg)
    {
        Action action = () => CreateProduct(weightKg: weightKg);

        action.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("", "5kg")]
    [InlineData("1", "  ")]
    public void Create_WithMissingCodeOrLine(string code, string line)
    {
        Action action = () => CreateProduct(code: code, line: line);

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_WithEmptyCompanyId()
    {
        Action action = () => CreateProduct(companyId: Guid.Empty);

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_WithValidParameters()
    {
        Product product = CreateProduct();
        Guid companyId = Guid.NewGuid();

        product.Update("2", "5kg", "Updated product", "Updated description", 2.2m, companyId);

        product.Name.Should().Be("Updated product");
        product.Description.Should().Be("Updated description");
        product.WeightKg.Should().Be(2.2m);
        product.CompanyId.Should().Be(companyId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Update_WithInvalidName(string? name)
    {
        Product product = CreateProduct();

        Action action = () => product.Update(
            "2",
            "5kg",
            name!,
            "Updated description",
            25m,
            Guid.NewGuid());

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void SoftDelete_WithValidParameters()
    {
        Product product = CreateProduct();
        var auditable = (IAuditable)product;

        auditable.SoftDelete("admin");

        product.IsDeleted.Should().BeTrue();
        product.DeletedBy.Should().Be("admin");
        product.DeletedAt.Should().NotBeNull();
        product.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }
}
