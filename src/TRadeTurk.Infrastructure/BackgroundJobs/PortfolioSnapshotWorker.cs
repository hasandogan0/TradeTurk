using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TRadeTurk.Application.Features.Portfolio.Commands;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.Infrastructure.BackgroundJobs;

public class PortfolioSnapshotWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PortfolioSnapshotWorker> _logger;
    private readonly IDistributedLockService _lockService;

    public PortfolioSnapshotWorker(IServiceScopeFactory scopeFactory, ILogger<PortfolioSnapshotWorker> logger, IDistributedLockService lockService)
    {
        _lockService = lockService;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // The lease is intentionally not released: it expires shortly before the next run,
                // so across all instances only one snapshot round is taken per interval.
                var lease = await _lockService.TryAcquireAsync("portfolio-snapshots", Interval - TimeSpan.FromSeconds(15), stoppingToken);
                if (lease == null)
                {
                    await Task.Delay(Interval, stoppingToken);
                    continue;
                }

                using var scope = _scopeFactory.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                var created = await mediator.Send(new CreatePortfolioSnapshotsCommand(), stoppingToken);
                _logger.LogInformation("Created {Count} portfolio snapshots.", created);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Portfolio snapshot worker failed.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
