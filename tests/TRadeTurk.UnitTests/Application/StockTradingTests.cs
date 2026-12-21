using FluentAssertions;
using Moq;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;
using TRadeTurk.Application.Features.Assets.Commands;
using TRadeTurk.Application.Features.Assets.Validators;
using TRadeTurk.Domain.Entities;
using TRadeTurk.Infrastructure.Services;
using TRadeTurk.UnitTests.TestDoubles;

namespace TRadeTurk.UnitTests.Application;

public class TradableSymbolsTests
{
    [Theory]
    [InlineData("THYAO.IS", "BIST", "THYAO")]
    [InlineData("thyao.is", "BIST", "THYAO")]
    [InlineData(" AAPL ", "NASDAQ", "AAPL")]
    [InlineData("JPM", "NYSE", "JPM")]
    public void TryGetStock_ShouldResolveExchangeAndBaseSymbol(string symbol, string exchange, string baseSymbol)
    {
        TradableSymbols.TryGetStock(symbol, out var resolved, out var resolvedBase).Should().BeTrue();

        resolved.Code.Should().Be(exchange);
        resolvedBase.Should().Be(baseSymbol);
    }

    [Theory]
    [InlineData("THYAO")]
    [InlineData("BTCUSDT")]
    [InlineData("ZZZZ")]
    [InlineData("")]
    [InlineData(null)]
    public void TryGetStock_ShouldRejectCryptoUnknownAndSuffixlessBistSymbols(string? symbol)
    {
        TradableSymbols.IsStock(symbol).Should().BeFalse();
    }

    [Theory]
    [InlineData("BTCUSDT", true)]
    [InlineData("THYAO.IS", true)]
    [InlineData("AAPL", true)]
    [InlineData("ZZZZ", false)]
    [InlineData(null, false)]
    public void IsTradable_ShouldAcceptCryptoAndCatalogStocksOnly(string? symbol, bool expected)
    {
        TradableSymbols.IsTradable(symbol).Should().Be(expected);
    }

    [Fact]
    public void EveryStockTradingSymbol_ShouldBeUniqueAcrossExchanges()
    {
        var symbols = ExchangeCatalog.All
            .Where(e => e.Code != ExchangeCatalog.Crypto)
            .SelectMany(e => e.Symbols.Select(e.ToTradingSymbol))
            .ToList();

        symbols.Should().OnlyHaveUniqueItems();
        symbols.Should().NotContain(s => MarketSymbols.IsSupported(s));
    }
}

public class StockTradeValidatorTests
{
    [Fact]
    public async Task Buy_ForStockWithWholeShares_ShouldBeValid()
    {
        var result = await new BuyAssetCommandValidator().ValidateAsync(new BuyAssetCommand { Symbol = "THYAO.IS", Amount = 10m, RequestedPrice = 6.8m });

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Buy_ForStockWithFractionalShares_ShouldBeInvalid()
    {
        var result = await new BuyAssetCommandValidator().ValidateAsync(new BuyAssetCommand { Symbol = "AAPL", Amount = 1.5m, RequestedPrice = 200m });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("tam adet"));
    }

