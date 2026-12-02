using System.Text.Json.Serialization;
using MediatR;
using TRadeTurk.Application.DTOs;

namespace TRadeTurk.Application.Features.Auth.Commands;

public class RefreshTokenCommand : IRequest<AuthResultDto>
{
    /// <summary>Read by the API from the HttpOnly refresh cookie; never bound from the request body.</summary>
    [JsonIgnore]
    public string RefreshToken { get; set; } = string.Empty;
}
