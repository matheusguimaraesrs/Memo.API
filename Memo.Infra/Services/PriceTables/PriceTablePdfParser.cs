using System.Globalization;
using System.Text.RegularExpressions;
using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Infra.Services.PriceTables;

/// <summary>Palavra do PDF com a posição horizontal e a linha de base (o eixo Y cresce para cima).</summary>
internal sealed record PdfWord(string Text, double Left, double Right, double Baseline);

/// <summary>
/// Interpreta o layout "Linha | Código | Descrição do produto (peso) | preços por faixa | Carga fechada" (opcional).
/// A coluna Linha é uma célula mesclada, com o rótulo centralizado nos produtos do grupo.
/// </summary>
internal static partial class PriceTablePdfParser
{
    private const double RowTolerance = 3;

    private static readonly string[] Months =
    [
        "janeiro", "fevereiro", "março", "abril", "maio", "junho",
        "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"
    ];

    private sealed record Row(double Y, IReadOnlyList<PdfWord> Words)
    {
        public string Text => string.Join(' ', Words.Select(word => word.Text));
    }

    private sealed record ProductRow(double Y, string Code, string Name, decimal WeightKg, decimal[] Prices);

    public static ImportedPriceTable Parse(IReadOnlyList<IReadOnlyList<PdfWord>> pages)
    {
        string? name = null;
        DateOnly? referenceMonth = null;
        decimal[]? tierStarts = null;
        decimal? fullLoadFrom = null;
        bool hasFullLoad = false;
        var products = new Dictionary<string, ImportedProduct>(StringComparer.OrdinalIgnoreCase);
        var warnings = new List<string>();

        for (int pageIndex = 0; pageIndex < pages.Count; pageIndex++)
        {
            int pageNumber = pageIndex + 1;
            List<Row> rows = GroupRows(pages[pageIndex]);
            Row? header = rows.FirstOrDefault(row => row.Words.Any(word => IsText(word, "CÓDIGO")));
            if (header is null)
                continue;

            // Tudo à esquerda do título "CÓDIGO" pertence à coluna Linha.
            double lineColumnLimit = header.Words.First(word => IsText(word, "CÓDIGO")).Left - 4;
            List<ProductRow> productRows = rows
                .Where(row => row.Y < header.Y - RowTolerance)
                .Select(row => ReadProduct(row, lineColumnLimit, pageNumber))
                .OfType<ProductRow>()
                .ToList();
            if (productRows.Count == 0)
                continue;

            List<Row> headerRows = rows.Where(row => row.Y > productRows[0].Y + RowTolerance).ToList();
            bool pageHasFullLoad = headerRows.Any(row => row.Words.Any(word => IsText(word, "FECHADA")));
            (decimal[] pageTiers, decimal? pageLimit) = ReadTiers(headerRows);
            // Sem a coluna de carga fechada não há o que exigir acima do fim da última faixa.
            if (!pageHasFullLoad)
                pageLimit = null;
            if (tierStarts is null)
                (tierStarts, fullLoadFrom, hasFullLoad) = (pageTiers, pageLimit, pageHasFullLoad);
            else if (!tierStarts.SequenceEqual(pageTiers) || fullLoadFrom != pageLimit || hasFullLoad != pageHasFullLoad)
                throw Unrecognized($"a página {pageNumber} usa faixas de peso diferentes");
            if (productRows.Any(row => row.Prices.Length != pageTiers.Length + (pageHasFullLoad ? 1 : 0)))
                throw Unrecognized($"a quantidade de preços da página {pageNumber} não corresponde às faixas");

            name ??= rows.Where(row => row.Y > header.Y).Select(row => ReadName(row.Text)).FirstOrDefault(value => value is not null);
            referenceMonth ??= rows.Select(row => ReadMonth(row.Text)).FirstOrDefault(value => value is not null);

            string[] lines = AssignLines(pages[pageIndex], header.Y, lineColumnLimit, productRows, pageNumber);
            for (int index = 0; index < productRows.Count; index++)
            {
                ProductRow row = productRows[index];
                var product = new ImportedProduct(
                    row.Code, lines[index], row.Name, row.WeightKg, row.Prices[..pageTiers.Length],
                    pageHasFullLoad ? row.Prices[^1] : null);
                if (!products.TryGetValue(row.Code, out ImportedProduct? first))
                    products.Add(row.Code, product);
                else if (!IsSame(first, product))
                    warnings.Add(
                        $"O código {row.Code} aparece mais de uma vez com dados diferentes (página {pageNumber}). " +
                        "Foi mantida a primeira ocorrência.");
            }
        }

        if (products.Count == 0 || tierStarts is null)
            throw Unrecognized("nenhum produto foi encontrado");
        if (referenceMonth is null)
            throw Unrecognized("o mês de referência não foi encontrado");

        return new ImportedPriceTable(
            name ?? "Tabela importada", referenceMonth.Value, tierStarts, products.Values.ToList(), warnings.Distinct().ToList(),
            fullLoadFrom);
    }

