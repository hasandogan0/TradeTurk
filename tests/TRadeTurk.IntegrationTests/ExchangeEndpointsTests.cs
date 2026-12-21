using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace TRadeTurk.IntegrationTests;

public class ExchangeEndpointsTests
{
    [Fact]
    public async Task ExchangesEndpoint_ShouldListBorsaIstanbulAmongExchanges()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/markets/exchanges");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var exchanges = await response.Content.ReadFromJsonAsync<List<ExchangeResponse>>();
        exchanges.Should().Contain(e => e.Code == "BIST" && e.Currency == "TRY" && e.SymbolCount == 30 && e.SupportsTrading);
        exchanges.Should().Contain(e => e.Code == "CRYPTO" && e.SupportsTrading);
    }

    [Fact]
    public async Task QuotesEndpoint_ForBist_ShouldReturnQuotesForEveryCompany()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/markets/exchanges/BIST/quotes");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var quotes = await response.Content.ReadFromJsonAsync<List<QuoteResponse>>();
        quotes.Should().HaveCount(30);
        quotes.Should().Contain(q => q.Symbol == "THYAO" && q.TradingSymbol == "THYAO.IS" && q.Currency == "TRY" && q.Price == 100m && q.PriceUsdt == 2m);
    }

    [Fact]
    public async Task QuotesEndpoint_ForCrypto_ShouldReuseCryptoTickers()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var quotes = await client.GetFromJsonAsync<List<QuoteResponse>>("/api/markets/exchanges/CRYPTO/quotes");

        quotes.Should().Contain(q => q.Symbol == "BTCUSDT" && q.Price == 50000m);
    }

    [Fact]
    public async Task QuotesEndpoint_ForUnknownExchange_ShouldReturnBadRequest()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/markets/exchanges/XYZ/quotes");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task HistoryEndpoint_ForBistSymbol_ShouldReturnPoints()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var history = await client.GetFromJsonAsync<HistoryResponse>("/api/markets/exchanges/BIST/symbols/THYAO/history?range=1M");

        history!.Symbol.Should().Be("THYAO");
        history.Range.Should().Be("1M");
        history.Points.Should().ContainSingle();
    }

    [Theory]
    [InlineData("/api/markets/exchanges/XYZ/symbols/THYAO/history")]
    [InlineData("/api/markets/exchanges/BIST/symbols/NOPE/history")]
    [InlineData("/api/markets/exchanges/BIST/symbols/THYAO/history?range=99Y")]
    public async Task HistoryEndpoint_ForUnsupportedInput_ShouldReturnBadRequest(string url)
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private sealed class HistoryResponse
    {
        public string Symbol { get; set; } = string.Empty;
        public string Range { get; set; } = string.Empty;
        public List<object> Points { get; set; } = new();
    }

    private sealed class ExchangeResponse
    {
        public string Code { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public int SymbolCount { get; set; }
        public bool SupportsTrading { get; set; }
    }

    private sealed class QuoteResponse
    {
        public string Symbol { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal PriceUsdt { get; set; }
        public string TradingSymbol { get; set; } = string.Empty;
    }
}
