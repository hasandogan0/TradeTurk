using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Domain.Entities;
using TRadeTurk.Domain.Enums;
using TRadeTurk.Infrastructure.Data;

namespace TRadeTurk.IntegrationTests;

public class UserQueryFilterTests
{
    [Fact]
    public async Task WithoutCurrentUser_BackgroundJobsShouldReadEveryUsersData()
    {
        await using var connection = await SeedAsync(Guid.NewGuid(), Guid.NewGuid());
        await using var context = CreateContext(connection, null);

        (await context.Orders.Where(o => o.Status == OrderStatus.Pending).ToListAsync()).Should().HaveCount(2);
        (await context.Wallets.ToListAsync()).Should().BeEmpty();
        (await context.Assets.ToListAsync()).Should().BeEmpty();
        (await context.Transactions.ToListAsync()).Should().BeEmpty();
        (await context.Cards.ToListAsync()).Should().BeEmpty();
        (await context.PortfolioSnapshots.ToListAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task WithCurrentUser_ShouldReturnOnlyThatUsersOrders()
    {
        var userId = Guid.NewGuid();
        await using var connection = await SeedAsync(userId, Guid.NewGuid());
        await using var context = CreateContext(connection, userId);

        (await context.Orders.ToListAsync()).Should().ContainSingle().Which.UserId.Should().Be(userId);
    }

    private static async Task<SqliteConnection> SeedAsync(params Guid[] userIds)
    {
        var connection = new SqliteConnection("DataSource=:memory:;Foreign Keys=False");
        await connection.OpenAsync();
        await using var context = CreateContext(connection, null);
        await context.Database.EnsureCreatedAsync();
        context.Orders.AddRange(userIds.Select(id => new Order(id, "BTCUSDT", OrderSide.Buy, OrderType.Limit, 1m, 100m, null)));
        await context.SaveChangesAsync();
        return connection;
    }

    private static ApplicationDbContext CreateContext(SqliteConnection connection, Guid? userId)
    {
        var currentUser = new FixedUserContext(userId);
        return new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options, currentUser);
    }

    private sealed class FixedUserContext(Guid? userId) : ICurrentUserContext
    {
        public Guid? UserId { get; private set; } = userId;
        public void SetUserId(Guid id) => UserId = id;
    }
}
