using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Sales.Commands;

internal static class SaleItemFactory
{
    public static async Task<List<SaleItem>> CreateAsync(
        IReadOnlyCollection<SaleItemInput> inputs,
        Guid companyId,
        IProductRepository productRepository,
        CancellationToken ct)
    {
        var items = new List<SaleItem>(inputs.Count);
        foreach (SaleItemInput input in inputs)
        {
            Product? product = await productRepository.GetByIdAsync(input.ProductId, ct);
            if (product is null)
                throw new EntityNotFoundException<Product>();
            if (product.CompanyId != companyId)
                throw new DomainException("Todos os produtos devem pertencer à empresa selecionada.");

            items.Add(new SaleItem(product.Id, input.Quantity, product.UnitPrice));
        }

        return items;
    }
}
