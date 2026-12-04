using System.IO.Compression;
using System.Net.Http.Json;
using System.Text.Json;
using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Infra.Services.Maps;

/// <summary>
/// Baixa do IBGE os municípios do Rio de Janeiro e os bairros publicados no Censo 2022.
/// São apenas arquivos públicos: nada sobre os clientes sai do sistema.
/// </summary>
internal sealed class IbgeMapSource(HttpClient httpClient) : IMapSource
{
    private const string StateCode = "33";
    private const string StateName = "Rio de Janeiro";
    private const string MunicipalityNamesUrl =
        $"https://servicodados.ibge.gov.br/api/v1/localidades/estados/{StateCode}/municipios";
    private const string MunicipalityMeshUrl =
        $"https://servicodados.ibge.gov.br/api/v3/malhas/estados/{StateCode}" +
        "?formato=application/vnd.geo%2Bjson&intrarregiao=municipio&qualidade=intermediaria";
    private const string NeighborhoodsUrl =
        "https://geoftp.ibge.gov.br/organizacao_do_territorio/malhas_territoriais/" +
        "malhas_de_setores_censitarios__divisoes_intramunicipais/censo_2022/bairros/shp/UF/RJ_bairros_CD2022.zip";

    public async Task<IReadOnlyList<SourceMap>> DownloadAsync(CancellationToken ct)
    {
        try
        {
            Municipality[] municipalities =
                await httpClient.GetFromJsonAsync<Municipality[]>(MunicipalityNamesUrl, JsonSerializerOptions.Web, ct)
                ?? throw new FormatException("Lista de municípios vazia.");
            using JsonDocument mesh = JsonDocument.Parse(await httpClient.GetByteArrayAsync(MunicipalityMeshUrl, ct));
            byte[] neighborhoods = await httpClient.GetByteArrayAsync(NeighborhoodsUrl, ct);

            return Build(
                StateName,
                municipalities.ToDictionary(item => item.Id.ToString(), item => item.Nome),
                ReadMesh(mesh.RootElement),
                ReadNeighborhoods(neighborhoods));
        }
        catch (Exception exception) when (!ct.IsCancellationRequested &&
            exception is HttpRequestException or TaskCanceledException or JsonException
                or FormatException or InvalidDataException or KeyNotFoundException)
        {
            throw new ExternalServiceException("Não foi possível baixar os mapas do IBGE. Tente novamente.", exception);
        }
    }

    internal static IReadOnlyList<SourceMap> Build(
        string stateName,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<GeoPoint>>> mesh,
        IReadOnlyList<ShapefileRecord> neighborhoods)
    {
        GeoArea[] municipalities = mesh
            .Select(item => new GeoArea(names[item.Key], item.Key, null, item.Value))
            .ToArray();
        ILookup<string, ShapefileRecord> byMunicipality = neighborhoods.ToLookup(record => record.Attributes["CD_MUN"]);

        List<SourceMap> maps = [new(StateCode, stateName, MapProjection.Draw(municipalities, hasNeighborhoods: false))];
        foreach (GeoArea municipality in municipalities)
        {
            string code = municipality.Code!;
            GeoArea[] areas = byMunicipality[code]
                .Select(record =>
                {
                    string name = record.Attributes["NM_BAIRRO"];
                    return new GeoArea(name, null, code == RioZones.CityCode ? RioZones.Of(name) : null, record.Rings);
                })
                .ToArray();
            // Sem bairros publicados, o mapa da cidade é o próprio contorno do município.
            maps.Add(new SourceMap(code, municipality.Name, areas.Length > 0
                ? MapProjection.Draw(areas, hasNeighborhoods: true)
                : MapProjection.Draw([municipality], hasNeighborhoods: false)));
        }

        return maps;
    }

    private static Dictionary<string, IReadOnlyList<IReadOnlyList<GeoPoint>>> ReadMesh(JsonElement root)
    {
        Dictionary<string, IReadOnlyList<IReadOnlyList<GeoPoint>>> mesh = [];
        foreach (JsonElement feature in root.GetProperty("features").EnumerateArray())
        {
            JsonElement geometry = feature.GetProperty("geometry");
            JsonElement coordinates = geometry.GetProperty("coordinates");
            IEnumerable<JsonElement> polygons = geometry.GetProperty("type").GetString() == "MultiPolygon"
                ? coordinates.EnumerateArray()
                : [coordinates];

            mesh[feature.GetProperty("properties").GetProperty("codarea").GetString()!] = polygons
                .SelectMany(polygon => polygon.EnumerateArray())
                .Select(ring => (IReadOnlyList<GeoPoint>)ring.EnumerateArray()
                    .Select(point => new GeoPoint(point[0].GetDouble(), point[1].GetDouble()))
                    .ToArray())
                .ToArray();
        }

        return mesh;
    }

    private static IReadOnlyList<ShapefileRecord> ReadNeighborhoods(byte[] zip)
    {
        using ZipArchive archive = new(new MemoryStream(zip), ZipArchiveMode.Read);

        byte[] Entry(string extension)
        {
            ZipArchiveEntry entry = archive.Entries.FirstOrDefault(item =>
                item.Name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException($"O arquivo do IBGE não contém {extension}.");
            using Stream stream = entry.Open();
            using MemoryStream content = new();
            stream.CopyTo(content);
            return content.ToArray();
        }

        return Shapefile.Read(Entry(".shp"), Entry(".dbf"));
    }

    private sealed record Municipality(long Id, string Nome);
}
