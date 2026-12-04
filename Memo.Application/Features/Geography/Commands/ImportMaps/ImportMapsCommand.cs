using Memo.Application.Common.CQRS;
using Memo.Application.Features.Geography.Responses;

namespace Memo.Application.Features.Geography.Commands.ImportMaps;

public sealed record ImportMapsCommand : IRequest<ImportMapsResponse>;