    [Fact]
    public async Task Sell_ForStockWithFractionalShares_ShouldBeInvalid()
    {
        var result = await new SellAssetCommandValidator().ValidateAsync(new SellAssetCommand { Symbol = "AAPL", Amount = 0.5m, RequestedPrice = 200m });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Buy_ForCrypto_ShouldStillAllowFractions()
    {
        var result = await new BuyAssetCommandValidator().ValidateAsync(new BuyAssetCommand { Symbol = "BTCUSDT", Amount = 0.25m, RequestedPrice = 50000m });

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Buy_ForUnknownSymbol_ShouldBeInvalid()
    {
        var result = await new BuyAssetCommandValidator().ValidateAsync(new BuyAssetCommand { Symbol = "ZZZZ.IS", Amount = 1m, RequestedPrice = 1m });

        result.IsValid.Should().BeFalse();
    }
}

public class StockTradeHandlerTests
{
    [Fact]
    public async Task Buy_ForBistStock_ShouldStoreAssetUnderTradingSymbolAndDeductUsdt()
    {
        var userId = Guid.NewGuid();
        var wallet = new Wallet(userId, 1000m);
        var assets = new InMemoryRepository<Asset>();
        var price = new Mock<IPriceProviderContext>();
        price.Setup(p => p.GetMarketTradePriceAsync("THYAO.IS", It.IsAny<CancellationToken>())).ReturnsAsync(7m);
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(u => u.UserId).Returns(userId);
        var handler = new BuyAssetCommandHandler(new InMemoryRepository<Wallet>(wallet), assets, new InMemoryRepository<Transaction>(),
            new NoOpUnitOfWork(), price.Object, user.Object, Mock.Of<IAuditService>(), new InMemoryRepository<Order>());

        var result = await handler.Handle(new BuyAssetCommand { Symbol = "thyao.is", Amount = 10m, RequestedPrice = 7m }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        (await assets.FindAsync(a => a.Symbol == "THYAO.IS")).Single().Amount.Should().Be(10m);
        wallet.FiatBalance.Should().BeLessThan(930m);
        wallet.FiatBalance.Should().BeGreaterThan(920m);
    }

    [Fact]
    public async Task Buy_WhenStockPriceIsUnavailable_ShouldFailWithoutChargingWallet()
    {
        var userId = Guid.NewGuid();
        var wallet = new Wallet(userId, 1000m);
        var price = new Mock<IPriceProviderContext>();
        price.Setup(p => p.GetMarketTradePriceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(0m);
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(u => u.UserId).Returns(userId);
        var handler = new BuyAssetCommandHandler(new InMemoryRepository<Wallet>(wallet), new InMemoryRepository<Asset>(), new InMemoryRepository<Transaction>(),
            new NoOpUnitOfWork(), price.Object, user.Object, Mock.Of<IAuditService>(), new InMemoryRepository<Order>());

        var result = await handler.Handle(new BuyAssetCommand { Symbol = "THYAO.IS", Amount = 10m, RequestedPrice = 7m }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        wallet.FiatBalance.Should().Be(1000m);
    }
}

public class StockPriceProviderContextTests
{
    private readonly Mock<IPriceProviderContext> _crypto = new();
    private readonly Mock<IStockMarketDataService> _stocks = new();
    private readonly Mock<IFxRateService> _fx = new();

    private StockPriceProviderContext Create() => new(_crypto.Object, _stocks.Object, _fx.Object);

    [Fact]
    public async Task GetCurrentPriceAsync_ForCrypto_ShouldDelegateToCryptoProvider()
    {
        _crypto.Setup(c => c.GetCurrentPriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(50000m);

        (await Create().GetCurrentPriceAsync("BTCUSDT")).Should().Be(50000m);
        _stocks.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetMarketTradePriceAsync_ShouldDelegateCryptoAndConvertStocks()
    {
        _crypto.Setup(c => c.GetMarketTradePriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(50000m);
        _stocks.Setup(s => s.GetQuoteAsync(It.IsAny<ExchangeDefinition>(), "THYAO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StockQuoteDto { Symbol = "THYAO", Price = 340m });
        _fx.Setup(f => f.GetUsdtPerUnitAsync("TRY", It.IsAny<CancellationToken>())).ReturnsAsync(0.02m);

        (await Create().GetMarketTradePriceAsync("BTCUSDT")).Should().Be(50000m);
        (await Create().GetMarketTradePriceAsync("THYAO.IS")).Should().Be(6.8m);
    }

    [Fact]
    public async Task GetCurrentPriceAsync_ForBistStock_ShouldConvertLiraPriceToUsdt()
    {
        _stocks.Setup(s => s.GetQuoteAsync(It.Is<ExchangeDefinition>(e => e.Code == "BIST"), "THYAO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StockQuoteDto { Symbol = "THYAO", Price = 340m });
        _fx.Setup(f => f.GetUsdtPerUnitAsync("TRY", It.IsAny<CancellationToken>())).ReturnsAsync(0.02m);

        (await Create().GetCurrentPriceAsync("THYAO.IS")).Should().Be(6.8m);
        _crypto.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetCurrentPriceAsync_WhenQuoteMissingOrRateUnavailable_ShouldReturnZero()
    {
        _stocks.Setup(s => s.GetQuoteAsync(It.IsAny<ExchangeDefinition>(), "AAPL", It.IsAny<CancellationToken>()))
            .ReturnsAsync((StockQuoteDto?)null);
        (await Create().GetCurrentPriceAsync("AAPL")).Should().Be(0m);

        _stocks.Setup(s => s.GetQuoteAsync(It.IsAny<ExchangeDefinition>(), "JPM", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StockQuoteDto { Symbol = "JPM", Price = 200m });
        _fx.Setup(f => f.GetUsdtPerUnitAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(0m);
        (await Create().GetCurrentPriceAsync("JPM")).Should().Be(0m);
    }
}
