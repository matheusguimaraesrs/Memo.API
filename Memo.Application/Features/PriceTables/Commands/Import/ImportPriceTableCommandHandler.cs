using Memo.Application.Common.CQRS;
using Memo.Application.Features.PriceTables.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.PriceTables.Commands.Import;

internal sealed class ImportPriceTableCommandHandler(
    IPriceTablePdfReader reader,
    IPriceTableRepository repository,
    ICompanyRepository companyRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<ImportPriceTableCommand, PriceTableImportResponse>
{
    public async Task<PriceTableImportResponse> HandleAsync(ImportPriceTableCommand request, CancellationToken ct)
    {
        if (await companyRepository.GetByIdAsync(request.CompanyId, ct) is null)
            throw new EntityNotFoundException<Company>();

        ImportedPriceTable imported = reader.Read(request.Content);
        Dictionary<string, Product> activeByCode = (await productRepository.GetByCompanyIdAsync(request.CompanyId, ct))
            .ToDictionary(product => product.Code, StringComparer.OrdinalIgnoreCase);

        // Só quem ainda não está cadastrado pode ficar de fora; os demais acompanham a tabela.
        HashSet<string> excluded = new(request.ExcludedCodes ?? [], StringComparer.OrdinalIgnoreCase);
        excluded.ExceptWith(activeByCode.Keys);
        if (imported.Products.All(item => excluded.Contains(item.Code)))
            throw new DomainException("Mantenha ao menos um produto para importar.");

        // A prévia executa as mesmas regras da importação; só não grava.
        var entries = new List<PriceTableEntry>();
        var products = new List<ImportedProductResponse>();
        foreach (ImportedProduct item in imported.Products)
        {
            if (excluded.Contains(item.Code))
                continue;

            (Guid productId, ImportStatus status) = await SaveProductAsync(
                item, request.CompanyId, activeByCode.GetValueOrDefault(item.Code), ct);
            entries.Add(new PriceTableEntry(productId, item.TierPrices, item.FullLoadPrice));
            products.Add(new ImportedProductResponse(
                item.Code, item.Line, item.Name, item.WeightKg, item.TierPrices, item.FullLoadPrice, status));
        }

        PriceTable? table = await repository.GetByCompanyIdAsync(request.CompanyId, ct);
        var removed = new List<string>();
        if (table is null)
        {
            repository.Add(new PriceTable(
                request.CompanyId, imported.Name, imported.ReferenceMonth, imported.TierStartsKg, entries,
                imported.FullLoadFromKg, imported.HasFullLoad));
        }
        else
        {
            HashSet<Guid> importedIds = entries.Select(entry => entry.ProductId).ToHashSet();
            removed.AddRange(activeByCode.Values
                .Where(product => !importedIds.Contains(product.Id) &&
                    table.Items.Any(item => item.ProductId == product.Id))
                .Select(product => $"{product.Code} · {product.Name}")
                .Order());
            Guid[] addedIds = importedIds.Except(table.Items.Select(item => item.ProductId)).ToArray();
            table.RestoreItems(await repository.GetDeletedItemsAsync(table.Id, addedIds, ct) ?? []);
            table.Update(
                imported.Name, imported.ReferenceMonth, imported.TierStartsKg, entries, imported.FullLoadFromKg,
                imported.HasFullLoad);
        }

        if (request.Apply)
            await unitOfWork.SaveChangesAsync(ct);

        return new PriceTableImportResponse(
            imported.Name,
            imported.ReferenceMonth,
            imported.TierStartsKg,
            products,
            removed,
            imported.Warnings,
            request.Apply,
            imported.FullLoadFromKg,
            imported.HasFullLoad);
    }

    private async Task<(Guid, ImportStatus)> SaveProductAsync(
        ImportedProduct item,
        Guid companyId,
        Product? active,
        CancellationToken ct)
    {
        if (active is not null)
        {
            if (active.Code == item.Code && active.Line == item.Line && active.Name == item.Name &&
                active.WeightKg == item.WeightKg)
                return (active.Id, ImportStatus.UNCHANGED);

            Product tracked = await productRepository.GetByIdAsync(active.Id, ct) ??
                throw new EntityNotFoundException<Product>();
            Apply(tracked, item, companyId);
            return (tracked.Id, ImportStatus.UPDATED);
        }

        Product? deleted = await productRepository.GetDeletedByCodeAsync(companyId, item.Code, ct);
        if (deleted is not null)
        {
            Apply(deleted, item, companyId);
            deleted.Restore();
            return (deleted.Id, ImportStatus.RESTORED);
        }

        var product = new Product(item.Code, item.Line, item.Name, null, item.WeightKg, companyId);
        productRepository.Add(product);
        return (product.Id, ImportStatus.NEW);
    }

    // A descrição digitada no sistema não existe no PDF e é preservada.
    private static void Apply(Product product, ImportedProduct item, Guid companyId) =>
        product.Update(item.Code, item.Line, item.Name, product.Description, item.WeightKg, companyId);
}
