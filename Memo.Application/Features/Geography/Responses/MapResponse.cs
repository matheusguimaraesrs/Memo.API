using Memo.Domain.ValueObjects;

namespace Memo.Application.Features.Geography.Responses;

public sealed record MapResponse(string Code, string Name, MapContent Content);

public sealed record ImportMapsResponse(int Municipalities, int WithNeighborhoods);
