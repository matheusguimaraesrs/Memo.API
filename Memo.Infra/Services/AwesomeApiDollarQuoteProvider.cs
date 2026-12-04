using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Infra.Services;

/// <summary>
/// Cotação USD/BRL da AwesomeAPI, com cache compartilhado para respeitar o limite do plano gratuito.
/// Se a consulta falhar, devolve a última cotação obtida.
/// </summary>
internal sealed class AwesomeApiDollarQuoteProvider(HttpClient httpClient, TimeProvider timeProvider)
    : IDollarQuoteProvider
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);
    private readonly SemaphoreSlim _lock = new(1, 1);
    private DollarQuote? _lastQuote;
    private DateTimeOffset _refreshAfter;

    public async Task<DollarQuote> GetAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (_lastQuote is not null && timeProvider.GetUtcNow() < _refreshAfter)
                return _lastQuote;

            try
            {
                _lastQuote = await FetchAsync(ct);
            }
            catch (Exception exception) when (!ct.IsCancellationRequested &&
                exception is HttpRequestException or TaskCanceledException or JsonException or FormatException)
            {
                if (_lastQuote is null)
                    throw new ExternalServiceException("A cotação do dólar está indisponível no momento.", exception);
            }

            _refreshAfter = timeProvider.GetUtcNow() + CacheDuration;
            return _lastQuote;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<DollarQuote> FetchAsync(CancellationToken ct)
    {
        Payload? payload = await httpClient.GetFromJsonAsync<Payload>("json/last/USD-BRL", ct);
        Quote quote = payload?.UsdBrl ?? throw new JsonException("Resposta sem a cotação USD/BRL.");

        return new DollarQuote(
            Parse(quote.Bid),
            Parse(quote.Ask),
            Parse(quote.High),
            Parse(quote.Low),
            Parse(quote.PctChange),
            DateTimeOffset.FromUnixTimeSeconds(long.Parse(quote.Timestamp ?? "", CultureInfo.InvariantCulture)));
    }

    private static decimal Parse(string? value) =>
        decimal.Parse(value ?? "", NumberStyles.Number, CultureInfo.InvariantCulture);

    private sealed record Payload([property: JsonPropertyName("USDBRL")] Quote? UsdBrl);

    private sealed record Quote(
        string? Bid,
        string? Ask,
        string? High,
        string? Low,
        string? PctChange,
        string? Timestamp);
}
