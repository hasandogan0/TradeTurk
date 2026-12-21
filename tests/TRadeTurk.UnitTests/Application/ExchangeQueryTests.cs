using FluentAssertions;
using Moq;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;
using TRadeTurk.Application.Features.Markets.Queries;
using TRadeTurk.Domain.Exceptions;

namespace TRadeTurk.UnitTests.Application;

public class ExchangeCatalogTests
{
    [Fact]
    public void Catalog_ShouldContainBorsaIstanbulWithProviderSuffix()
    {
        var bist = ExchangeCatalog.Find("bist");

        bist.Should().NotBeNull();
        bist!.Currency.Should().Be("TRY");
        bist.Symbols.Should().Contain(new[] { "THYAO", "GARAN", "ASELS" });
        bist.ToProviderSymbol("THYAO").Should().Be("THYAO.IS");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("LSE")]
    public void Find_ShouldReturnNullForUnknownOrEmptyCode(string? code)
    {
        ExchangeCatalog.Find(code).Should().BeNull();
    }

    [Fact]
    public void Catalog_ShouldHaveUniqueCodesAndNonEmptyUniqueSymbols()
    {
        ExchangeCatalog.All.Select(e => e.Code).Should().OnlyHaveUniqueItems();
        foreach (var exchange in ExchangeCatalog.All)
        {
            exchange.Symbols.Should().NotBeEmpty();
            exchange.Symbols.Should().OnlyHaveUniqueItems();
        }
    }

    [Fact]
    public void OnlyCrypto_ShouldSupportTrading()
    {
        ExchangeCatalog.All.Where(e => e.SupportsTrading).Select(e => e.Code)
            .Should().Equal(ExchangeCatalog.Crypto);
    }
}

public class GetExchangesQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnEveryExchangeWithSymbolCount()
    {
        var result = await new GetExchangesQueryHandler().Handle(new GetExchangesQuery(), CancellationToken.None);

        result.Should().HaveCount(ExchangeCatalog.All.Count);
        result.Should().Contain(e => e.Code == "BIST" && e.SymbolCount == ExchangeCatalog.Find("BIST")!.Symbols.Count);
    }
}

public class GetExchangeQuotesQueryHandlerTests
{
    private readonly Mock<IStockMarketDataService> _stocks = new();
    private readonly Mock<IMarketDataService> _crypto = new();

    private GetExchangeQuotesQueryHandler CreateHandler() => new(_stocks.Object, _crypto.Object);

    [Fact]
    public async Task Handle_WhenExchangeUnknown_ShouldThrowDomainException()
    {
        var act = () => CreateHandler().Handle(new GetExchangeQuotesQuery("XYZ"), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _stocks.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ForBist_ShouldUseStockServiceWithBistDefinition()
    {
        var expected = new[] { new StockQuoteDto { Symbol = "THYAO", Price = 339.5m } };
        _stocks.Setup(s => s.GetQuotesAsync(It.Is<ExchangeDefinition>(e => e.Code == "BIST"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await CreateHandler().Handle(new GetExchangeQuotesQuery("bist"), CancellationToken.None);

        result.Should().BeEquivalentTo(expected);
        _crypto.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ForCrypto_ShouldMapTickersAndSkipStockService()
    {
        _crypto.Setup(c => c.GetTickersAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new MarketTickerDto { Symbol = "BTCUSDT", Price = 50000m, ChangePercent24h = 2.5m, High24h = 51000m, Low24h = 49000m, Volume24h = 10m }
            });

        var result = (await CreateHandler().Handle(new GetExchangeQuotesQuery("CRYPTO"), CancellationToken.None)).Single();

        result.Symbol.Should().Be("BTCUSDT");
        result.Name.Should().Be("BTC");
        result.Currency.Should().Be("USDT");
        result.ChangePercent.Should().Be(2.5m);
        result.High.Should().Be(51000m);
        _stocks.VerifyNoOtherCalls();
    }
}
