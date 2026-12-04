using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class MapDrawingRepository(AppDbContext context) : IMapDrawingRepository
{
    public Task<MapDrawing?> GetByCodeAsync(string code, CancellationToken ct) =>
        context.MapDrawings.AsNoTracking().FirstOrDefaultAsync(drawing => drawing.Code == code, ct);

    public async Task<IReadOnlyList<MapDrawing>> GetAllAsync(CancellationToken ct) =>
        await context.MapDrawings.ToListAsync(ct);

    public MapDrawing Add(MapDrawing drawing)
    {
        context.MapDrawings.Add(drawing);
        return drawing;
    }
}
