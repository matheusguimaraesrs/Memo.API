using FluentAssertions;
using Memo.Domain.Common;
using Memo.Domain.Exceptions;
using Memo.Infra.Services.PriceTables;

namespace Memo.Infra.Tests.Services;

public sealed class PriceTablePdfParserTests
{
    [Fact]
    public void Parse_ReadsTableTiersAndMergedLineColumn()
    {
        ImportedPriceTable table = PriceTablePdfParser.Parse([Page(
            (490, "1", "FARINHA A (25Kg)", "80,70"),
            (474, "2", "FARINHA B (25Kg)", "1.167,48"),
            (458, "3", "FARINHA C (25Kg)", "90,00"),
            (442, "4", "PANKO 12x200g (2,2Kg)", "76,40"))]);

        table.Name.Should().Be("RIO DE JANEIRO | Profissional");
        table.ReferenceMonth.Should().Be(new DateOnly(2026, 12, 1));
        table.TierStartsKg.Should().Equal(0m, 300m);
        table.FullLoadFromKg.Should().Be(600m);
        table.Products.Select(product => product.Line).Should().Equal("5kg", "5kg", "5kg", "PRÉ MISTURA 25kg");
        ImportedProduct second = table.Products[1];
        second.Name.Should().Be("FARINHA B");
        second.TierPrices.Should().Equal(1167.48m, 1167.48m);
        second.FullLoadPrice.Should().Be(1167.48m);
        table.Products[3].WeightKg.Should().Be(2.2m);
        table.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Parse_RepeatedCodeWithDifferentPrice_KeepsFirstAndWarns()
    {
        ImportedPriceTable table = PriceTablePdfParser.Parse([
            Page((490, "1", "FARINHA A (25Kg)", "80,70"), (474, "2", "B (25Kg)", "1,00"),
                (458, "3", "C (25Kg)", "1,00"), (442, "4", "D (2Kg)", "1,00")),
            Page((490, "1", "FARINHA A (25Kg)", "80,71"), (474, "5", "E (25Kg)", "1,00"),
                (458, "6", "F (25Kg)", "1,00"), (442, "7", "G (2Kg)", "1,00"))]);

        table.Products.Should().HaveCount(7);
        table.Products[0].FullLoadPrice.Should().Be(80.70m);
        table.Warnings.Should().ContainSingle().Which.Should().Contain("código 1");
    }

    [Fact]
    public void Parse_WithoutFullLoadColumn_ReadsOnlyTiers()
    {
        ImportedPriceTable table = PriceTablePdfParser.Parse([Page(false,
            (490, "1", "A (25Kg)", "5,00"), (474, "2", "B (25Kg)", "1,00"),
            (458, "3", "C (25Kg)", "1,00"), (442, "4", "D (2Kg)", "1,00"))]);

        table.HasFullLoad.Should().BeFalse();
        table.FullLoadFromKg.Should().BeNull();
        table.Products[0].TierPrices.Should().Equal(5m, 5m);
        table.Products[0].FullLoadPrice.Should().BeNull();
    }

    [Fact]
    public void Parse_UnknownLayout_Throws()
    {
        Action action = () => PriceTablePdfParser.Parse([[new PdfWord("Relatório", 10, 50, 500)]]);

        action.Should().Throw<DomainException>().WithMessage("Não foi possível importar o PDF*");
    }

    // Página reduzida: três produtos na linha "5kg" e um na linha de rótulo em duas partes.
    private static IReadOnlyList<PdfWord> Page(params (double Y, string Code, string Description, string Price)[] rows) =>
        Page(true, rows);

    private static IReadOnlyList<PdfWord> Page(
        bool fullLoad,
        params (double Y, string Code, string Description, string Price)[] rows)
    {
        var words = new List<PdfWord>();
        Add(words, 527, 55, "Tabela de Preço RIO DE JANEIRO | Profissional");
        Add(words, 514, 560, "300kg até");
        words.Add(new PdfWord("LINHA", 72, 92, 509));
        words.Add(new PdfWord("CÓDIGO", 115, 140, 509));
        Add(words, 509, 480, "Até 299kg");
        Add(words, 504, 570, "599kg");
        if (fullLoad)
            Add(words, 509, 700, "Carga Fechada");
        foreach (var row in rows)
        {
            words.Add(new PdfWord(row.Code, 122, 130, row.Y));
            Add(words, row.Y, 146, row.Description);
            Add(words, row.Y, 500, $"R$ {row.Price} R$ {row.Price}" + (fullLoad ? $" R$ {row.Price}" : ""));
        }
        words.Add(new PdfWord("5kg", 70, 90, 474.3));
        Add(words, 447, 40, "PRÉ MISTURA");
        words.Add(new PdfWord("25kg", 70, 90, 437));
        Add(words, 400, 390, "Dezembro | 2026");
        return words;
    }

    private static void Add(List<PdfWord> words, double y, double left, string text)
    {
        foreach (string part in text.Split(' '))
        {
            words.Add(new PdfWord(part, left, left + part.Length, y));
            left += part.Length + 1;
        }
    }
}
