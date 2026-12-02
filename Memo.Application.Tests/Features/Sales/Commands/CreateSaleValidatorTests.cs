using FluentAssertions;
using Memo.Application.Features.Sales.Commands;
using Memo.Application.Features.Sales.Commands.Create;
using Memo.Domain.Enums;

namespace Memo.Application.Tests.Features.Sales.Commands;

public sealed class CreateSaleValidatorTests
{
    [Fact]
    public void Validate_SaleWithZeroQuantity_ReturnsValidationError()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 0)]);

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == "Items[0].Quantity" &&
            error.ErrorMessage == "A quantidade deve ser maior que zero.");
    }

    [Fact]
    public void Validate_FreeSampleWithZeroAmount_IsValid()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.FREE_SAMPLE,
            [new SaleItemInput(Guid.NewGuid(), 1)]);

        var result = new CreateSaleValidator().Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithoutItems_ReturnsValidationError()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            []);

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.Items) &&
            error.ErrorMessage == "A venda deve possuir pelo menos um item.");
    }

    [Fact]
    public void Validate_InstallmentPlanWithoutPaymentTerms_ReturnsValidationError()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: true,
            InstallmentCount: 3);

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.IsInstallmentPayment) &&
            error.ErrorMessage == "Informe a forma de pagamento e os dados do parcelamento corretamente.");
    }

    [Fact]
    public void Validate_MoreThanTwelveInstallments_ReturnsValidationError()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: true,
            InstallmentCount: 13,
            FirstInstallmentDaysAfterBilling: 0,
            InstallmentIntervalDays: 30);

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.InstallmentCount) &&
            error.ErrorMessage == "A quantidade de parcelas deve estar entre 1 e 12.");
    }
}
