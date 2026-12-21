using FluentAssertions;
using Moq;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.Features.Orders.Commands;
using TRadeTurk.Domain.Entities;
using TRadeTurk.UnitTests.TestDoubles;

namespace TRadeTurk.UnitTests.Application;

public class CreateOrderLivePriceTests
{
    [Fact]
    public async Task MarketOrder_WithoutATradePrice_ShouldBeRejected()
    {
        var userId = Guid.NewGuid();
        var wallet = new Wallet(userId, 1000m);
        var prices = new Mock<IPriceProviderContext>();
        prices.Setup(p => p.GetCurrentPriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(90m);
        var handler = new CreateOrderCommandHandler(
            new InMemoryRepository<Order>(),
            new InMemoryRepository<Wallet>(wallet),
            new InMemoryRepository<Asset>(),
            new InMemoryRepository<Transaction>(),
            prices.Object,
            Mock.Of<ICurrentUserContext>(c => c.UserId == userId),
            new NoOpUnitOfWork(),
            Mock.Of<IAuditService>());

        var result = await handler.Handle(
            new CreateOrderCommand { Symbol = "BTCUSDT", Side = "BUY", Type = "MARKET", Quantity = 1m }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        wallet.FiatBalance.Should().Be(1000m);
    }

    [Theory]
    [InlineData(0, "PENDING")]
    [InlineData(90, "FILLED")]
    public async Task LimitOrder_ShouldFillImmediatelyOnlyAtALivePrice(int livePrice, string expectedStatus)
    {
        var userId = Guid.NewGuid();
        var prices = new Mock<IPriceProviderContext>();
        prices.Setup(p => p.GetCurrentPriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(90m);
        prices.Setup(p => p.GetLivePriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(livePrice);
        var handler = new CreateOrderCommandHandler(
            new InMemoryRepository<Order>(),
            new InMemoryRepository<Wallet>(new Wallet(userId, 1000m)),
            new InMemoryRepository<Asset>(),
            new InMemoryRepository<Transaction>(),
            prices.Object,
            Mock.Of<ICurrentUserContext>(c => c.UserId == userId),
            new NoOpUnitOfWork(),
            Mock.Of<IAuditService>());

        var result = await handler.Handle(
            new CreateOrderCommand { Symbol = "BTCUSDT", Side = "BUY", Type = "LIMIT", Quantity = 1m, Price = 100m }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Order!.Status.ToUpperInvariant().Should().Be(expectedStatus);
    }
}
