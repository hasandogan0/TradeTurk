using System.Text.Json.Serialization;
using MediatR;

namespace TRadeTurk.Application.Features.Auth.Commands;

public class LogoutCommand : IRequest
{
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>Set by the API from the authenticated principal; never bound from the request body.</summary>
    [JsonIgnore]
    public Guid UserId { get; set; }
}
