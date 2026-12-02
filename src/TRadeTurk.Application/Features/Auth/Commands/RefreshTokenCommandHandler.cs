using MediatR;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;
using TRadeTurk.Domain.Entities;

namespace TRadeTurk.Application.Features.Auth.Commands;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthResultDto>
{
    private readonly IRepository<RefreshToken> _refreshTokenRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;

    public RefreshTokenCommandHandler(
        IRepository<RefreshToken> refreshTokenRepository,
        IRepository<User> userRepository,
        IRefreshTokenService refreshTokenService,
        ITokenService tokenService,
        IUnitOfWork unitOfWork,
        IAuditService auditService)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _refreshTokenService = refreshTokenService;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _auditService = auditService;
    }

    public async Task<AuthResultDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new UnauthorizedAccessException("Refresh token gecersiz veya suresi dolmus.");
        }

        var hash = _refreshTokenService.Hash(request.RefreshToken);
        var token = (await _refreshTokenRepository.FindAsync(t => t.TokenHash == hash, cancellationToken)).FirstOrDefault();
        if (token == null)
        {
            throw new UnauthorizedAccessException("Refresh token gecersiz veya suresi dolmus.");
        }

        if (token.RevokedAt != null)
        {
            // A revoked token was presented again: treat it as stolen and end every session of the user.
            var activeTokens = await _refreshTokenRepository.FindAsync(t => t.UserId == token.UserId && t.RevokedAt == null, cancellationToken);
            foreach (var active in activeTokens)
            {
                active.Revoke();
                _refreshTokenRepository.Update(active);
            }

            await _auditService.StageAsync(token.UserId, "RefreshTokenReuseDetected", cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedAccessException("Refresh token gecersiz veya suresi dolmus.");
        }

        if (!token.IsActive)
        {
            throw new UnauthorizedAccessException("Refresh token gecersiz veya suresi dolmus.");
        }

        var user = await _userRepository.GetByIdAsync(token.UserId, cancellationToken)
            ?? throw new UnauthorizedAccessException("Kullanici bulunamadi.");

        token.Revoke();
        _refreshTokenRepository.Update(token);

        var nextRefreshToken = _refreshTokenService.CreateRefreshToken();
        await _refreshTokenRepository.AddAsync(new RefreshToken(user.Id, _refreshTokenService.Hash(nextRefreshToken), _refreshTokenService.GetExpiry()), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResultDto
        {
            Token = _tokenService.CreateToken(user),
            RefreshToken = nextRefreshToken,
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                UserName = user.UserName,
                PreferredCurrency = user.PreferredCurrency,
                ThemePreference = user.ThemePreference
            }
        };
    }
}
