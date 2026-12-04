using Memo.Domain.Common;
using Memo.Domain.Exceptions;
using Memo.Domain.ValueObjects;

namespace Memo.Domain.Entities;

/// <summary>Mapa importado do IBGE: o estado, dividido em municípios, ou um município.</summary>
public sealed class MapDrawing : AuditableEntity
{
    /// <summary>Código do estado (2 dígitos) ou do município (7 dígitos) no IBGE.</summary>
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public MapContent Content { get; private set; } = null!;

    private MapDrawing() { }

    public MapDrawing(string code, string name, MapContent content)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("O código do mapa é obrigatório.");

        Code = code;
        Replace(name, content);
    }

    public void Replace(string name, MapContent content)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do mapa é obrigatório.");
        if (content is null || content.Shapes.Count == 0)
            throw new DomainException("O mapa não possui regiões.");

        Name = name;
        Content = content;
    }
}
