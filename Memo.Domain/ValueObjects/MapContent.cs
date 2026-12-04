namespace Memo.Domain.ValueObjects;

/// <summary>Região desenhada num mapa: um município ou um bairro, já projetado em coordenadas de tela.</summary>
/// <param name="Code">Código do município no IBGE; nulo para bairros.</param>
/// <param name="X">Ponto interno da região, onde um rótulo pode apontar.</param>
public sealed record MapShape(string Name, string? Code, string? Zone, string Path, double X, double Y);

public sealed record MapZone(string Name, double X, double Y);

public sealed record MapContent(
    string ViewBox,
    IReadOnlyList<MapShape> Shapes,
    IReadOnlyList<string> Outlines,
    IReadOnlyList<MapZone> Zones,
    bool HasNeighborhoods);
