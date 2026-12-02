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
    ICustomerRepository customerRepository,
    ICompanyRepository companyRepository,
    ISellerRepository sellerRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateSaleCommand, Guid>
{
    public async Task<Guid> HandleAsync(UpdateSaleCommand request, CancellationToken ct)
    {
        Sale? sale = await repository.GetByIdAsync(request.Id, ct);
        if (sale is null)
            throw new EntityNotFoundException<Sale>();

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
            ct,
            request.CompanyId == sale.CompanyId ? sale.Items : null);

        sale.Update(
            request.CustomerId,
            request.CompanyId,
            request.SellerId,
            request.SaleDate,
            request.TypeSale,
            items,
            company.CommissionPercentage);

        bool wantsInstallmentPayment = request.IsInstallmentPayment ??
            (request.InstallmentCount.HasValue
                ? request.InstallmentCount.Value > 1
                : sale.InstallmentCount > 1);
        int installmentCount = request.InstallmentCount ??
            (wantsInstallmentPayment ? sale.InstallmentCount : 1);
        int firstInstallmentDays = request.FirstInstallmentDaysAfterBilling ??
            sale.FirstInstallmentDaysAfterBilling;
        int installmentIntervalDays = request.InstallmentIntervalDays ??
            (wantsInstallmentPayment ? sale.InstallmentIntervalDays : 0);
        DateOnly? cashDueDate = wantsInstallmentPayment || request.TypeSale == TypeSale.FREE_SAMPLE
            ? null
            : request.CashDueDate ??
                sale.CashDueDate ??
                sale.Invoice?.BillingDate ??
                DateOnly.FromDateTime(request.SaleDate);

        sale.ConfigurePaymentTerms(
            installmentCount,
            firstInstallmentDays,
            installmentIntervalDays,
            cashDueDate);

        repository.Update(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
