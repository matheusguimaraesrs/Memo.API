using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.PriceTables.Commands.Save;

internal sealed class SavePriceTableCommandHandler(
    IPriceTableRepository repository,
    ICompanyRepository companyRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<SavePriceTableCommand, Guid>
{
    public async Task<Guid> HandleAsync(SavePriceTableCommand request, CancellationToken ct)
    {
        if (await companyRepository.GetByIdAsync(request.CompanyId, ct) is null)
            throw new EntityNotFoundException<Company>();

        HashSet<Guid> productIds = (await productRepository.GetByCompanyIdAsync(request.CompanyId, ct))
            .Select(product => product.Id)
            .ToHashSet();
        if (request.Items.Any(item => !productIds.Contains(item.ProductId)))
            throw new DomainException("Todos os produtos da tabela devem pertencer à empresa.");

        PriceTableEntry[] entries = request.Items
            .Select(item => new PriceTableEntry(item.ProductId, item.TierPrices, item.FullLoadPrice))
            .ToArray();
        PriceTable? table = await repository.GetByCompanyIdAsync(request.CompanyId, ct);
        if (table is null)
        {
            table = repository.Add(new PriceTable(
                request.CompanyId, request.Name, request.ReferenceMonth, request.TierStartsKg, entries, request.FullLoadFromKg,
                request.HasFullLoad));
        }
        else
        {
            Guid[] addedProductIds = entries
                .Select(entry => entry.ProductId)
                .Except(table.Items.Select(item => item.ProductId))
                .ToArray();
            table.RestoreItems(await repository.GetDeletedItemsAsync(table.Id, addedProductIds, ct) ?? []);
            table.Update(request.Name, request.ReferenceMonth, request.TierStartsKg, entries, request.FullLoadFromKg,
                request.HasFullLoad);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return table.Id;
    }
}
