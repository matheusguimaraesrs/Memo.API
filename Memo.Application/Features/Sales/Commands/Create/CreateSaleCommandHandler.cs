using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;
using Memo.Application.Features.Sales.Commands;

namespace Memo.Application.Features.Sales.Commands.Create;

internal sealed class CreateSaleCommandHandler(
    ISaleRepository repository,
    IProductRepository productRepository,
    IPriceTableRepository priceTableRepository,
    ICustomerRepository customerRepository,
    ICompanyRepository companyRepository,
    ISellerRepository sellerRepository,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateSaleCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateSaleCommand request, CancellationToken ct)
    {
        // Ao faturar um pedido, a venda e a baixa do pedido são gravadas juntas.
        Order? order = null;
        if (request.OrderId is Guid orderId)
        {
            order = await orderRepository.GetByIdAsync(orderId, ct) ?? throw new EntityNotFoundException<Order>();
            order.EnsureOpen();
        }

        Customer? customer = await customerRepository.GetByIdAsync(request.CustomerId, ct);
        Company? company = await companyRepository.GetByIdAsync(request.CompanyId, ct);
        Seller? seller = await sellerRepository.GetByIdAsync(request.SellerId, ct);

        if (customer is null)
            throw new EntityNotFoundException<Customer>();
        if (company is null)
            throw new EntityNotFoundException<Company>();
        if (seller is null)
            throw new EntityNotFoundException<Seller>();

        List<SaleItem> items = await SaleItemFactory.CreateAsync(
            request.Items,
            request.CompanyId,
            productRepository,
            priceTableRepository,
            ct);
        Sale sale = new Sale(
            request.CustomerId,
            request.CompanyId,
            request.SellerId,
            request.SaleDate,
            request.TypeSale,
            items,
            company.CommissionPercentage,
            request.IsFullLoad);

        int installmentCount = request.InstallmentCount ?? 1;
        DateOnly? cashDueDate = request.TypeSale == TypeSale.SALE && installmentCount == 1
            ? request.CashDueDate
            : null;
        sale.ConfigurePaymentTerms(
            installmentCount,
            request.FirstInstallmentDueDate,
            request.InstallmentIntervalDays ?? 0,
            cashDueDate,
            request.BillingDate);
        if (request.TypeSale == TypeSale.SALE)
        {
            sale.RegisterInvoice(
                request.InvoiceNumber ?? throw new DomainException("O número da nota fiscal é obrigatório."),
                request.BillingDate ?? throw new DomainException("A data de faturamento é obrigatória."));
        }

        repository.Add(sale);
        order?.MarkBilled(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
