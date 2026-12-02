using Microsoft.AspNetCore.Http;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Domain.Entities;

namespace TRadeTurk.Infrastructure.Services;

public class AuditLoggingService : IAuditService
{
    private readonly IRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditLoggingService(IRepository<AuditLog> auditLogRepository, IUnitOfWork unitOfWork, IHttpContextAccessor httpContextAccessor)
    {
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task StageAsync(Guid? userId, string action, CancellationToken cancellationToken = default)
    {
        var context = _httpContextAccessor.HttpContext;
        var ip = context?.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = context?.Request.Headers.UserAgent.ToString() ?? "unknown";
        if (userAgent.Length > 300) userAgent = userAgent[..300];

        await _auditLogRepository.AddAsync(new AuditLog(userId, Truncate(action, 120), ip, userAgent), cancellationToken);
    }

    public async Task LogAsync(Guid? userId, string action, CancellationToken cancellationToken = default)
    {
        await StageAsync(userId, action, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
