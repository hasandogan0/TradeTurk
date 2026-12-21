using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.UnitTests.Infrastructure;

public class PriceProviderTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("false", 0)]
    [InlineData("true", 106500)]
    public async Task MarketTradePrice_ShouldAcceptDemoPriceOnlyWhenEnabled(string? allowDemoTrades, int expected)
    {
        var binance = new Mock<IPriceProviderStrategy>();
        binance.SetupGet(s => s.ProviderName).Returns("Binance");
        binance.Setup(s => s.GetCurrentPriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(106500m);
        binance.Setup(s => s.GetLivePriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(0m);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["PriceProvider:AllowDemoTrades"] = allowDemoTrades })
            .Build();

        var context = new PriceProviderContext(new[] { binance.Object }, configuration);

        (await context.GetMarketTradePriceAsync("BTCUSDT")).Should().Be(expected);
    }

    [Fact]
    public async Task BinancePriceProviderStrategy_ShouldCallBinancePriceService()
    {
        // Arrange
        var binanceService = new Mock<IBinancePriceService>();
        binanceService.Setup(x => x.GetCurrentPriceAsync("BTCUSDT", It.IsAny<CancellationToken>()))
            .ReturnsAsync(123m);

        var strategy = new BinancePriceProviderStrategy(binanceService.Object);

        // Act
        var price = await strategy.GetCurrentPriceAsync("BTCUSDT", CancellationToken.None);

        // Assert
        price.Should().Be(123m);
        binanceService.Verify(x => x.GetCurrentPriceAsync("BTCUSDT", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MockPriceProviderStrategy_ShouldReturnDeterministicDemoPrice()
    {
        // Arrange
        var strategy = new MockPriceProviderStrategy();

        // Act
        var first = await strategy.GetCurrentPriceAsync("BTCUSDT", CancellationToken.None);
        var second = await strategy.GetCurrentPriceAsync("BTCUSDT", CancellationToken.None);

        // Assert
        first.Should().Be(65000m);
        second.Should().Be(first);
    }
}
