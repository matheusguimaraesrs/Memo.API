using Memo.Domain.ValueObjects;

namespace Memo.Domain.Common;

public sealed record SourceMap(string Code, string Name, MapContent Content);

/// <summary>Origem pública dos limites territoriais. Nenhum dado do sistema é enviado a ela.</summary>
public interface IMapSource
{
    Task<IReadOnlyList<SourceMap>> DownloadAsync(CancellationToken ct);
}
