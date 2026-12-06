using Microsoft.AspNetCore.SignalR;

namespace TRadeTurk.Infrastructure.Hubs;

/// <summary>
/// Server-to-client only hub. Price, ticker and notification events are published
/// from background workers through <see cref="IHubContext{THub}"/>; clients cannot
/// invoke any method to broadcast data to other users.
/// Authenticated connections (access token via the "access_token" query string)
/// are mapped to their user id so notifications can be targeted with Clients.User.
/// </summary>
public class PriceHub : Hub
{
}
