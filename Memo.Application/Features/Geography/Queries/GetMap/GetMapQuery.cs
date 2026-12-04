using Memo.Application.Common.CQRS;
using Memo.Application.Features.Geography.Responses;

namespace Memo.Application.Features.Geography.Queries.GetMap;

public sealed record GetMapQuery(string Code) : IRequest<MapResponse>;
