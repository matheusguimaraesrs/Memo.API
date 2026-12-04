using Memo.Application.Common.CQRS;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Queries.GetSalesRankings;

/// <summary>Rankings das vendas faturadas no ano corrente.</summary>
internal sealed class GetSalesRankingsQueryHandler(
    ISaleRepository saleRepository,
    ICompanyRepository companyRepository,
    ICustomerRepository customerRepository,
    IProductRepository productRepository)
    : IRequestHandler<GetSalesRankingsQuery, SalesRankingsResponse>
{
    private const int TopCount = 5;

    public async Task<SalesRankingsResponse> HandleAsync(GetSalesRankingsQuery request, CancellationToken ct)
    {
        int year = BusinessCalendar.Today.Year;
        IReadOnlyList<Sale> sales = await saleRepository.GetBilledBetweenWithItemsAsync(
            new DateOnly(year, 1, 1),
            new DateOnly(year, 12, 31),
            ct);
        if (sales.Count == 0)
            return new SalesRankingsResponse(year, [], [], []);

        (Guid Id, decimal Amount)[] companies = Rank(sales, sale => sale.CompanyId);
        (Guid Id, decimal Amount)[] customers = Rank(sales, sale => sale.CustomerId);
        var products = sales
            .SelectMany(sale => sale.Items)
            .GroupBy(item => item.ProductId)
            .Select(group => (
                Id: group.Key,
                Units: group.Sum(item => item.Quantity),
                Amount: group.Sum(item => item.Quantity * item.UnitPrice)))
            .OrderByDescending(product => product.Amount)
            .ThenBy(product => product.Id)
            .ToArray();

        Dictionary<Guid, string> companyNames = (await companyRepository.GetByIdsIncludingDeletedAsync(
                companies.Select(company => company.Id).ToArray(), ct))
            .ToDictionary(company => company.Id, company => company.Name);
        Dictionary<Guid, string> customerNames = (await customerRepository.GetByIdsAsync(
                customers.Select(customer => customer.Id).ToArray(), ct))
            .ToDictionary(customer => customer.Id, customer => customer.Name);
        Dictionary<Guid, string> productNames = (await productRepository.GetByIdsIncludingDeletedAsync(
                products.Select(product => product.Id).ToArray(), ct))
            .ToDictionary(product => product.Id, product => product.Name);

        return new SalesRankingsResponse(
            year,
            // Empresas: participação na receita total. Clientes: participação entre os maiores.
            ToShares(companies, companyNames, sales.Sum(sale => sale.Amount)),
            ToShares(customers, customerNames, customers.Take(TopCount).Sum(customer => customer.Amount)),
            products
                .Select(product => new ProductRankingResponse(
                    product.Id,
                    productNames.GetValueOrDefault(product.Id),
                    product.Units,
                    product.Amount))
                .ToArray());
    }

    private static (Guid Id, decimal Amount)[] Rank(IEnumerable<Sale> sales, Func<Sale, Guid> key) =>
        sales
            .GroupBy(key)
            .Select(group => (Id: group.Key, Amount: group.Sum(sale => sale.Amount)))
            .OrderByDescending(entry => entry.Amount)
            .ThenBy(entry => entry.Id)
            .ToArray();

    private static RevenueShareResponse[] ToShares(
        IEnumerable<(Guid Id, decimal Amount)> ranking,
        IReadOnlyDictionary<Guid, string> names,
        decimal total) =>
        ranking
            .Take(TopCount)
            .Select(entry => new RevenueShareResponse(
                entry.Id,
                names.GetValueOrDefault(entry.Id),
                entry.Amount,
                total == 0 ? 0 : Math.Round(entry.Amount / total, 4)))
            .ToArray();
}
