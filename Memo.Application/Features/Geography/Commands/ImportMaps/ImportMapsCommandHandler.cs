using Memo.Application.Common.CQRS;
using Memo.Application.Features.Geography.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Geography.Commands.ImportMaps;

internal sealed class ImportMapsCommandHandler(
    IMapSource source,
    IMapDrawingRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<ImportMapsCommand, ImportMapsResponse>
{
    public async Task<ImportMapsResponse> HandleAsync(ImportMapsCommand request, CancellationToken ct)
    {
        IReadOnlyList<SourceMap> maps = await source.DownloadAsync(ct);
        Dictionary<string, MapDrawing> existing =
            (await repository.GetAllAsync(ct)).ToDictionary(drawing => drawing.Code);

        foreach (SourceMap map in maps)
        {
            if (existing.TryGetValue(map.Code, out MapDrawing? drawing))
                drawing.Replace(map.Name, map.Content);
            else
                repository.Add(new MapDrawing(map.Code, map.Name, map.Content));
        }

        await unitOfWork.SaveChangesAsync(ct);

        // O código do município tem 7 dígitos; o do estado, 2.
        SourceMap[] municipalities = maps.Where(map => map.Code.Length == 7).ToArray();
        return new ImportMapsResponse(
            municipalities.Length,
            municipalities.Count(map => map.Content.HasNeighborhoods));
    }
}
