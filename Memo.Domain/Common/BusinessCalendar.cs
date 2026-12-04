namespace Memo.Domain.Common;

/// <summary>Datas civis do negócio, sempre no horário de Brasília.</summary>
public static class BusinessCalendar
{
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static DateOnly Today => ToDate(DateTimeOffset.UtcNow);

    public static DateOnly ToDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZone).DateTime);
}
