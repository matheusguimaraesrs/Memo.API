using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Orders.Commands.Create;

internal sealed class CreateOrderCommandHandler(
    IOrderRepository repository,
    IProductRepository productRepository,
    IPriceTableRepository priceTableRepository,
    ICustomerRepository customerRepository,
    ICompanyRepository companyRepository,
    ISellerRepository sellerRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateOrderCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateOrderCommand request, CancellationToken ct)
    {
        await OrderReferences.EnsureExistAsync(request, customerRepository, companyRepository, sellerRepository, ct);
        List<SaleItem> lines = await SaleItemFactory.CreateAsync(
            request.Items, request.CompanyId, productRepository, priceTableRepository, ct);

        var order = new Order(
            request.CustomerId, request.CompanyId, request.SellerId, request.OrderDate, request.TypeSale,
            lines, request.IsFullLoad);
        OrderReferences.ApplyPaymentTerms(order, request);

        repository.Add(order);
        await unitOfWork.SaveChangesAsync(ct);
        return order.Id;
    }
}
