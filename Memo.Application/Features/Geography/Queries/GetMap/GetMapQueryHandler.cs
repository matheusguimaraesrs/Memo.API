using Memo.Application.Common.CQRS;
using Memo.Application.Features.Geography.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Geography.Queries.GetMap;

internal sealed class GetMapQueryHandler(IMapDrawingRepository repository)
    : IRequestHandler<GetMapQuery, MapResponse>
{
    public async Task<MapResponse> HandleAsync(GetMapQuery request, CancellationToken ct)
    {
        MapDrawing drawing = await repository.GetByCodeAsync(request.Code, ct)
            ?? throw new EntityNotFoundException<MapDrawing>();

        return new MapResponse(drawing.Code, drawing.Name, drawing.Content);
    }
}
