using FluentAssertions;
using Moq;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.Features.Orders.Commands;
using TRadeTurk.Domain.Entities;
using TRadeTurk.Domain.Enums;
using TRadeTurk.UnitTests.TestDoubles;

namespace TRadeTurk.UnitTests.Application;

public class ProcessPendingOrdersTests
{
    [Fact]
    public async Task TriggeredOrderWithoutFunds_ShouldBeMarkedFailedAndReported()
    {
        var userId = Guid.NewGuid();
        var order = new Order(userId, "BTCUSDT", OrderSide.Buy, OrderType.Limit, 1m, 100m, null);
        order.MarkPending();
        var orders = new InMemoryRepository<Order>(order);
        var priceProvider = new Mock<IPriceProviderContext>();
        priceProvider.Setup(x => x.GetLivePriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(90m);

        var handler = new ProcessPendingOrdersCommandHandler(
            orders,
            new InMemoryRepository<Wallet>(new Wallet(userId, 1m)),
            new InMemoryRepository<Asset>(),
            new InMemoryRepository<Transaction>(),
            priceProvider.Object,
            new NoOpUnitOfWork(),
            Mock.Of<IAuditService>());

        var result = await handler.Handle(new ProcessPendingOrdersCommand(), CancellationToken.None);

        order.Status.Should().Be(OrderStatus.Failed);
        result.Failed.Should().ContainSingle(o => o.UserId == userId);
        result.Filled.Should().BeEmpty();
    }

    [Fact]
    public async Task WithoutLivePrice_ShouldKeepOrderPendingEvenIfDisplayPriceWouldTriggerIt()
    {
        var userId = Guid.NewGuid();
        var order = new Order(userId, "BTCUSDT", OrderSide.Buy, OrderType.Limit, 1m, 100m, null);
        var priceProvider = new Mock<IPriceProviderContext>();
        priceProvider.Setup(x => x.GetCurrentPriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(90m);
        priceProvider.Setup(x => x.GetLivePriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(0m);

        var handler = new ProcessPendingOrdersCommandHandler(
            new InMemoryRepository<Order>(order),
            new InMemoryRepository<Wallet>(new Wallet(userId, 1000m)),
            new InMemoryRepository<Asset>(),
            new InMemoryRepository<Transaction>(),
            priceProvider.Object,
            new NoOpUnitOfWork(),
            Mock.Of<IAuditService>());

        var result = await handler.Handle(new ProcessPendingOrdersCommand(), CancellationToken.None);

        order.Status.Should().Be(OrderStatus.Pending);
        result.Filled.Should().BeEmpty();
        result.Failed.Should().BeEmpty();
    }

    [Fact]
    public async Task TriggeredOrderWithFunds_ShouldFillAndUseOwnReservation()
    {
        var userId = Guid.NewGuid();
        var wallet = new Wallet(userId, 100.1m);
        var order = new Order(userId, "BTCUSDT", OrderSide.Buy, OrderType.Limit, 1m, 100m, null);
        order.MarkPending();
        var priceProvider = new Mock<IPriceProviderContext>();
        priceProvider.Setup(x => x.GetLivePriceAsync("BTCUSDT", It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var handler = new ProcessPendingOrdersCommandHandler(
            new InMemoryRepository<Order>(order),
            new InMemoryRepository<Wallet>(wallet),
            new InMemoryRepository<Asset>(),
            new InMemoryRepository<Transaction>(),
            priceProvider.Object,
            new NoOpUnitOfWork(),
            Mock.Of<IAuditService>());

        var result = await handler.Handle(new ProcessPendingOrdersCommand(), CancellationToken.None);

        order.Status.Should().Be(OrderStatus.Filled);
        result.Filled.Should().ContainSingle();
        wallet.FiatBalance.Should().Be(0m);
    }
}
