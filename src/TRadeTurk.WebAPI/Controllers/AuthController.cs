using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;
using TRadeTurk.Application.Features.Auth.Commands;

namespace TRadeTurk.WebAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    public const string RefreshCookieName = "tradeturk_refresh";
    public const string RefreshCookiePath = "/api/auth";

    /// <summary>
    /// Custom header required on cookie-authenticated endpoints. Browsers cannot attach it to a
    /// cross-site form post and a cross-origin script needs a CORS preflight, which only the
    /// configured frontend origin passes. This protects the refresh cookie against CSRF.
    /// </summary>
    public const string CsrfHeaderName = "X-TradeTurk-Csrf";

    private readonly IMediator _mediator;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public AuthController(IMediator mediator, IRefreshTokenService refreshTokenService, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _mediator = mediator;
        _refreshTokenService = refreshTokenService;
        _configuration = configuration;
        _environment = environment;
    }

    [EnableRateLimiting("auth")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterCommand command)
    {
        var result = await _mediator.Send(command);
        return AuthResponse(result);
    }

    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginCommand command)
    {
        var result = await _mediator.Send(command);
        return AuthResponse(result);
    }

    [EnableRateLimiting("auth")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        EnsureCsrfHeader();
        var refreshToken = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedAccessException("Oturum bulunamadi. Lutfen tekrar giris yapin.");
        }

        try
        {
            var result = await _mediator.Send(new RefreshTokenCommand { RefreshToken = refreshToken });
            return AuthResponse(result);
        }
        catch (UnauthorizedAccessException)
        {
            DeleteRefreshCookie();
            throw;
        }
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        EnsureCsrfHeader();
        await _mediator.Send(new LogoutCommand
        {
            RefreshToken = Request.Cookies[RefreshCookieName] ?? string.Empty,
            UserId = User.RequireUserId()
        });

        DeleteRefreshCookie();
        return Ok(new { message = "Cikis yapildi." });
    }

    private IActionResult AuthResponse(AuthResultDto result)
    {
        Response.Cookies.Append(RefreshCookieName, result.RefreshToken, CreateCookieOptions(_refreshTokenService.GetExpiry()));
        return Ok(result);
    }

    private void DeleteRefreshCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, CreateCookieOptions(null));
    }

    private void EnsureCsrfHeader()
    {
        if (!Request.Headers.ContainsKey(CsrfHeaderName))
        {
            throw new UnauthorizedAccessException("Gecersiz istek kaynagi.");
        }
    }

    private CookieOptions CreateCookieOptions(DateTime? expiresUtc)
    {
        var sameSite = Enum.TryParse<SameSiteMode>(_configuration["Auth:RefreshCookie:SameSite"], true, out var parsed)
            ? parsed
            : SameSiteMode.Strict;
        var secure = bool.TryParse(_configuration["Auth:RefreshCookie:Secure"], out var configuredSecure)
            ? configuredSecure
            : !_environment.IsDevelopment() || Request.IsHttps;

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = secure || sameSite == SameSiteMode.None,
            SameSite = sameSite,
            Path = RefreshCookiePath,
            Expires = expiresUtc.HasValue ? new DateTimeOffset(expiresUtc.Value, TimeSpan.Zero) : null,
            IsEssential = true
        };
    }
}
