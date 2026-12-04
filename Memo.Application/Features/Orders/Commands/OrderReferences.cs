using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Orders.Commands;

internal static class OrderReferences
{
    public static async Task EnsureExistAsync(
        IOrderData data,
        ICustomerRepository customers,
        ICompanyRepository companies,
        ISellerRepository sellers,
        CancellationToken ct)
    {
        if (await customers.GetByIdAsync(data.CustomerId, ct) is null)
            throw new EntityNotFoundException<Customer>();
        if (await companies.GetByIdAsync(data.CompanyId, ct) is null)
            throw new EntityNotFoundException<Company>();
        if (await sellers.GetByIdAsync(data.SellerId, ct) is null)
            throw new EntityNotFoundException<Seller>();
    }

    public static void ApplyPaymentTerms(Order order, IOrderData data) =>
        order.SetPaymentTerms(
            data.InstallmentCount ?? 1,
            data.FirstInstallmentDueDate,
            data.InstallmentIntervalDays ?? 0,
            data.CashDueDate);
}
