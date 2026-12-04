using System.Net;
using System.Text;
using FluentAssertions;
using Memo.Domain.Exceptions;
using Memo.Infra.Services;

namespace Memo.Infra.Tests.Services;

public sealed class AwesomeApiDollarQuoteProviderTests
{
    private const string Json =
        """{"USDBRL":{"high":"5.6848","low":"5.5863","pctChange":"-1.22867","bid":"5.6601","ask":"5.6606","timestamp":"1796337006"}}""";

    [Fact]
    public async Task GetAsync_ParsesQuoteAndUsesCache()
    {
        var handler = new FakeHandler();
        var provider = CreateProvider(handler, new FakeClock());

        var quote = await provider.GetAsync(CancellationToken.None);
        await provider.GetAsync(CancellationToken.None);

        quote.Bid.Should().Be(5.6601m);
        quote.Ask.Should().Be(5.6606m);
        quote.PercentChange.Should().Be(-1.22867m);
        quote.QuotedAt.Should().Be(DateTimeOffset.FromUnixTimeSeconds(1796337006));
        handler.Calls.Should().Be(1);
    }

    [Fact]
    public async Task GetAsync_WhenRefreshFails_ReturnsLastQuote()
    {
        var handler = new FakeHandler();
        var clock = new FakeClock();
        var provider = CreateProvider(handler, clock);
        var first = await provider.GetAsync(CancellationToken.None);

        handler.Status = HttpStatusCode.TooManyRequests;
        clock.Now += TimeSpan.FromMinutes(1);
        var second = await provider.GetAsync(CancellationToken.None);

        second.Should().Be(first);
        handler.Calls.Should().Be(2);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, Json)]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "não é json")]
    public async Task GetAsync_WithoutPreviousQuote_ThrowsWhenResponseIsInvalid(HttpStatusCode status, string body)
    {
        var provider = CreateProvider(new FakeHandler { Status = status, Body = body }, new FakeClock());

        Func<Task> act = () => provider.GetAsync(CancellationToken.None);

        await act.Should().ThrowAsync<ExternalServiceException>();
    }

    private static AwesomeApiDollarQuoteProvider CreateProvider(HttpMessageHandler handler, TimeProvider clock) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") }, clock);

    private sealed class FakeHandler : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public string Body { get; init; } = Json;
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(Body, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
