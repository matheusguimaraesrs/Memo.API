using FluentAssertions;
using Memo.Domain.Common;
using Xunit;

namespace Memo.Domain.Tests.Common;

public sealed class BusinessCalendarTests
{
    [Theory]
    [InlineData("2026-12-03T23:59:00Z", "2026-12-03")]
    [InlineData("2026-12-04T00:00:00Z", "2026-12-03")]
    [InlineData("2026-12-04T02:59:59Z", "2026-12-03")]
    [InlineData("2026-12-04T03:00:00Z", "2026-12-04")]
    public void ToDate_UsesBrasiliaTime(string instant, string expected)
    {
        DateOnly date = BusinessCalendar.ToDate(DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture));

        date.Should().Be(DateOnly.ParseExact(expected, "yyyy-MM-dd"));
    }
}
