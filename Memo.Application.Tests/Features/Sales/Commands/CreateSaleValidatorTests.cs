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
    public void Validate_CashPaymentWithTodayDueDate_ReturnsValidationError()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: false,
            CashDueDate: DateOnly.FromDateTime(DateTime.UtcNow),
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.CashDueDate) &&
            error.ErrorMessage == "A data do pagamento à vista deve ser futura.");
    }

    [Fact]
    public void Validate_CashPaymentWithFutureDueDate_IsValid()
    {
        DateOnly tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: false,
            CashDueDate: tomorrow,
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        var result = new CreateSaleValidator().Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_UpdateCashPaymentWithTodayDueDate_ReturnsValidationError()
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
            CashDueDate: DateOnly.FromDateTime(DateTime.UtcNow),
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        var result = new UpdateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(UpdateSaleCommand.CashDueDate) &&
            error.ErrorMessage == "A data do pagamento à vista deve ser futura.");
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
    public void Validate_InstallmentPaymentWithTodayFirstDueDate_ReturnsValidationError()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 1)],
            IsInstallmentPayment: true,
            InstallmentCount: 2,
            FirstInstallmentDueDate: DateOnly.FromDateTime(DateTime.UtcNow),
            InstallmentIntervalDays: 30,
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        var result = new CreateSaleValidator().Validate(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(CreateSaleCommand.FirstInstallmentDueDate) &&
            error.ErrorMessage == "A data da primeira parcela deve ser futura.");
    }
}
