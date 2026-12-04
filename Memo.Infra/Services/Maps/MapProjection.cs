using System.Globalization;
using System.Text;
using Memo.Domain.ValueObjects;

namespace Memo.Infra.Services.Maps;

internal sealed record GeoArea(
    string Name,
    string? Code,
    string? Zone,
    IReadOnlyList<IReadOnlyList<GeoPoint>> Rings);

/// <summary>Projeta limites geográficos em um desenho de tamanho fixo, com margem para os rótulos.</summary>
internal static class MapProjection
{
    private const double Width = 620;
    private const double MaxHeight = 520;
    private const double Margin = 70;
    // Desvio máximo, em unidades do desenho, ao descartar pontos que quase não mudam o contorno.
    private const double Tolerance = 0.35;

    private readonly record struct Point(double X, double Y);

    public static MapContent Draw(IReadOnlyList<GeoArea> areas, bool hasNeighborhoods)
    {
        GeoPoint[] all = areas.SelectMany(area => area.Rings).SelectMany(ring => ring).ToArray();
        double west = all.Min(point => point.Longitude);
        double east = all.Max(point => point.Longitude);
        double south = all.Min(point => point.Latitude);
        double north = all.Max(point => point.Latitude);
        // Um grau de longitude é mais curto que um de latitude fora do equador.
        double shrink = Math.Cos((south + north) / 2 * Math.PI / 180);
        double scale = Math.Min(
            Width / Math.Max((east - west) * shrink, 1e-9),
            MaxHeight / Math.Max(north - south, 1e-9));

        Point Project(GeoPoint point) => new(
            Math.Round(Margin + (point.Longitude - west) * shrink * scale, 1),
            Math.Round(Margin + (north - point.Latitude) * scale, 1));

        var drawn = areas
            .Select(area =>
            {
                List<Point[]> rings = area.Rings.Select(ring => Simplify(ring.Select(Project))).ToList();
                Point[] largest = rings.MaxBy(ring => Math.Abs(SignedArea(ring)))!;
                // Ilhas menores que um ponto do desenho somem; a região principal sempre fica.
                Point[][] visible = rings.Where(ring => ring.Length >= 3 || ReferenceEquals(ring, largest)).ToArray();
                return (Area: area, Rings: visible, Anchor: Centroid(largest), Size: Math.Abs(SignedArea(largest)));
            })
            .ToArray();

        var zones = drawn.Where(item => item.Area.Zone is not null).GroupBy(item => item.Area.Zone!).ToArray();
        double viewWidth = Math.Round((east - west) * shrink * scale + Margin * 2);
        double viewHeight = Math.Round((north - south) * scale + Margin * 2);

        return new MapContent(
            FormattableString.Invariant($"0 0 {viewWidth} {viewHeight}"),
            drawn
                .Select(item => new MapShape(
                    item.Area.Name,
                    item.Area.Code,
                    item.Area.Zone,
                    string.Concat(item.Rings.Select(ring => ToPath(Reduce(ring), close: true))),
                    item.Anchor.X,
                    item.Anchor.Y))
                .OrderBy(shape => shape.Name, StringComparer.Ordinal)
                .ToArray(),
            zones.Select(zone => Outline(zone.SelectMany(item => item.Rings))).ToArray(),
            zones
                .Select(zone =>
                {
                    // O rótulo aponta para o bairro mais próximo do meio da zona, para cair sempre dentro dela.
                    double size = Math.Max(zone.Sum(item => item.Size), 1e-9);
                    double x = zone.Sum(item => item.Anchor.X * item.Size) / size;
                    double y = zone.Sum(item => item.Anchor.Y * item.Size) / size;
                    Point anchor = zone
                        .MinBy(item => Math.Pow(item.Anchor.X - x, 2) + Math.Pow(item.Anchor.Y - y, 2))
                        .Anchor;
                    return new MapZone(zone.Key, anchor.X, anchor.Y);
                })
                .ToArray(),
            hasNeighborhoods);
    }

    private static Point[] Simplify(IEnumerable<Point> ring)
    {
        List<Point> points = [];
        foreach (Point point in ring)
        {
            if (points.Count == 0 || points[^1] != point)
                points.Add(point);
        }

        // O anel do shapefile repete o primeiro ponto no fim; o desenho fecha sozinho.
        if (points.Count > 1 && points[0] == points[^1])
            points.RemoveAt(points.Count - 1);
        return points.ToArray();
    }

