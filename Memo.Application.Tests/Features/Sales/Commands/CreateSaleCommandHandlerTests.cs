using FluentAssertions;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;
using Memo.Domain.ValueObjects;
using Memo.Application.Features.Sales.Commands;
using Memo.Application.Features.Sales.Commands.Create;
using NSubstitute;

namespace Memo.Application.Tests.Features.Sales.Commands;

public sealed class CreateSaleCommandHandlerTests
{
    private readonly ISaleRepository _saleRepository = Substitute.For<ISaleRepository>();
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly ICustomerRepository _customerRepository = Substitute.For<ICustomerRepository>();
    private readonly ICompanyRepository _companyRepository = Substitute.For<ICompanyRepository>();
    private readonly ISellerRepository _sellerRepository = Substitute.For<ISellerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateSaleCommandHandler _handler;

    public CreateSaleCommandHandlerTests()
    {
        _handler = new CreateSaleCommandHandler(
            _saleRepository,
            _productRepository,
            _customerRepository,
            _companyRepository,
            _sellerRepository,
            _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_ValidCommand_UsesCompanyCommissionPercentage()
    {
        var customer = new Customer(
            "Customer",
            "11222333000181", "21987654321", new Address("01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var company = new Company("Company", 10m);
        var seller = new Seller("Seller", "seller.login", "password");
        var product = new Product("Product", null, 50m, company.Id);
        Sale? addedSale = null;

        _customerRepository.GetByIdAsync(customer.Id, Arg.Any<CancellationToken>()).Returns(customer);
        _companyRepository.GetByIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        _sellerRepository.GetByIdAsync(seller.Id, Arg.Any<CancellationToken>()).Returns(seller);
        _productRepository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        _saleRepository.Add(Arg.Do<Sale>(sale => addedSale = sale))
            .Returns(call => call.Arg<Sale>());

        var command = new CreateSaleCommand(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(product.Id, 2)],
            IsInstallmentPayment: true,
            InstallmentCount: 2,
            FirstInstallmentDueDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            InstallmentIntervalDays: 30,
            InvoiceNumber: "NF-123",
            BillingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        Guid result = await _handler.HandleAsync(command, CancellationToken.None);

        addedSale.Should().NotBeNull();
        addedSale!.Id.Should().Be(result);
        addedSale.Commission.Should().Be(10m);
        addedSale.Amount.Should().Be(100m);
        addedSale.Items.Should().ContainSingle()
            .Which.UnitPrice.Should().Be(product.UnitPrice);
        addedSale.Items.Single().SaleId.Should().Be(result);
        addedSale.Invoice.Should().NotBeNull();
        addedSale.Invoice!.InvoiceNumber.Should().Be("NF-123");
        addedSale.Installments.Should().HaveCount(2);
        addedSale.InstallmentCount.Should().Be(2);
        addedSale.FirstInstallmentDueDate.Should().Be(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));
        addedSale.InstallmentIntervalDays.Should().Be(30);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_MissingCustomer_ThrowsAndDoesNotSave()
    {
        var command = new CreateSaleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(Guid.NewGuid(), 2)]);

        Func<Task> act = async () => await _handler.HandleAsync(command, CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException<Customer>>();
        _saleRepository.DidNotReceive().Add(Arg.Any<Sale>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ProductFromAnotherCompany_ThrowsAndDoesNotSave()
    {
        var customer = new Customer(
            "Customer",
            "11222333000181", "21987654321", new Address("01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var company = new Company("Company", 10m);
        var otherCompany = new Company("Other Company", 5m);
        var seller = new Seller("Seller", "seller.login", "password");
        var product = new Product("Product", null, 50m, otherCompany.Id);

        _customerRepository.GetByIdAsync(customer.Id, Arg.Any<CancellationToken>()).Returns(customer);
        _companyRepository.GetByIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        _sellerRepository.GetByIdAsync(seller.Id, Arg.Any<CancellationToken>()).Returns(seller);
        _productRepository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var command = new CreateSaleCommand(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(product.Id, 1)]);

        Func<Task> act = async () => await _handler.HandleAsync(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Todos os produtos devem pertencer à empresa selecionada.");
        _saleRepository.DidNotReceive().Add(Arg.Any<Sale>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
