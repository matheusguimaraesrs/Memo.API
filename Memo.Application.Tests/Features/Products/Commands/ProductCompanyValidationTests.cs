using FluentAssertions;
using Memo.Application.Features.Products.Commands.Create;
using Memo.Application.Features.Products.Commands.Update;

namespace Memo.Application.Tests.Features.Products.Commands;

public sealed class ProductCompanyValidationTests
{
    [Fact]
    public void CreateValidator_MissingCompany_ReturnsValidationError()
    {
        var result = new CreateProductValidator()
            .Validate(new CreateProductCommand("1", "5kg", "Produto", null, 25m, null));

        result.Errors.Should().ContainSingle(error =>
            error.PropertyName == nameof(CreateProductCommand.CompanyId) &&
            error.ErrorMessage == "A empresa é obrigatória.");
    }

    [Fact]
    public void UpdateValidator_MissingCompany_ReturnsValidationError()
    {
        var result = new UpdateProductValidator()
            .Validate(new UpdateProductCommand(Guid.NewGuid(), "1", "5kg", "Produto", null, 25m, null));

        result.Errors.Should().ContainSingle(error =>
            error.PropertyName == nameof(UpdateProductCommand.CompanyId) &&
            error.ErrorMessage == "A empresa é obrigatória.");
    }
}
