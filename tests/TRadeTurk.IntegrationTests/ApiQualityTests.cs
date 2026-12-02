using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TRadeTurk.Infrastructure.Data;

namespace TRadeTurk.IntegrationTests;

public class ApiQualityTests
{
    [Fact]
    public async Task TransactionHistory_ShouldBePaged()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();
        for (var i = 0; i < 3; i++)
        {
            (await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "ETHUSDT", amount = 0.01m, requestedPrice = 3000m })).EnsureSuccessStatusCode();
        }

        var firstPage = await client.GetFromJsonAsync<List<object>>("/api/transactions/me?page=1&pageSize=2");
        var secondPage = await client.GetFromJsonAsync<List<object>>("/api/transactions/me?page=2&pageSize=2");

        firstPage.Should().HaveCount(2);
        secondPage.Should().HaveCount(1);
    }

    [Fact]
    public async Task Trade_ShouldStoreAuditLogInSameUnitOfWork()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        (await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "ETHUSDT", amount = 0.01m, requestedPrice = 3000m })).EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.AuditLogs.CountAsync(l => l.Action == "Buy ETHUSDT")).Should().Be(1);
        (await context.Transactions.IgnoreQueryFilters().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Register_ShouldPersistOnlyLastFourCardDigits()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        (await client.PostAsJsonAsync("/api/auth/register", new { fullName = "Card User", email = "card@example.com", userName = "carduser", password = "Card12345!" })).EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var card = await context.Cards.IgnoreQueryFilters().SingleAsync();
        card.CardLast4.Should().MatchRegex("^[0-9]{4}$");
        context.Model.FindEntityType(typeof(TRadeTurk.Domain.Entities.Card))!.GetProperties()
            .Select(p => p.Name).Should().NotContain("CardNumber");
    }

    [Fact]
    public async Task Swagger_ShouldDescribeBearerAuthentication()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var json = await client.GetStringAsync("/swagger/v1/swagger.json");

        json.Should().Contain("\"bearer\"");
    }

    [Fact]
    public async Task UnknownRoute_ShouldNotLeakInternalErrors()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PostAsync("/api/orders", new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("Exception");
    }
}
