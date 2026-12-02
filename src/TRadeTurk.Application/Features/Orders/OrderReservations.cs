using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Domain.Entities;
using TRadeTurk.Domain.Enums;

namespace TRadeTurk.Application.Features.Orders;

/// <summary>
/// Funds and assets committed to a user's pending orders. Pending BUY orders reserve
/// USDT (quantity x limit/trigger price + commission); pending SELL orders reserve the asset.
/// New orders and instant trades may only use the part of the balance that is not reserved.
/// </summary>
internal sealed record OrderReservations(decimal ReservedFiat, IReadOnlyDictionary<string, decimal> ReservedAssets)
{
    public decimal ReservedAsset(string symbol) => ReservedAssets.GetValueOrDefault(symbol, 0m);

    public static async Task<OrderReservations> LoadAsync(
        IRepository<Order> orderRepository,
        Guid userId,
        Guid? excludeOrderId,
        CancellationToken cancellationToken)
    {
        var pending = (await orderRepository.FindAsync(o => o.UserId == userId && o.Status == OrderStatus.Pending, cancellationToken))
            // Re-check in memory: tracked orders filled/failed earlier in the same unit of work are not pending anymore.
            .Where(o => o.Status == OrderStatus.Pending && o.Id != excludeOrderId)
            .ToArray();

        var reservedFiat = pending
            .Where(o => o.Side == OrderSide.Buy)
            .Sum(o => o.Quantity * (o.Price ?? o.TriggerPrice ?? 0m) * (1 + TradingConstants.CommissionRate));

        var reservedAssets = pending
            .Where(o => o.Side == OrderSide.Sell)
            .GroupBy(o => o.Symbol)
            .ToDictionary(g => g.Key, g => g.Sum(o => o.Quantity));

        return new OrderReservations(reservedFiat, reservedAssets);
    }
}
