using System.Buffers.Binary;
using System.Text;

namespace Memo.Infra.Services.Maps;

internal readonly record struct GeoPoint(double Longitude, double Latitude);

internal sealed record ShapefileRecord(
    IReadOnlyDictionary<string, string> Attributes,
    IReadOnlyList<IReadOnlyList<GeoPoint>> Rings);

/// <summary>Leitor mínimo de shapefile de polígonos (.shp com os atributos do .dbf), em UTF-8.</summary>
internal static class Shapefile
{
    private const int HeaderLength = 100;
    private const int NullShape = 0;

    public static IReadOnlyList<ShapefileRecord> Read(byte[] shp, byte[] dbf)
    {
        List<Dictionary<string, string>> attributes = ReadAttributes(dbf);
        List<ShapefileRecord> records = [];

        for (int offset = HeaderLength, index = 0; offset + 8 <= shp.Length; index++)
        {
            // O comprimento vem em palavras de 16 bits, em big-endian.
            int length = BinaryPrimitives.ReadInt32BigEndian(shp.AsSpan(offset + 4)) * 2;
            ReadOnlySpan<byte> content = shp.AsSpan(offset + 8, length);
            offset += 8 + length;

            int type = BinaryPrimitives.ReadInt32LittleEndian(content);
            if (type == NullShape)
                continue;
            // 5, 15 e 25 são polígonos; os pontos X e Y têm o mesmo formato nos três.
            if (type is not (5 or 15 or 25))
                throw new FormatException($"Tipo de geometria não suportado: {type}.");

            records.Add(new ShapefileRecord(attributes[index], ReadRings(content)));
        }

        return records;
    }

    private static List<IReadOnlyList<GeoPoint>> ReadRings(ReadOnlySpan<byte> content)
    {
        int parts = BinaryPrimitives.ReadInt32LittleEndian(content[36..]);
        int points = BinaryPrimitives.ReadInt32LittleEndian(content[40..]);
        int pointsStart = 44 + parts * 4;
        List<IReadOnlyList<GeoPoint>> rings = new(parts);

        for (int part = 0; part < parts; part++)
        {
            int first = BinaryPrimitives.ReadInt32LittleEndian(content[(44 + part * 4)..]);
            int end = part + 1 < parts
                ? BinaryPrimitives.ReadInt32LittleEndian(content[(48 + part * 4)..])
                : points;
            GeoPoint[] ring = new GeoPoint[end - first];
            for (int index = first; index < end; index++)
            {
                ReadOnlySpan<byte> point = content[(pointsStart + index * 16)..];
                ring[index - first] = new GeoPoint(
                    BinaryPrimitives.ReadDoubleLittleEndian(point),
                    BinaryPrimitives.ReadDoubleLittleEndian(point[8..]));
            }

            rings.Add(ring);
        }

        return rings;
    }

    private static List<Dictionary<string, string>> ReadAttributes(byte[] dbf)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(dbf.AsSpan(4));
        int headerLength = BinaryPrimitives.ReadUInt16LittleEndian(dbf.AsSpan(8));
        int recordLength = BinaryPrimitives.ReadUInt16LittleEndian(dbf.AsSpan(10));

        List<(string Name, int Length)> fields = [];
        for (int offset = 32; dbf[offset] != 0x0D; offset += 32)
            fields.Add((Encoding.ASCII.GetString(dbf, offset, 11).TrimEnd('\0'), dbf[offset + 16]));

        List<Dictionary<string, string>> records = new(count);
        for (int index = 0; index < count; index++)
        {
            // O primeiro byte de cada registro marca exclusão.
            int offset = headerLength + index * recordLength + 1;
            Dictionary<string, string> record = [];
            foreach ((string name, int length) in fields)
            {
                record[name] = Encoding.UTF8.GetString(dbf, offset, length).Trim('\0', ' ');
                offset += length;
            }

            records.Add(record);
        }

        return records;
    }
}
