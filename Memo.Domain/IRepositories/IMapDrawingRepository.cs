using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface IMapDrawingRepository
{
    Task<MapDrawing?> GetByCodeAsync(string code, CancellationToken ct);
    Task<IReadOnlyList<MapDrawing>> GetAllAsync(CancellationToken ct);
    MapDrawing Add(MapDrawing drawing);
}