    private static List<Row> GroupRows(IEnumerable<PdfWord> words)
    {
        var groups = new List<List<PdfWord>>();
        foreach (PdfWord word in words.OrderByDescending(word => word.Baseline))
        {
            if (groups.Count == 0 || groups[^1][0].Baseline - word.Baseline > RowTolerance)
                groups.Add([]);
            groups[^1].Add(word);
        }

        return groups
            .Select(group => new Row(group.Average(word => word.Baseline), group.OrderBy(word => word.Left).ToList()))
            .ToList();
    }

    private static ProductRow? ReadProduct(Row row, double lineColumnLimit, int pageNumber)
    {
        List<PdfWord> words = row.Words.Where(word => Center(word) > lineColumnLimit).ToList();
        if (words.Count == 0 || !words[0].Text.All(char.IsAsciiDigit))
            return null;

        string code = words[0].Text;
        string text = string.Join(' ', words.Skip(1).Select(word => word.Text));
        int firstPrice = text.IndexOf("R$", StringComparison.Ordinal);
        if (firstPrice < 0)
            return null;

        Match description = DescriptionPattern().Match(text[..firstPrice].Trim());
        if (!description.Success)
            throw Unrecognized($"o produto {code} (página {pageNumber}) não informa o peso no fim da descrição");
        decimal[] prices = PricePattern().Matches(text[firstPrice..])
            .Select(match => ParseNumber(match.Groups[1].Value))
            .ToArray();

        return new ProductRow(
            row.Y,
            code,
            description.Groups["name"].Value.Trim(),
            ParseNumber(description.Groups["weight"].Value),
            prices);
    }

    // Cabeçalho como "Até 299kg | 300kg até 599kg | 600kg até ...": cada faixa começa 1 kg após o fim da anterior.
    // Se a última também informa um fim ("5.000kg até 7.499kg"), acima dele vale só a carga fechada.
    private static (decimal[] Starts, decimal? FullLoadFrom) ReadTiers(IEnumerable<Row> headerRows)
    {
        HashSet<decimal> weights = headerRows
            .SelectMany(row => row.Words)
            .Select(word => HeaderWeightPattern().Match(word.Text))
            .Where(match => match.Success)
            .Select(match => ParseNumber(match.Groups[1].Value))
            .ToHashSet();
        decimal[] starts = weights.Where(weight => weights.Contains(weight - 1)).Order().ToArray();
        if (starts.Length == 0)
            throw Unrecognized("as faixas de peso do cabeçalho não foram identificadas");
        decimal last = weights.Max();
        return ([0m, .. starts], last > starts[^1] ? last + 1 : null);
    }

