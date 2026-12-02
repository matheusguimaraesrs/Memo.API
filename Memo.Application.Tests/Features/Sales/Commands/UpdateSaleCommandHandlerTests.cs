using FluentAssertions;
using Memo.Application.Features.Sales.Commands;
using Memo.Application.Features.Sales.Commands.Update;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Sales.Commands;

public sealed class UpdateSaleCommandHandlerTests
{
    private readonly ISaleRepository _saleRepository = Substitute.For<ISaleRepository>();
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly ICustomerRepository _customerRepository = Substitute.For<ICustomerRepository>();
    private readonly ICompanyRepository _companyRepository = Substitute.For<ICompanyRepository>();
    private readonly ISellerRepository _sellerRepository = Substitute.For<ISellerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task HandleAsync_ExistingItem_PreservesHistoricalUnitPrice()
    {
        var customer = new Customer(
            "Customer",
            new Memo.Domain.ValueObjects.Address(
                "01001000", "100", "Main Street", "Downtown", "São Paulo", BrazilianState.SP));
        var company = new Company("Company", 10m);
        var seller = new Seller("Seller", "seller.login", "password");
        Guid productId = Guid.NewGuid();
        var sale = new Sale(
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItem(productId, 1, 25m)],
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
            _customerRepository,
            _companyRepository,
            _sellerRepository,
            _unitOfWork);
        var command = new UpdateSaleCommand(
            sale.Id,
            customer.Id,
            company.Id,
            seller.Id,
            DateTime.UtcNow,
            TypeSale.SALE,
            [new SaleItemInput(productId, 3)]);

        Guid result = await handler.HandleAsync(command, CancellationToken.None);

        result.Should().Be(sale.Id);
        updatedSale.Should().NotBeNull();
        updatedSale!.Items.Single().UnitPrice.Should().Be(25m);
        updatedSale.Amount.Should().Be(75m);
        updatedSale.Commission.Should().Be(7.5m);
        await _productRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
