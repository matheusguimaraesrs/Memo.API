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
        string? line,
        CancellationToken ct)
    {
        IQueryable<Product> query = context.Products.AsNoTracking();

        if (companyId.HasValue)
            query = query.Where(product => product.CompanyId == companyId.Value);

        if (!string.IsNullOrWhiteSpace(line))
        {
            string normalizedLine = line.Trim().ToLower();
            query = query.Where(product => product.Line.ToLower() == normalizedLine);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(product =>
                product.Code.ToLower().Contains(term) ||
                product.Line.ToLower().Contains(term) ||
                product.Name.ToLower().Contains(term) ||
                (product.Description != null && product.Description.ToLower().Contains(term)));
        }

        query = query
            .OrderBy(product => product.Line.ToLower())
            .ThenBy(product => product.Name.ToLower())
            .ThenBy(product => product.Id);

        return await pagination.PaginateAsync(query, page, pageSize, ct);
    }

    public async Task<IReadOnlyList<string>> GetLinesAsync(Guid? companyId, CancellationToken ct)
    {
        List<string> lines = await context.Products
            .AsNoTracking()
            .Where(product => companyId == null || product.CompanyId == companyId)
            .Select(product => product.Line)
            .Distinct()
            .ToListAsync(ct);

        // O filtro ignora maiúsculas e minúsculas, então a lista também.
        return lines
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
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

    public async Task<IReadOnlyList<Product>> GetByCompanyIdAsync(Guid companyId, CancellationToken ct) =>
        await context.Products
            .AsNoTracking()
            .Where(product => product.CompanyId == companyId)
            .ToListAsync(ct);

    public Task<bool> CodeExistsAsync(Guid companyId, string code, Guid? ignoredProductId, CancellationToken ct)
    {
        string normalizedCode = code.Trim().ToLower();
        return context.Products.AnyAsync(
            product => product.CompanyId == companyId &&
                product.Id != ignoredProductId &&
                product.Code.ToLower() == normalizedCode,
            ct);
    }

    public Task<Product?> GetDeletedByCodeAsync(Guid companyId, string code, CancellationToken ct)
    {
        string normalizedCode = code.Trim().ToLower();
        return context.Products
            .IgnoreQueryFilters()
            .Where(product => product.IsDeleted && product.CompanyId == companyId &&
                product.Code.ToLower() == normalizedCode)
            .OrderByDescending(product => product.DeletedAt)
            .FirstOrDefaultAsync(ct);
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