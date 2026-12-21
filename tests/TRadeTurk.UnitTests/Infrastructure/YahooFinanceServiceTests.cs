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

    private const string HistoryJson = """
        {"chart":{"result":[{"meta":{"currency":"TRY","chartPreviousClose":337.75,"fiftyTwoWeekHigh":355.5,"fiftyTwoWeekLow":242.2},
        "timestamp":[1797836100,1797836400,1797836700],"indicators":{"quote":[{"close":[338.5,null,339.5]}]}}]}}
        """;

    [Fact]
    public void ParseHistory_ShouldSkipEmptyIntervalsAndMapMeta()
    {
        var history = YahooFinanceService.ParseHistory(HistoryJson, "THYAO", "TRY", "1D")!;

        history.Points.Select(p => p.Close).Should().Equal(338.5m, 339.5m);
        history.Points[0].TimeUtc.Should().Be(DateTimeOffset.FromUnixTimeSeconds(1797836100).UtcDateTime);
        history.PreviousClose.Should().Be(337.75m);
        history.FiftyTwoWeekHigh.Should().Be(355.5m);
        history.FiftyTwoWeekLow.Should().Be(242.2m);
    }

    [Theory]
    [InlineData("""{"chart":{"result":null}}""")]
    [InlineData("""{"chart":{"result":[{"meta":{}}]}}""")]
    [InlineData("""{"chart":{"result":[{"meta":{},"timestamp":[1],"indicators":{"quote":[{}]}}]}}""")]
    [InlineData("""{"chart":{"result":[{"meta":{},"timestamp":[1],"indicators":{"quote":[{"close":[null]}]}}]}}""")]
    public void ParseHistory_ShouldReturnNullForUnusableResponses(string json)
    {
        YahooFinanceService.ParseHistory(json, "ABC", "USD", "1D").Should().BeNull();
    }

    [Fact]
    public async Task GetHistoryAsync_ShouldUseProviderRangeAndCacheTheResult()
    {
        var handler = new RoutingHandler(_ => Json(HistoryJson));
        var service = CreateService(handler, new MemoryCache(new MemoryCacheOptions()));
        var bist = ExchangeCatalog.Find("BIST")!;
        var range = StockHistoryRange.Find("1w")!;

        await service.GetHistoryAsync(bist, "THYAO", range);
        await service.GetHistoryAsync(bist, "THYAO", range);

        handler.Requests.Should().ContainSingle().Which.Should().Contain("THYAO.IS?range=5d&interval=30m");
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

public class YahooFinanceFxTests
{
    private const string TryRateJson = """{"chart":{"result":[{"meta":{"currency":"TRY","regularMarketPrice":50}}]}}""";

    [Theory]
    [InlineData("USD")]
    [InlineData("usdt")]
    public async Task GetUsdtPerUnitAsync_ForDollarCurrencies_ShouldBeOneWithoutCallingProvider(string currency)
    {
        var handler = new CountingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));

        (await CreateService(handler).GetUsdtPerUnitAsync(currency)).Should().Be(1m);
        handler.Calls.Should().Be(0);
    }

    [Fact]
    public async Task GetUsdtPerUnitAsync_ForLira_ShouldInvertTheUsdTryRateAndCacheIt()
    {
        var handler = new CountingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(TryRateJson, Encoding.UTF8, "application/json") });
        var service = CreateService(handler);

        var first = await service.GetUsdtPerUnitAsync("TRY");
        var second = await service.GetUsdtPerUnitAsync("TRY");

        first.Should().Be(0.02m);
        second.Should().Be(0.02m);
        handler.Calls.Should().Be(1);
        handler.LastUrl.Should().Contain("TRY%3DX");
    }

    [Fact]
    public async Task GetUsdtPerUnitAsync_WhenProviderFails_ShouldReturnZero()
    {
        var handler = new CountingHandler(_ => throw new HttpRequestException("down"));

        (await CreateService(handler).GetUsdtPerUnitAsync("TRY")).Should().Be(0m);
    }

    [Fact]
    public async Task GetQuoteAsync_ShouldCacheSuccessfulQuotesPerSymbol()
    {
        var json = """{"chart":{"result":[{"meta":{"regularMarketPrice":339.5,"currency":"TRY"}}]}}""";
        var handler = new CountingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        var service = CreateService(handler);
        var bist = ExchangeCatalog.Find("BIST")!;

        var first = await service.GetQuoteAsync(bist, "THYAO");
        var second = await service.GetQuoteAsync(bist, "THYAO");

        first!.Price.Should().Be(339.5m);
        second!.Price.Should().Be(339.5m);
        handler.Calls.Should().Be(1);
        handler.LastUrl.Should().Contain("THYAO.IS");
    }

    [Fact]
    public async Task GetQuoteAsync_WhenProviderReturnsNothing_ShouldReturnNull()
    {
        var handler = new CountingHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        (await CreateService(handler).GetQuoteAsync(ExchangeCatalog.Find("NASDAQ")!, "AAPL")).Should().BeNull();
    }

    private static YahooFinanceService CreateService(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        return new YahooFinanceService(client, new InMemoryCacheService(new MemoryCache(new MemoryCacheOptions())), NullLogger<YahooFinanceService>.Instance);
    }

    private sealed class CountingHandler : HttpMessageHandler
    {
        private readonly Func<string, HttpResponseMessage> _respond;

        public CountingHandler(Func<string, HttpResponseMessage> respond) => _respond = respond;

        public int Calls { get; private set; }
        public string LastUrl { get; private set; } = string.Empty;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            LastUrl = request.RequestUri!.ToString();
            return Task.FromResult(_respond(LastUrl));
        }
    }
}
