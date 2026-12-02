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
    ICustomerRepository customerRepository,
    ICompanyRepository companyRepository,
    ISellerRepository sellerRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateSaleCommand, Guid>
{
    public async Task<Guid> HandleAsync(CreateSaleCommand request, CancellationToken ct)
    {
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
            ct);
        Sale sale = new Sale(
            request.CustomerId,
            request.CompanyId,
            request.SellerId,
            request.SaleDate,
            request.TypeSale,
            items,
            company.CommissionPercentage);

        int installmentCount = request.InstallmentCount ?? 1;
        DateOnly? cashDueDate = request.TypeSale == TypeSale.SALE && installmentCount == 1
            ? request.CashDueDate ?? DateOnly.FromDateTime(request.SaleDate)
            : null;
        sale.ConfigurePaymentTerms(
            installmentCount,
            request.FirstInstallmentDaysAfterBilling ?? 0,
            request.InstallmentIntervalDays ?? 0,
            cashDueDate);

        repository.Add(sale);
        await unitOfWork.SaveChangesAsync(ct);

        return sale.Id;
    }
}