    /// <summary>Contorno de um conjunto de regiões: as arestas divididas entre duas delas se anulam.</summary>
    private static string Outline(IEnumerable<Point[]> rings)
    {
        HashSet<(Point, Point)> edges = [];
        foreach (Point[] ring in rings)
        {
            for (int index = 0; index < ring.Length; index++)
            {
                Point from = ring[index];
                Point to = ring[(index + 1) % ring.Length];
                if (from != to && !edges.Remove((to, from)) && !edges.Remove((from, to)))
                    edges.Add((from, to));
            }
        }

        ILookup<Point, Point> next = edges.ToLookup(edge => edge.Item1, edge => edge.Item2);
        StringBuilder path = new();
        while (edges.Count > 0)
        {
            (Point start, Point current) = edges.First();
            edges.Remove((start, current));
            List<Point> line = [start, current];
            while (next[current].Where(candidate => edges.Contains((current, candidate))).Take(1).ToArray() is [Point following])
            {
                edges.Remove((current, following));
                line.Add(following);
                current = following;
            }

            path.Append(ToPath(Reduce(line), close: false));
        }

        return path.ToString();
    }

    /// <summary>Douglas-Peucker: mantém só os pontos que desviam mais que a tolerância.</summary>
    private static IReadOnlyList<Point> Reduce(IReadOnlyList<Point> points)
    {
        if (points.Count <= 4)
            return points;

        bool[] keep = new bool[points.Count];
        keep[0] = keep[^1] = true;
        Stack<(int First, int Last)> pending = new([(0, points.Count - 1)]);
        while (pending.TryPop(out (int First, int Last) range))
        {
            (int farthest, double distance) = (0, Tolerance);
            for (int index = range.First + 1; index < range.Last; index++)
            {
                double current = Distance(points[index], points[range.First], points[range.Last]);
                if (current > distance)
                    (farthest, distance) = (index, current);
            }

            if (farthest == 0)
                continue;
            keep[farthest] = true;
            pending.Push((range.First, farthest));
            pending.Push((farthest, range.Last));
        }

        Point[] reduced = points.Where((_, index) => keep[index]).ToArray();
        // Uma região muito pequena não pode virar um traço.
        return reduced.Length >= 3 ? reduced : points;
    }

    private static double Distance(Point point, Point from, Point to)
    {
        double dx = to.X - from.X, dy = to.Y - from.Y;
        double length = dx * dx + dy * dy;
        double along = length == 0
            ? 0
            : Math.Clamp(((point.X - from.X) * dx + (point.Y - from.Y) * dy) / length, 0, 1);
        return Math.Sqrt(Math.Pow(point.X - from.X - along * dx, 2) + Math.Pow(point.Y - from.Y - along * dy, 2));
    }

    private static string ToPath(IReadOnlyList<Point> points, bool close)
    {
        StringBuilder path = new();
        for (int index = 0; index < points.Count; index++)
        {
            path.Append(index == 0 ? 'M' : 'L')
                .Append(points[index].X.ToString(CultureInfo.InvariantCulture))
                .Append(' ')
                .Append(points[index].Y.ToString(CultureInfo.InvariantCulture));
        }

        return close ? path.Append('Z').ToString() : path.ToString();
    }

    private static double SignedArea(IReadOnlyList<Point> ring)
    {
        double area = 0;
        for (int index = 0; index < ring.Count; index++)
        {
            Point from = ring[index];
            Point to = ring[(index + 1) % ring.Count];
            area += from.X * to.Y - to.X * from.Y;
        }

        return area / 2;
    }

    private static Point Centroid(IReadOnlyList<Point> ring)
    {
        double area = SignedArea(ring);
        if (Math.Abs(area) < 1e-6)
            return new Point(Math.Round(ring.Average(p => p.X), 1), Math.Round(ring.Average(p => p.Y), 1));

        double x = 0, y = 0;
        for (int index = 0; index < ring.Count; index++)
        {
            Point from = ring[index];
            Point to = ring[(index + 1) % ring.Count];
            double cross = from.X * to.Y - to.X * from.Y;
            x += (from.X + to.X) * cross;
            y += (from.Y + to.Y) * cross;
        }

        return new Point(Math.Round(x / (6 * area), 1), Math.Round(y / (6 * area), 1));
    }
}
