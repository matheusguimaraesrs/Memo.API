using FluentAssertions;
using Memo.Application.Features.Sales.Commands;
using Memo.Application.Features.Sales.Commands.Create;
using Memo.Application.Features.Sales.Commands.Update;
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
            [new SaleItemInput(Guid.NewGuid(), 0)],
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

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
    public void Validate_SaleWithoutInvoice_ReturnsValidationErrors()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: false,
            CashDueDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.InvoiceNumber));
        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.BillingDate));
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
            [],
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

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
            InstallmentCount: 3,
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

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
            InstallmentIntervalDays: 30,
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.InstallmentCount) &&
            error.ErrorMessage == "A quantidade de parcelas deve estar entre 1 e 12.");
    }

    [Fact]
    public void Validate_CashPaymentBeforeBillingDate_ReturnsValidationError()
    {
        DateOnly billingDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: false,
            CashDueDate: billingDate.AddDays(-1),
            InvoiceNumber: "NF-123",
            BillingDate: billingDate);

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.CashDueDate) &&
            error.ErrorMessage == "A data do pagamento não pode ser anterior à data de faturamento.");
    }

    [Fact]
    public void Validate_CashPaymentOnBillingDate_IsValid()
    {
        DateOnly billingDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: false,
            CashDueDate: billingDate,
            InvoiceNumber: "NF-123",
            BillingDate: billingDate);

        var result = new CreateSaleValidator().Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_UpdateCashPaymentBeforeBillingDate_ReturnsValidationError()
    {
        DateOnly billingDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var command = new UpdateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: false,
            CashDueDate: billingDate.AddDays(-1),
            InvoiceNumber: "NF-123",
            BillingDate: billingDate);

        var result = new UpdateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(UpdateSaleCommand.CashDueDate) &&
            error.ErrorMessage == "A data do pagamento não pode ser anterior à data de faturamento.");
    }

    [Fact]
    public void Validate_UpdateSaleWithoutInvoice_ReturnsValidationErrors()
    {
        var command = new UpdateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: false,
            CashDueDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));

        var result = new UpdateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(UpdateSaleCommand.InvoiceNumber));
        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(UpdateSaleCommand.BillingDate));
    }

    [Fact]
    public void Validate_InstallmentPaymentOnBillingDate_IsValid()
    {
        DateOnly billingDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: true,
            InstallmentCount: 2,
            FirstInstallmentDueDate: billingDate,
            InstallmentIntervalDays: 30,
            InvoiceNumber: "NF-123",
            BillingDate: billingDate);

        var result = new CreateSaleValidator().Validate(command);

        result.IsValid.Should().BeTrue();
    }
}
