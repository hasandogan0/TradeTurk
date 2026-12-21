using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using TRadeTurk.Application.Common;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.UnitTests.Infrastructure;

public class YahooFinanceServiceTests
{
    private const string ThyaoJson = """
        {"chart":{"result":[{"meta":{"currency":"TRY","symbol":"THYAO.IS","regularMarketPrice":339.5,
        "chartPreviousClose":337.75,"regularMarketDayHigh":343.75,"regularMarketDayLow":338.25,
        "regularMarketVolume":19363980,"longName":"Türk Hava Yollari Anonim Ortakligi","shortName":"TURK HAVA YOLLARI"}}],"error":null}}
        """;

    [Fact]
    public void ParseQuote_ShouldMapMetaFieldsAndComputeChange()
    {
        var quote = YahooFinanceService.ParseQuote(ThyaoJson, "THYAO", "TRY");

        quote.Should().NotBeNull();
        quote!.Symbol.Should().Be("THYAO");
        quote.Name.Should().Be("Türk Hava Yollari Anonim Ortakligi");
        quote.Currency.Should().Be("TRY");
        quote.Price.Should().Be(339.5m);
        quote.ChangePercent.Should().Be(0.52m);
        quote.High.Should().Be(343.75m);
        quote.Low.Should().Be(338.25m);
        quote.Volume.Should().Be(19363980m);
    }

    [Fact]
    public void ParseQuote_WhenOptionalFieldsMissing_ShouldFallBackToDefaults()
    {
        var json = """{"chart":{"result":[{"meta":{"regularMarketPrice":10}}]}}""";

        var quote = YahooFinanceService.ParseQuote(json, "ABC", "USD")!;

        quote.Name.Should().Be("ABC");
        quote.Currency.Should().Be("USD");
        quote.ChangePercent.Should().Be(0m);
        quote.High.Should().Be(10m);
        quote.Low.Should().Be(10m);
        quote.Volume.Should().Be(0m);
    }

    [Theory]
    [InlineData("""{"chart":{"result":null,"error":{"code":"Not Found"}}}""")]
    [InlineData("""{"chart":{"result":[]}}""")]
    [InlineData("""{"chart":{"result":[{"meta":{}}]}}""")]
    [InlineData("""{"chart":{"result":[{"meta":{"regularMarketPrice":0}}]}}""")]
    [InlineData("""{}""")]
    public void ParseQuote_ShouldReturnNullForUnusableResponses(string json)
    {
        YahooFinanceService.ParseQuote(json, "ABC", "USD").Should().BeNull();
    }

    [Fact]
    public async Task GetQuotesAsync_ShouldRequestEverySymbolWithProviderSuffix()
    {
        var handler = new RoutingHandler(_ => Json(ThyaoJson));
        var service = CreateService(handler, new MemoryCache(new MemoryCacheOptions()));
        var bist = ExchangeCatalog.Find("BIST")!;

        var quotes = await service.GetQuotesAsync(bist);

        quotes.Should().HaveCount(bist.Symbols.Count);
        handler.Requests.Should().HaveCount(bist.Symbols.Count);
        handler.Requests.Should().OnlyContain(url => url.Contains(".IS?range=1d"));
        handler.Requests.Should().Contain(url => url.Contains("v8/finance/chart/THYAO.IS"));
    }

    [Fact]
    public async Task GetQuotesAsync_ShouldSkipSymbolsThatFail()
    {
        var handler = new RoutingHandler(url => url.Contains("GARAN")
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : url.Contains("AKBNK")
                ? throw new HttpRequestException("boom")
                : Json(ThyaoJson));
        var service = CreateService(handler, new MemoryCache(new MemoryCacheOptions()));
        var bist = ExchangeCatalog.Find("BIST")!;

        var quotes = await service.GetQuotesAsync(bist);

        quotes.Should().HaveCount(bist.Symbols.Count - 2);
    }

    [Fact]
    public async Task GetQuotesAsync_WhenCalledAgainWithinCacheWindow_ShouldNotCallProvider()
    {
        var handler = new RoutingHandler(_ => Json(ThyaoJson));
        var service = CreateService(handler, new MemoryCache(new MemoryCacheOptions()));
        var nasdaq = ExchangeCatalog.Find("NASDAQ")!;

        await service.GetQuotesAsync(nasdaq);
        var calls = handler.Requests.Count;
        var second = await service.GetQuotesAsync(nasdaq);

        second.Should().HaveCount(nasdaq.Symbols.Count);
        handler.Requests.Count.Should().Be(calls);
    }

    [Fact]
    public async Task GetQuotesAsync_WhenEveryRequestFails_ShouldReturnEmptyAndNotCacheIt()
    {
        var fail = true;
        var handler = new RoutingHandler(_ => fail ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) : Json(ThyaoJson));
        var service = CreateService(handler, new MemoryCache(new MemoryCacheOptions()));
        var nyse = ExchangeCatalog.Find("NYSE")!;

        var first = await service.GetQuotesAsync(nyse);
        fail = false;
        var second = await service.GetQuotesAsync(nyse);

        first.Should().BeEmpty();
        second.Should().HaveCount(nyse.Symbols.Count);
    }

    private static YahooFinanceService CreateService(HttpMessageHandler handler, IMemoryCache cache)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        return new YahooFinanceService(client, new InMemoryCacheService(cache), NullLogger<YahooFinanceService>.Instance);
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class RoutingHandler : HttpMessageHandler
    {
        private readonly Func<string, HttpResponseMessage> _respond;
        private readonly object _lock = new();

        public RoutingHandler(Func<string, HttpResponseMessage> respond) => _respond = respond;

        public List<string> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            lock (_lock) Requests.Add(url);
            return Task.FromResult(_respond(url));
        }
    }
}
