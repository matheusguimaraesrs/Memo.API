using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;
using Memo.Application.Features.Sales.Commands;

namespace Memo.Application.Features.Sales.Commands.Update;

internal sealed class UpdateSaleCommandHandler(
    ISaleRepository repository,
    IProductRepository productRepository,
    IPriceTableRepository priceTableRepository,
    ICustomerRepository customerRepository,
    ICompanyRepository companyRepository,
    ISellerRepository sellerRepository,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateSaleCommand, Guid>
{
    public async Task<Guid> HandleAsync(UpdateSaleCommand request, CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.Id, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();
        if (sale.Invoice is not null &&
            (sale.Invoice.InvoiceNumber != request.InvoiceNumber?.Trim() ||
                sale.Invoice.BillingDate != request.BillingDate))
        {
            throw new DomainException("Os dados de uma nota fiscal já registrada não podem ser alterados.");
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
            ct,
            request.CompanyId == sale.CompanyId ? sale.Items : null);

        sale.Update(
            request.CustomerId,
            request.CompanyId,
            request.SellerId,
            request.SaleDate,
            request.TypeSale,
            items,
            company.CommissionPercentage,
            request.IsFullLoad);

        bool wantsInstallmentPayment = request.IsInstallmentPayment ??
            (request.InstallmentCount.HasValue
                ? request.InstallmentCount.Value > 1
                : sale.InstallmentCount > 1);
        int installmentCount = request.InstallmentCount ??
            (wantsInstallmentPayment ? sale.InstallmentCount : 1);
        DateOnly? firstInstallmentDueDate = wantsInstallmentPayment
            ? request.FirstInstallmentDueDate ?? sale.FirstInstallmentDueDate
            : null;
        int installmentIntervalDays = request.InstallmentIntervalDays ??
            (wantsInstallmentPayment ? sale.InstallmentIntervalDays : 0);
        DateOnly? cashDueDate = wantsInstallmentPayment || request.TypeSale == TypeSale.FREE_SAMPLE
            ? null
            : request.CashDueDate ?? sale.CashDueDate;

        sale.ConfigurePaymentTerms(
            installmentCount,
            firstInstallmentDueDate,
            installmentIntervalDays,
            cashDueDate,
            request.BillingDate ?? sale.Invoice?.BillingDate);
        if (request.TypeSale == TypeSale.SALE && sale.Invoice is null)
        {
            sale.RegisterInvoice(
                request.InvoiceNumber ?? throw new DomainException("O número da nota fiscal é obrigatório."),
                request.BillingDate ?? throw new DomainException("A data de faturamento é obrigatória."));
        }

        repository.Update(sale);
        (await orderRepository.GetBySaleIdAsync(sale.Id, ct))?.SyncWith(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
