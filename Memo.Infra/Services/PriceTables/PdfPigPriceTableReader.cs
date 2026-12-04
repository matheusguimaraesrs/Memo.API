using Memo.Domain.Common;
using Memo.Domain.Exceptions;
using UglyToad.PdfPig;

namespace Memo.Infra.Services.PriceTables;

internal sealed class PdfPigPriceTableReader : IPriceTablePdfReader
{
    private const int MaximumPages = 30;

    public ImportedPriceTable Read(byte[] content)
    {
        IReadOnlyList<IReadOnlyList<PdfWord>> pages;
        try
        {
            using PdfDocument document = PdfDocument.Open(content);
            if (document.NumberOfPages > MaximumPages)
                throw new DomainException($"O PDF deve ter no máximo {MaximumPages} páginas.");
            pages = document.GetPages()
                .Select(page => (IReadOnlyList<PdfWord>)page.GetWords()
                    .Where(word => !string.IsNullOrWhiteSpace(word.Text))
                    .Select(word => new PdfWord(
                        word.Text,
                        word.BoundingBox.Left,
                        word.BoundingBox.Right,
                        word.Letters[0].StartBaseLine.Y))
                    .ToList())
                .ToList();
        }
        catch (Exception exception) when (exception is not DomainException)
        {
            throw new DomainException("Não foi possível ler o arquivo. Envie um PDF válido e sem senha.");
        }

        return PriceTablePdfParser.Parse(pages);
    }
}
