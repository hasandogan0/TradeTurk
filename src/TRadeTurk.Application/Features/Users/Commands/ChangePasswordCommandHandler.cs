using MediatR;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Domain.Entities;
using TRadeTurk.Domain.Exceptions;

namespace TRadeTurk.Application.Features.Users.Commands;

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, bool>
{
    private readonly IRepository<User> _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;
    private readonly IRepository<RefreshToken> _refreshTokenRepository;

    public ChangePasswordCommandHandler(
        IRepository<User> userRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        IAuditService auditService,
        IRepository<RefreshToken> refreshTokenRepository)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _auditService = auditService;
    }

    public async Task<bool> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null) return false;
        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new DomainException("Mevcut sifre hatali.");
        }

        user.ChangePasswordHash(_passwordHasher.Hash(request.NewPassword));
        _userRepository.Update(user);

        // A password change ends every existing session (refresh tokens) of the user.
        var activeTokens = await _refreshTokenRepository.FindAsync(t => t.UserId == user.Id && t.RevokedAt == null, cancellationToken);
        foreach (var token in activeTokens)
        {
            token.Revoke();
            _refreshTokenRepository.Update(token);
        }

        await _auditService.StageAsync(user.Id, "PasswordChange", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
