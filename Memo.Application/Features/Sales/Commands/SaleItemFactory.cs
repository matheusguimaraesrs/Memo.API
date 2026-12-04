using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;
using Memo.Domain.ValueObjects;

namespace Memo.Application.Features.Sales.Commands;

internal static class SaleItemFactory
{
    public static async Task<List<SaleItem>> CreateAsync(
        IReadOnlyCollection<SaleItemInput> inputs,
        Guid companyId,
        IProductRepository productRepository,
        IPriceTableRepository priceTableRepository,
        CancellationToken ct,
        IReadOnlyCollection<SaleItem>? existingItems = null)
    {
        var existing = existingItems?
            .GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.First());
        var items = new List<SaleItem>(inputs.Count);
        PriceTable? priceTable = null;
        foreach (SaleItemInput input in inputs)
        {
            // Produtos que já estavam na venda mantêm os dados e preços gravados nela.
            if (existing is not null && existing.TryGetValue(input.ProductId, out SaleItem? recorded))
            {
                items.Add(recorded.WithQuantity(input.Quantity));
                continue;
            }

            Product? product = await productRepository.GetByIdAsync(input.ProductId, ct);
            if (product is null)
                throw new EntityNotFoundException<Product>();
            if (product.CompanyId != companyId)
                throw new DomainException("Todos os produtos devem pertencer à empresa selecionada.");

            priceTable ??= await priceTableRepository.GetByCompanyIdAsync(companyId, ct) ??
                throw new DomainException("A empresa selecionada não possui tabela de preços.");
            PriceSchedule schedule = priceTable.FindSchedule(product.Id) ??
                throw new DomainException($"O produto {product.Name} não possui preço na tabela da empresa.");

            items.Add(new SaleItem(product, input.Quantity, schedule));
        }

        return items;
    }
}
