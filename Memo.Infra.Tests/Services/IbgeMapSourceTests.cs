using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using FluentAssertions;
using Memo.Domain.Common;
using Memo.Infra.Services.Maps;

namespace Memo.Infra.Tests.Services;

public sealed class IbgeMapSourceTests
{
    [Fact]
    public void Shapefile_ReadsPolygonRingsWithTheirAttributes()
    {
        GeoPoint[] ring = Square(-43, -23);

        IReadOnlyList<ShapefileRecord> records = Shapefile.Read(Shp(ring), Dbf("NM_BAIRRO", "Icaraí"));

        records.Should().ContainSingle();
        records[0].Attributes["NM_BAIRRO"].Should().Be("Icaraí");
        records[0].Rings.Should().ContainSingle().Which.Should().Equal(ring);
    }

    [Fact]
    public void Build_UsesNeighborhoodsWhenPublishedAndTheOutlineOtherwise()
    {
        var mesh = new Dictionary<string, IReadOnlyList<IReadOnlyList<GeoPoint>>>
        {
            ["3304557"] = [Square(-43, -23)],
            ["3303906"] = [Square(-42, -22)],
        };
        var names = new Dictionary<string, string> { ["3304557"] = "Rio de Janeiro", ["3303906"] = "Petrópolis" };
        ShapefileRecord[] neighborhoods =
        [
            Neighborhood("Copacabana", Square(-43, -23)),
            Neighborhood("Ipanema", Square(-42, -23)),
        ];

        IReadOnlyList<SourceMap> maps = IbgeMapSource.Build("Rio de Janeiro", names, mesh, neighborhoods);

        maps.Select(map => map.Code).Should().BeEquivalentTo("33", "3304557", "3303906");
        SourceMap capital = maps.Single(map => map.Code == "3304557");
        capital.Content.HasNeighborhoods.Should().BeTrue();
        capital.Content.Shapes.Should().OnlyContain(shape => shape.Zone == "Zona Sul");
        capital.Content.Zones.Should().ContainSingle();
        // Os dois quadrados dividem um lado, que não entra no contorno da zona.
        (double X, double Y)[][] lines = capital.Content.Outlines.Single()
            .Split('M', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('L').Select(Parse).ToArray())
            .ToArray();
        double middle = lines.SelectMany(line => line).Select(point => point.X).Distinct()
            .Order().ToArray() is [var left, .., var right] ? (left + right) / 2 : 0;
        lines.SelectMany(line => line.Zip(line.Skip(1)))
            .Should().NotContain(segment =>
                Math.Abs(segment.First.X - middle) < 1 && Math.Abs(segment.Second.X - middle) < 1);
        SourceMap withoutNeighborhoods = maps.Single(map => map.Code == "3303906");
        withoutNeighborhoods.Content.HasNeighborhoods.Should().BeFalse();
        withoutNeighborhoods.Content.Shapes.Should().ContainSingle().Which.Name.Should().Be("Petrópolis");
    }

    private static (double X, double Y) Parse(string point)
    {
        string[] values = point.Split(' ');
        return (double.Parse(values[0], CultureInfo.InvariantCulture), double.Parse(values[1], CultureInfo.InvariantCulture));
    }

    private static GeoPoint[] Square(double west, double south) =>
    [
        new(west, south), new(west, south + 1), new(west + 1, south + 1), new(west + 1, south), new(west, south),
    ];

    private static ShapefileRecord Neighborhood(string name, GeoPoint[] ring) =>
        new(new Dictionary<string, string> { ["CD_MUN"] = "3304557", ["NM_BAIRRO"] = name }, [ring]);

    private static byte[] Shp(GeoPoint[] ring)
    {
        byte[] content = new byte[48 + ring.Length * 16];
        BinaryPrimitives.WriteInt32LittleEndian(content, 5);
        BinaryPrimitives.WriteInt32LittleEndian(content.AsSpan(36), 1);
        BinaryPrimitives.WriteInt32LittleEndian(content.AsSpan(40), ring.Length);
        for (int index = 0; index < ring.Length; index++)
        {
            BinaryPrimitives.WriteDoubleLittleEndian(content.AsSpan(48 + index * 16), ring[index].Longitude);
            BinaryPrimitives.WriteDoubleLittleEndian(content.AsSpan(56 + index * 16), ring[index].Latitude);
        }

        byte[] file = new byte[108 + content.Length];
        BinaryPrimitives.WriteInt32BigEndian(file.AsSpan(104), content.Length / 2);
        content.CopyTo(file, 108);
        return file;
    }

    private static byte[] Dbf(string field, string value)
    {
        byte[] text = Encoding.UTF8.GetBytes(value);
        byte[] file = new byte[65 + 1 + 20];
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(4), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(8), 65);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(10), 21);
        Encoding.ASCII.GetBytes(field).CopyTo(file, 32);
        file[48] = 20;
        file[64] = 0x0D;
        file[65] = (byte)' ';
        text.CopyTo(file, 66);
        return file;
    }
}