    private static string[] AssignLines(
        IReadOnlyList<PdfWord> words,
        double headerY,
        double lineColumnLimit,
        List<ProductRow> rows,
        int pageNumber)
    {
        double spacing = rows.Count > 1
            ? rows.Zip(rows.Skip(1), (current, next) => current.Y - next.Y).Order().ElementAt((rows.Count - 1) / 2)
            : 16;
        List<Row> fragments = GroupRows(words.Where(word =>
            Center(word) <= lineColumnLimit &&
            word.Baseline < headerY - RowTolerance &&
            word.Baseline > rows[^1].Y - spacing));

        // Rótulos em duas linhas ("PRÉ MISTURA" / "25kg") ficam mais próximos que duas linhas de produto.
        var labels = new List<List<Row>>();
        foreach (Row fragment in fragments)
        {
            if (labels.Count == 0 || labels[^1][^1].Y - fragment.Y > spacing * 0.75)
                labels.Add([]);
            labels[^1].Add(fragment);
        }
        if (labels.Count == 0 || labels.Count > rows.Count)
            throw Unrecognized($"a coluna Linha da página {pageNumber} não foi identificada");

        var result = new string[rows.Count];
        int start = 0;
        for (int index = 0; index < labels.Count; index++)
        {
            double labelY = labels[index].Average(fragment => fragment.Y);
            int lastPossible = rows.Count - (labels.Count - index);
            if (start > lastPossible)
                throw Unrecognized($"a coluna Linha da página {pageNumber} não foi identificada");
            int end = index == labels.Count - 1
                ? lastPossible
                : Enumerable.Range(start, lastPossible - start + 1)
                    .MinBy(candidate => Math.Abs((rows[start].Y + rows[candidate].Y) / 2 - labelY));
            if (Math.Abs((rows[start].Y + rows[end].Y) / 2 - labelY) > spacing * 0.75)
                throw Unrecognized($"a coluna Linha da página {pageNumber} não foi identificada");

            string label = string.Join(' ', labels[index].Select(fragment => fragment.Text));
            for (; start <= end; start++)
                result[start] = label;
        }

        return result;
    }

    private static string? ReadName(string text)
    {
        Match match = TitlePattern().Match(text);
        return match.Success && match.Groups[1].Value.Trim().Length > 0 ? match.Groups[1].Value.Trim() : null;
    }

    private static DateOnly? ReadMonth(string text)
    {
        Match match = MonthPattern().Match(text);
        if (!match.Success)
            return null;
        int month = Array.IndexOf(Months, match.Groups[1].Value.ToLowerInvariant()) + 1;
        return month == 0 ? null : new DateOnly(int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture), month, 1);
    }

    private static bool IsSame(ImportedProduct first, ImportedProduct other) =>
        first.Line == other.Line && first.Name == other.Name && first.WeightKg == other.WeightKg &&
        first.FullLoadPrice == other.FullLoadPrice && first.TierPrices.SequenceEqual(other.TierPrices);

    private static bool IsText(PdfWord word, string text) =>
        string.Equals(word.Text, text, StringComparison.OrdinalIgnoreCase);

    private static double Center(PdfWord word) => (word.Left + word.Right) / 2;

    // Formato brasileiro: ponto separa milhares e vírgula separa decimais.
    private static decimal ParseNumber(string value) =>
        decimal.Parse(value.Replace(".", "").Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    private static DomainException Unrecognized(string reason) =>
        new($"Não foi possível importar o PDF: {reason}.");

    [GeneratedRegex(@"^(?<name>.+?)\s*\((?<weight>\d+(?:,\d+)?)\s*kg\)$", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionPattern();

    [GeneratedRegex(@"R\$\s*(\d{1,3}(?:\.\d{3})*,\d{2}|\d+,\d{2})")]
    private static partial Regex PricePattern();

    [GeneratedRegex(@"^(\d{1,3}(?:\.\d{3})*|\d+)kg$", RegexOptions.IgnoreCase)]
    private static partial Regex HeaderWeightPattern();

    [GeneratedRegex(@"Tabela de Preço\s+(.+?)(?:\s+PREÇO POR.*)?$")]
    private static partial Regex TitlePattern();

    [GeneratedRegex(@"(\p{L}+)\s*\|\s*(20\d{2})")]
    private static partial Regex MonthPattern();
}
