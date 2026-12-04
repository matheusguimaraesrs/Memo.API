using Memo.Domain.Common;

namespace Memo.Application.Common;

internal static class FilterYears
{
    // O ano vigente sempre pode ser escolhido, mesmo ainda sem registros.
    public static IReadOnlyList<int> Including(IEnumerable<int> recorded) =>
        recorded.Append(BusinessCalendar.Today.Year).Distinct().OrderByDescending(year => year).ToArray();
}
