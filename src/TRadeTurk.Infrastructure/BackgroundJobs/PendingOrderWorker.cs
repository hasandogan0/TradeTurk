using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TRadeTurk.Application.Features.Orders.Commands;
using TRadeTurk.Infrastructure.Hubs;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.Infrastructure.BackgroundJobs;

public class PendingOrderWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<PriceHub> _hubContext;
    private readonly ILogger<PendingOrderWorker> _logger;
    private readonly IDistributedLockService _lockService;

    public PendingOrderWorker(IServiceScopeFactory scopeFactory, IHubContext<PriceHub> hubContext, ILogger<PendingOrderWorker> logger, IDistributedLockService lockService)
    {
        _lockService = lockService;
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Only one API instance processes pending orders at a time.
                await using var lease = await _lockService.TryAcquireAsync("pending-orders", TimeSpan.FromMinutes(2), stoppingToken);
                if (lease == null)
                {
                    await Task.Delay(Interval, stoppingToken);
                    continue;
                }

                using var scope = _scopeFactory.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                var result = await mediator.Send(new ProcessPendingOrdersCommand(), stoppingToken);

                // Notify only the owner of each order (connections are mapped to the JWT user id).
                foreach (var order in result.Filled.Concat(result.Failed))
                {
                    var message = order.Status == "FILLED"
                        ? $"{order.Symbol} {order.Side} emriniz gerceklesti."
                        : $"{order.Symbol} {order.Side} emriniz yetersiz bakiye nedeniyle gerceklestirilemedi.";

                    await _hubContext.Clients.User(order.UserId.ToString()).SendAsync("ReceiveNotification", new
                    {
                        type = "order",
                        orderId = order.OrderId,
                        status = order.Status,
                        message,
                        createdAt = DateTime.UtcNow
                    }, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Pending order worker failed.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
