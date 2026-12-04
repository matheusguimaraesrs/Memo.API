using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Memo.Infra.Services;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class CompanyRepository(AppDbContext context, IPaginationService pagination) : ICompanyRepository
{
    public async Task<PagedList<Company>> GetPagedAsync(int page, int pageSize, CancellationToken ct)
    {
        IQueryable<Company> query = context.Companies
            .AsNoTracking()
            .OrderBy(company => company.Name.ToLower())
            .ThenBy(company => company.Id);

        return await pagination.PaginateAsync(query, page, pageSize, ct);
    }

    public async Task<IReadOnlyList<Company>> GetByIdsIncludingDeletedAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct) =>
        await context.Companies
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(company => ids.Contains(company.Id))
            .ToListAsync(ct);

    public async Task<Company?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await context.Companies
            .FirstOrDefaultAsync(company => company.Id == id, ct);
    }

    public async Task<Company?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken ct)
    {
        return await context.Companies
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(company => company.Id == id, ct);
    }

    public Task<Company?> GetDeletedByNameAsync(string name, CancellationToken ct)
    {
        string normalizedName = name.Trim().ToLower();
        return context.Companies
            .IgnoreQueryFilters()
            .Where(company => company.IsDeleted && company.Name.Trim().ToLower() == normalizedName)
            .OrderByDescending(company => company.DeletedAt)
            .FirstOrDefaultAsync(ct);
    }

    public Company Add(Company company)
    {
        context.Companies.Add(company);
        return company;
    }

    public Company Update(Company company)
    {
        context.Companies.Update(company);
        return company;
    }

    public Company Delete(Company company)
    {
        context.Companies.Remove(company);
        return company;
    }
}