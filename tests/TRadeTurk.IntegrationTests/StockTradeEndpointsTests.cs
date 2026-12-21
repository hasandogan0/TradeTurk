using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace TRadeTurk.IntegrationTests;

public class StockTradeEndpointsTests
{
    [Fact]
    public async Task Buy_ForBistStock_ShouldSucceedAndAppearInTransactionsAndWallet()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "THYAO.IS", amount = 10, requestedPrice = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var transactions = await client.GetFromJsonAsync<List<TransactionResponse>>("/api/transactions/me");
        transactions.Should().Contain(t => t.Type == "BUY" && t.Symbol == "THYAO.IS");
        var wallet = await client.GetFromJsonAsync<WalletResponse>("/api/wallet/me");
        wallet!.Assets.Should().Contain(a => a.Symbol == "THYAO.IS" && a.Amount == 10m && a.CurrentPrice == 100m);
    }

    [Fact]
    public async Task Sell_AfterBuyingStock_ShouldSucceed()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();
        await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "AAPL", amount = 5, requestedPrice = 100m });

        var response = await client.PostAsJsonAsync("/api/trade/sell", new { symbol = "AAPL", amount = 5, requestedPrice = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Buy_ForStockWithFractionalAmount_ShouldBeRejected()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "AAPL", amount = 1.5m, requestedPrice = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Buy_ForSymbolOutsideTheCatalog_ShouldBeRejected()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "ZZZZ.IS", amount = 1, requestedPrice = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task LimitOrder_ForStock_ShouldStillBeRejectedBecauseOrdersAreCryptoOnly()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PostAsJsonAsync("/api/orders", new { symbol = "THYAO.IS", side = "BUY", type = "LIMIT", quantity = 1, price = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Buy_ForStock_WhenNotAuthenticated_ShouldReturnUnauthorized()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "AAPL", amount = 1, requestedPrice = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private sealed class TransactionResponse
    {
        public string Type { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
    }

    private sealed class WalletResponse
    {
        public List<AssetResponse> Assets { get; set; } = new();
    }

    private sealed class AssetResponse
    {
        public string Symbol { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal CurrentPrice { get; set; }
    }
}
