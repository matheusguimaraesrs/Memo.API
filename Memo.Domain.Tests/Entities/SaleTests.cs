using Memo.Domain.Tests;
using FluentAssertions;
using Memo.Domain.Common;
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
        var items = new[]
        {
            TestSaleItem.Create(12.50m, 2),
            TestSaleItem.Create(5m, 1),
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
            [TestSaleItem.Create(12.50m, 3)],
            10m);

        sale.Amount.Should().Be(0m);
        sale.Commission.Should().Be(0m);
        sale.Items.Single().UnitPrice.Should().Be(12.50m);
    }

    [Fact]
    public void RegisterInvoice_GeneratesReceivablesFromFixedFirstDueDateAndInterval()
    {
        Sale sale = CreateSale(amount: 10m);
        DateOnly firstDueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        sale.ConfigurePaymentTerms(3, firstDueDate, 7);
        Invoice invoice = sale.RegisterInvoice("NF-123", DateOnly.FromDateTime(DateTime.UtcNow));

        IReadOnlyCollection<Installment> installments = sale.Installments;
        invoice.InvoiceNumber.Should().Be("NF-123");
        invoice.SaleId.Should().Be(sale.Id);

        installments.Select(installment => installment.InstallmentValue)
            .Should().Equal(3.33m, 3.33m, 3.34m);
        installments.Sum(installment => installment.InstallmentValue).Should().Be(sale.Amount);
        installments.Select(installment => installment.DueDate)
            .Should().Equal(firstDueDate, firstDueDate.AddDays(7), firstDueDate.AddDays(14));
        installments.Should().OnlyContain(installment => installment.SaleId == sale.Id);
    }

    [Fact]
    public void CommissionOf_SplitsTheCommissionAcrossInstallmentsWithoutLosingCents()
    {
        Sale sale = CreateSale(amount: 10m);
        sale.ConfigurePaymentTerms(3, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1), 7);
        sale.RegisterInvoice("NF-123", DateOnly.FromDateTime(DateTime.UtcNow));

        decimal[] shares = sale.Installments
            .OrderBy(installment => installment.InstallmentNumber)
            .Select(sale.CommissionOf)
            .ToArray();

        shares.Sum().Should().Be(sale.Commission);
        shares.Should().OnlyContain(share => Math.Abs(share - sale.Commission / 3) < 0.01m);
    }

    [Fact]
    public void ConfigurePaymentTerms_DoesNotCreateReceivablesBeforeInvoice()
    {
        Sale sale = CreateSale(amount: 10m);
        DateOnly firstDueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        sale.ConfigurePaymentTerms(2, firstDueDate, 7);

        sale.Installments.Should().BeEmpty();
        sale.InstallmentCount.Should().Be(2);
        sale.FirstInstallmentDueDate.Should().Be(firstDueDate);
        sale.InstallmentIntervalDays.Should().Be(7);
    }

    [Fact]
    public void IsPaid_RequiresAtLeastOneInstallmentAndAllInstallmentsPaid()
    {
        Sale sale = CreateSale(amount: 10m);
        sale.IsPaid.Should().BeFalse();

        sale.ConfigurePaymentTerms(
            2,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            7);
        sale.RegisterInvoice("NF-123", DateOnly.FromDateTime(DateTime.UtcNow));
        Installment[] installments = sale.Installments.ToArray();

        sale.IsPartiallyPaid.Should().BeFalse();
        installments[0].MarkAsPaid(DateTimeOffset.UtcNow);
        sale.IsPartiallyPaid.Should().BeTrue();
        sale.IsPaid.Should().BeFalse();

        installments[1].MarkAsPaid(DateTimeOffset.UtcNow);
        sale.IsPartiallyPaid.Should().BeFalse();
        sale.IsPaid.Should().BeTrue();
    }

    [Fact]
    public void IsOverdue_OnlyIncludesUnpaidInstallmentsPastTheirDueDate()
    {
        DateOnly today = BusinessCalendar.Today;
        DateOnly billingDate = today.AddDays(-2);
        Sale sale = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            billingDate.ToDateTime(new TimeOnly(12, 0)),
            TypeSale.SALE,
            [TestSaleItem.Create(10m, 1)],
            10m);
        sale.ConfigurePaymentTerms(2, billingDate, 1, minimumPaymentDate: billingDate);
        sale.RegisterInvoice("NF-123", billingDate);
        Installment[] installments = sale.Installments.ToArray();

        sale.IsOverdue.Should().BeTrue();
        installments[0].MarkAsPaid(DateTimeOffset.UtcNow);
        sale.IsPartiallyPaid.Should().BeTrue();
        sale.IsOverdue.Should().BeTrue();

        installments[1].MarkAsPaid(DateTimeOffset.UtcNow);

        sale.IsPaid.Should().BeTrue();
        sale.IsOverdue.Should().BeFalse();
    }

    [Fact]
    public void IsOverdue_ClearsWhenOverdueInstallmentIsPaidAndRemainingAreNotOverdue()
    {
        DateOnly today = BusinessCalendar.Today;
        DateOnly billingDate = today.AddDays(-2);
        Sale sale = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            billingDate.ToDateTime(new TimeOnly(12, 0)),
            TypeSale.SALE,
            [TestSaleItem.Create(10m, 1)],
            10m);
        sale.ConfigurePaymentTerms(2, billingDate, 3, minimumPaymentDate: billingDate);
        sale.RegisterInvoice("NF-123", billingDate);
        Installment[] installments = sale.Installments.ToArray();

        sale.IsOverdue.Should().BeTrue();
        installments[0].MarkAsPaid(DateTimeOffset.UtcNow);

        sale.IsPartiallyPaid.Should().BeTrue();
        sale.IsOverdue.Should().BeFalse();
    }

    [Fact]
    public void IsOverdue_IsFalseOnTheDueDate()
    {
        DateOnly today = BusinessCalendar.Today;
        Sale sale = CreateSale(amount: 10m);
        sale.ConfigurePaymentTerms(1, null, 0, today, today);
        sale.RegisterInvoice("NF-123", today);

        sale.IsOverdue.Should().BeFalse();
    }

    [Fact]
    public void RegisterInvoice_UsesFixedCashDueDateInsteadOfBillingDate()
    {
        Sale sale = CreateSale(amount: 25m);
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        DateOnly dueDate = today.AddDays(1);
        sale.ConfigurePaymentTerms(1, null, 0, dueDate);

        sale.RegisterInvoice("EXT/25-A", today);

        sale.Installments.Should().ContainSingle()
            .Which.DueDate.Should().Be(dueDate);
        sale.Installments.Single().InstallmentValue.Should().Be(25m);
    }

    [Fact]
    public void ConfigurePaymentTerms_AllowsCashDueDateOnSaleDate()
    {
        Sale sale = CreateSale(amount: 25m);
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);

        Action action = () => sale.ConfigurePaymentTerms(1, null, 0, today);

        action.Should().NotThrow();
        sale.CashDueDate.Should().Be(today);
    }

    [Fact]
    public void ConfigurePaymentTerms_RejectsCashDueDateBeforeSaleDate()
    {
        Sale sale = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [TestSaleItem.Create(25m, 1)],
            10m);

        Action action = () => sale.ConfigurePaymentTerms(
            1,
            null,
            0,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1));

        action.Should().Throw<DomainException>()
            .WithMessage("A data do pagamento não pode ser anterior à data de faturamento.");
    }

    [Fact]
    public void RegisterInvoice_AllowsDueDateAfterHistoricalBillingDate()
    {
        DateOnly billingDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        Sale sale = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            billingDate.ToDateTime(new TimeOnly(12, 0)),
            TypeSale.SALE,
            [TestSaleItem.Create(25m, 1)],
            10m);
        DateOnly dueDate = billingDate.AddDays(1);
        sale.ConfigurePaymentTerms(1, null, 0, dueDate, billingDate);

        sale.RegisterInvoice("NF-123", billingDate);

        sale.Installments.Should().ContainSingle()
            .Which.DueDate.Should().Be(dueDate);
    }

    [Fact]
    public void RegisterInvoice_RejectsFreeSample()
    {
        Sale sale = new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.FREE_SAMPLE,
            [TestSaleItem.Create(10m, 1)],
            10m);

        Action action = () => sale.RegisterInvoice("NF-123", new DateOnly(2020, 1, 1));

        action.Should().Throw<DomainException>();
    }

    [Fact]
    public void ConfigurePaymentTerms_RejectsMoreThanTwelveInstallments()
    {
        Sale sale = CreateSale(amount: 120m);

        Action action = () => sale.ConfigurePaymentTerms(13, null, 1);

        action.Should().Throw<DomainException>()
            .WithMessage("A quantidade de parcelas deve estar entre 1 e 12.");
    }

    [Fact]
    public void Update_RejectsAmountChangeWhenInstallmentHasBeenPaid()
    {
        Sale sale = CreateSale(amount: 10m);
        sale.ConfigurePaymentTerms(
            2,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            7);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 1, 1));
        Installment installment = sale.Installments.First();
        installment.MarkAsPaid(DateTimeOffset.UtcNow);

        Action action = () => sale.Update(
            sale.CustomerId,
            sale.CompanyId,
            sale.SellerId,
            DateTime.UtcNow,
            TypeSale.SALE,
            [TestSaleItem.Create(11m, 1)],
            10m);

        action.Should().Throw<DomainException>();
        sale.Amount.Should().Be(10m);
    }

    [Fact]
    public void RemoveInstallmentPlan_RejectsPaidInstallments()
    {
        Sale sale = CreateSale(amount: 10m);
        sale.ConfigurePaymentTerms(
            2,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            7);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 1, 1));
        Installment installment = sale.Installments.First();
        installment.MarkAsPaid(DateTimeOffset.UtcNow);

        Action action = () => sale.RemoveInstallmentPlan(
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));

        action.Should().Throw<DomainException>();
        sale.Installments.Should().HaveCount(2);
    }

    [Fact]
    public void MarkAsUnpaid_ClearsPaidStatus()
    {
        Sale sale = CreateSale(amount: 10m);
        ConfigureCashPayment(sale);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 1, 1));
        Installment installment = sale.Installments.Single();
        installment.MarkAsPaid(DateTimeOffset.UtcNow);

        installment.MarkAsUnpaid();

        installment.IsPaid.Should().BeFalse();
        installment.PaidAt.Should().BeNull();
    }

    [Fact]
    public void MarkAsUnpaid_RejectsInstallmentThatIsAlreadyUnpaid()
    {
        Sale sale = CreateSale(amount: 10m);
        ConfigureCashPayment(sale);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 1, 1));
        Installment installment = sale.Installments.Single();

        Action action = installment.MarkAsUnpaid;

        action.Should().Throw<DomainException>()
            .WithMessage("A parcela não está marcada como paga.");
    }

    [Fact]
    public void EnsureCanBeDeleted_RejectsSaleWithPaidInstallments()
    {
        Sale sale = CreateSale(amount: 10m);
        ConfigureCashPayment(sale);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 1, 1));
        Installment installment = sale.Installments.Single();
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
        [TestSaleItem.Create(amount, 1)],
        10m);

    private static void ConfigureCashPayment(Sale sale) =>
        sale.ConfigurePaymentTerms(
            1,
            null,
            0,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));
}
