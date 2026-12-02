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

        bool hasInstallmentPlan = sale.Installments.Count > 0;
        bool wantsInstallmentPlan = request.IsInstallmentPayment ?? hasInstallmentPlan;
        Installment? firstInstallment = sale.Installments
            .OrderBy(installment => installment.InstallmentNumber)
            .FirstOrDefault();
        int? installmentCount = request.InstallmentCount ??
            (wantsInstallmentPlan ? sale.Installments.Count : null);
        DateOnly? firstDueDate = request.FirstDueDate ??
            (wantsInstallmentPlan ? firstInstallment?.DueDate : null);
        decimal updatedAmount = request.TypeSale == TypeSale.FREE_SAMPLE
            ? 0m
            : items.Sum(item => item.Quantity * item.UnitPrice);
        bool planSettingsChanged = hasInstallmentPlan && wantsInstallmentPlan &&
            (installmentCount != sale.Installments.Count ||
             firstDueDate != firstInstallment?.DueDate);
        bool replacePlan = hasInstallmentPlan &&
            (!wantsInstallmentPlan || planSettingsChanged || updatedAmount != sale.Amount);

        if (replacePlan)
            sale.RemoveInstallmentPlan();

        sale.Update(
            request.CustomerId,
            request.CompanyId,
            request.SellerId,
            request.SaleDate,
            request.TypeSale,
            items,
            company.CommissionPercentage);

        if (wantsInstallmentPlan && (!hasInstallmentPlan || replacePlan))
        {
            if (!installmentCount.HasValue || !firstDueDate.HasValue)
                throw new DomainException("Informe a quantidade de parcelas e o primeiro vencimento.");

            sale.CreateInstallmentPlan(installmentCount.Value, firstDueDate.Value);
        }

        repository.Update(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
