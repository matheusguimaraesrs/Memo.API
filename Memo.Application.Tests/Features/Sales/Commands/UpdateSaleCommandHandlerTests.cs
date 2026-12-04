using Memo.Application.Tests;
using FluentAssertions;
using Memo.Application.Features.Sales.Commands;
using Memo.Application.Features.Sales.Commands.Update;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Sales.Commands;

public sealed class UpdateSaleCommandHandlerTests
{
    private readonly ISaleRepository _saleRepository = Substitute.For<ISaleRepository>();
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly IPriceTableRepository _priceTableRepository = Substitute.For<IPriceTableRepository>();
    private readonly ICustomerRepository _customerRepository = Substitute.For<ICustomerRepository>();
    private readonly ICompanyRepository _companyRepository = Substitute.For<ICompanyRepository>();
    private readonly ISellerRepository _sellerRepository = Substitute.For<ISellerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task HandleAsync_ExistingItem_PreservesHistoricalUnitPrice()
    {
        var customer = new Customer(
            "Customer",
            "11222333000181", "21987654321", new Memo.Domain.ValueObjects.Address(
                "01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var company = new Company("Company", 10m);
        var seller = new Seller("Seller", "seller.login", "password");
        SaleItem item = TestSaleItem.Create(25m);
        Guid productId = item.ProductId;
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [item],
            company.CommissionPercentage);
        Sale? updatedSale = null;

        _saleRepository.GetByIdAsync(sale.Id, Arg.Any<CancellationToken>()).Returns(sale);
        _saleRepository.Update(Arg.Do<Sale>(value => updatedSale = value))
            .Returns(call => call.Arg<Sale>());
        _customerRepository.GetByIdAsync(customer.Id, Arg.Any<CancellationToken>()).Returns(customer);
        _companyRepository.GetByIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        _sellerRepository.GetByIdAsync(seller.Id, Arg.Any<CancellationToken>()).Returns(seller);

        var handler = new UpdateSaleCommandHandler(
            _saleRepository,
            _productRepository,
            _priceTableRepository,
            _customerRepository,
            _companyRepository,
            _sellerRepository,
            Substitute.For<IOrderRepository>(), _unitOfWork);
        var command = new UpdateSaleCommand(
            sale.Id,
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(productId, 3)],
            CashDueDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        Guid result = await handler.HandleAsync(command, CancellationToken.None);

        result.Should().Be(sale.Id);
        updatedSale.Should().NotBeNull();
        updatedSale!.Items.Single().UnitPrice.Should().Be(25m);
        updatedSale.Amount.Should().Be(75m);
        updatedSale.Commission.Should().Be(7.5m);
        updatedSale.Invoice.Should().NotBeNull();
        updatedSale.Installments.Should().ContainSingle();
        await _productRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_CashPayment_RegistersInvoiceAndCreatesOneInstallment()
    {
        Sale sale = CreateSaleWithPlan(out Customer customer, out Company company, out Seller seller, out Guid productId);
        ConfigureReferences(sale, customer, company, seller);
        var handler = CreateHandler();
        var command = new UpdateSaleCommand(
            sale.Id,
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(productId, 1)],
            IsInstallmentPayment: false,
            CashDueDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        await handler.HandleAsync(command, CancellationToken.None);

        sale.Installments.Should().ContainSingle();
        sale.Invoice.Should().NotBeNull();
        sale.InstallmentCount.Should().Be(1);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_InstallmentPayment_CannotReplacePlanWithPaidInstallments()
    {
        Sale sale = CreateSaleWithPlan(out Customer customer, out Company company, out Seller seller, out Guid productId);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 12, 10));
        sale.Installments.First().MarkAsPaid(DateTimeOffset.UtcNow);
        ConfigureReferences(sale, customer, company, seller);
        var handler = CreateHandler();
        var command = new UpdateSaleCommand(
            sale.Id,
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(productId, 1)],
            IsInstallmentPayment: true,
            InstallmentCount: 3,
            FirstInstallmentDueDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            InstallmentIntervalDays: 30,
            InvoiceNumber: "NF-123",
            BillingDate: new DateOnly(2020, 12, 10));

        Func<Task> act = async () => await handler.HandleAsync(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Não é possível alterar a forma de pagamento com parcelas pagas.");
        sale.Installments.Should().HaveCount(2);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ExistingInvoice_CannotChangeInvoiceDetails()
    {
        Sale sale = CreateSaleWithPlan(out Customer customer, out Company company, out Seller seller, out Guid productId);
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 12, 10));
        ConfigureReferences(sale, customer, company, seller);
        var handler = CreateHandler();
        var command = new UpdateSaleCommand(
            sale.Id,
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(productId, 1)],
            InvoiceNumber: "NF-456",
            BillingDate: new DateOnly(2020, 12, 10));

        Func<Task> act = async () => await handler.HandleAsync(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Os dados de uma nota fiscal já registrada não podem ser alterados.");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_InstallmentPayment_RegistersInvoiceAndCreatesInstallments()
    {
        var customer = new Customer(
            "Customer",
            "11222333000181", "21987654321", new Memo.Domain.ValueObjects.Address(
                "01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var company = new Company("Company", 10m);
        var seller = new Seller("Seller", "seller.login", "password");
        SaleItem item = TestSaleItem.Create(25m);
        Guid productId = item.ProductId;
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [item],
            company.CommissionPercentage);
        ConfigureReferences(sale, customer, company, seller);
        var handler = CreateHandler();
        var command = new UpdateSaleCommand(
            sale.Id,
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(productId, 1)],
            IsInstallmentPayment: true,
            InstallmentCount: 2,
            FirstInstallmentDueDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            InstallmentIntervalDays: 14,
            InvoiceNumber: "NF-456",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        await handler.HandleAsync(command, CancellationToken.None);

        sale.Invoice.Should().NotBeNull();
        sale.Invoice!.InvoiceNumber.Should().Be("NF-456");
        sale.Installments.Should().HaveCount(2);
        sale.InstallmentCount.Should().Be(2);
        sale.FirstInstallmentDueDate.Should().Be(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));
        sale.InstallmentIntervalDays.Should().Be(14);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private UpdateSaleCommandHandler CreateHandler() =>
        new(
            _saleRepository,
            _productRepository,
            _priceTableRepository,
            _customerRepository,
            _companyRepository,
            _sellerRepository,
            Substitute.For<IOrderRepository>(),
            _unitOfWork);

    private void ConfigureReferences(Sale sale, Customer customer, Company company, Seller seller)
    {
        _saleRepository.GetByIdAsync(sale.Id, Arg.Any<CancellationToken>()).Returns(sale);
        _saleRepository.Update(Arg.Any<Sale>()).Returns(call => call.Arg<Sale>());
        _customerRepository.GetByIdAsync(customer.Id, Arg.Any<CancellationToken>()).Returns(customer);
        _companyRepository.GetByIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        _sellerRepository.GetByIdAsync(seller.Id, Arg.Any<CancellationToken>()).Returns(seller);
    }

    private static Sale CreateSaleWithPlan(
        out Customer customer,
        out Company company,
        out Seller seller,
        out Guid productId)
    {
        customer = new Customer(
            "Customer",
            "11222333000181", "21987654321", new Memo.Domain.ValueObjects.Address(
                "01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        company = new Company("Company", 10m);
        seller = new Seller("Seller", "seller.login", "password");
        SaleItem item = TestSaleItem.Create(25m);
        productId = item.ProductId;
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [item],
            company.CommissionPercentage);
        sale.ConfigurePaymentTerms(
            2,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            30);
        return sale;
    }
}
