using MediatR;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Domain.Entities;
using TRadeTurk.Domain.Enums;

namespace TRadeTurk.Application.Features.Orders.Commands;

public class ProcessPendingOrdersCommandHandler : IRequestHandler<ProcessPendingOrdersCommand, ProcessPendingOrdersResult>
{
    private readonly IRepository<Order> _orderRepository;
    private readonly IRepository<Wallet> _walletRepository;
    private readonly IRepository<Asset> _assetRepository;
    private readonly IRepository<Transaction> _transactionRepository;
    private readonly IPriceProviderContext _priceProviderContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;

    public ProcessPendingOrdersCommandHandler(
        IRepository<Order> orderRepository,
        IRepository<Wallet> walletRepository,
        IRepository<Asset> assetRepository,
        IRepository<Transaction> transactionRepository,
        IPriceProviderContext priceProviderContext,
        IUnitOfWork unitOfWork,
        IAuditService auditService)
    {
        _auditService = auditService;
        _orderRepository = orderRepository;
        _walletRepository = walletRepository;
        _assetRepository = assetRepository;
        _transactionRepository = transactionRepository;
        _priceProviderContext = priceProviderContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<ProcessPendingOrdersResult> Handle(ProcessPendingOrdersCommand request, CancellationToken cancellationToken)
    {
        var pendingOrders = (await _orderRepository.FindAsync(o => o.Status == OrderStatus.Pending, cancellationToken))
            .OrderBy(o => o.CreatedAt)
            .ToArray();
        var executor = new OrderExecutionService(_orderRepository, _walletRepository, _assetRepository, _transactionRepository);
        var result = new ProcessPendingOrdersResult();
        var prices = new Dictionary<string, decimal>();

        foreach (var order in pendingOrders)
        {
            if (!prices.TryGetValue(order.Symbol, out var currentPrice))
            {
                // 0 when there is no live price: ShouldExecute then leaves the order pending until the next run.
                currentPrice = await _priceProviderContext.GetLivePriceAsync(order.Symbol, cancellationToken);
                prices[order.Symbol] = currentPrice;
            }

            if (!OrderExecutionService.ShouldExecute(order, currentPrice))
            {
                continue;
            }

            // The order's own reservation is excluded, so this checks the balance it reserved plus any free balance.
            var validationError = await executor.ValidateAsync(order, currentPrice, cancellationToken);
            if (validationError != null)
            {
                order.Fail();
                _orderRepository.Update(order);
                result.Failed.Add(ToProcessed(order));
                await _auditService.StageAsync(order.UserId, $"OrderFail {order.Symbol}", cancellationToken);
                continue;
            }

            await executor.ExecuteAsync(order, currentPrice, cancellationToken);
            _orderRepository.Update(order);
            result.Filled.Add(ToProcessed(order));
            await _auditService.StageAsync(order.UserId, $"OrderFill {order.Symbol}", cancellationToken);
        }

        // Persist failures too; otherwise failed orders would be re-evaluated forever.
        if (result.Filled.Count > 0 || result.Failed.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private static ProcessedOrder ToProcessed(Order order) =>
        new(order.Id, order.UserId, order.Symbol, order.Side.ToString().ToUpperInvariant(), order.Status.ToString().ToUpperInvariant());
}
