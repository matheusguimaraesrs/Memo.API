using Memo.Application.Common.CQRS;
using Memo.Application.Features.Sales.Commands;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Orders.Commands.Update;

internal sealed class UpdateOrderCommandHandler(
    IOrderRepository repository,
    IProductRepository productRepository,
    IPriceTableRepository priceTableRepository,
    ICustomerRepository customerRepository,
    ICompanyRepository companyRepository,
    ISellerRepository sellerRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateOrderCommand, Guid>
{
    public async Task<Guid> HandleAsync(UpdateOrderCommand request, CancellationToken ct)
    {
        Order order = await repository.GetByIdAsync(request.Id, ct) ?? throw new EntityNotFoundException<Order>();
        order.EnsureOpen();
        await OrderReferences.EnsureExistAsync(request, customerRepository, companyRepository, sellerRepository, ct);
        // O pedido não fixa preços: os itens sempre acompanham a tabela vigente.
        List<SaleItem> lines = await SaleItemFactory.CreateAsync(
            request.Items, request.CompanyId, productRepository, priceTableRepository, ct);

        order.Update(
            request.CustomerId, request.CompanyId, request.SellerId, request.OrderDate, request.TypeSale,
            lines, request.IsFullLoad);
        OrderReferences.ApplyPaymentTerms(order, request);

        await unitOfWork.SaveChangesAsync(ct);
        return order.Id;
    }
}
