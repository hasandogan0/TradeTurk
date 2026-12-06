using MediatR;

namespace TRadeTurk.Application.Features.Orders.Commands;

public class ProcessPendingOrdersCommand : IRequest<ProcessPendingOrdersResult>
{
}

public sealed record ProcessedOrder(Guid OrderId, Guid UserId, string Symbol, string Side, string Status);

public sealed class ProcessPendingOrdersResult
{
    public List<ProcessedOrder> Filled { get; } = [];
    public List<ProcessedOrder> Failed { get; } = [];
    public int ExecutedCount => Filled.Count;
}
