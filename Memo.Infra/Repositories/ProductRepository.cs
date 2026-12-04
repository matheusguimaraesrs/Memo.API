using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Memo.Infra.Services;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class ProductRepository(AppDbContext context, IPaginationService pagination) : IProductRepository
{
    public async Task<PagedList<Product>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        Guid? companyId,
        CancellationToken ct)
    {
        IQueryable<Product> query = context.Products.AsNoTracking();

        if (companyId.HasValue)
            query = query.Where(product => product.CompanyId == companyId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(product =>
                product.Name.ToLower().Contains(term) ||
                (product.Description != null && product.Description.ToLower().Contains(term)));
        }

        query = query
            .OrderBy(product => product.Name.ToLower())
            .ThenBy(product => product.Id);

        return await pagination.PaginateAsync(query, page, pageSize, ct);
    }

    public async Task<IReadOnlyList<Product>> GetByIdsIncludingDeletedAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct) =>
        await context.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(product => ids.Contains(product.Id))
            .ToListAsync(ct);

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await context.Products
            .FirstOrDefaultAsync(product => product.Id == id, ct);
    }

    public Product Add(Product product)
    {
        context.Products.Add(product);
        return product;
    }

    public Product Update(Product product)
    {
        context.Products.Update(product);
        return product;
    }

    public Product Delete(Product product)
    {
        context.Products.Remove(product);
        return product;
    }
}