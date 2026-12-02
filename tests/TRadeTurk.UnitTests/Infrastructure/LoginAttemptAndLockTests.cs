using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.UnitTests.Infrastructure;

public class LoginAttemptAndLockTests
{
    [Fact]
    public async Task FailuresFromOneIp_ShouldNotLockOwnerOnAnotherIp()
    {
        var cache = new InMemoryCacheService(new MemoryCache(new MemoryCacheOptions()));
        var attacker = CreateService(cache, "203.0.113.10");
        var owner = CreateService(cache, "198.51.100.20");

        for (var i = 0; i < 5; i++) await attacker.RegisterFailureAsync("victim@example.com");

        (await attacker.IsLockedOutAsync("victim@example.com")).Should().BeTrue();
        (await owner.IsLockedOutAsync("victim@example.com")).Should().BeFalse();
    }

    [Fact]
    public async Task DistributedFailures_ShouldLockAccountAfterGlobalThreshold()
    {
        var cache = new InMemoryCacheService(new MemoryCache(new MemoryCacheOptions()));
        for (var i = 0; i < 50; i++)
        {
            await CreateService(cache, $"203.0.113.{i + 1}").RegisterFailureAsync("victim@example.com");
        }

        (await CreateService(cache, "198.51.100.20").IsLockedOutAsync("victim@example.com")).Should().BeTrue();
    }

    [Fact]
    public async Task SuccessfulLogin_ShouldResetCounters()
    {
        var cache = new InMemoryCacheService(new MemoryCache(new MemoryCacheOptions()));
        var service = CreateService(cache, "203.0.113.10");
        for (var i = 0; i < 5; i++) await service.RegisterFailureAsync("user@example.com");

        await service.ResetAsync("user@example.com");

        (await service.IsLockedOutAsync("user@example.com")).Should().BeFalse();
    }

    [Fact]
    public async Task DistributedLock_WithoutRedis_ShouldFallBackToExclusiveLocalLease()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Redis:ConnectionString"] = "127.0.0.1:1,connectTimeout=200" })
            .Build();
        await using var service = new RedisDistributedLockService(configuration, NullLogger<RedisDistributedLockService>.Instance);
        var name = $"test-{Guid.NewGuid():N}";

        var first = await service.TryAcquireAsync(name, TimeSpan.FromMinutes(1));
        var second = await service.TryAcquireAsync(name, TimeSpan.FromMinutes(1));

        first.Should().NotBeNull();
        second.Should().BeNull();

        await first!.DisposeAsync();
        (await service.TryAcquireAsync(name, TimeSpan.FromMinutes(1))).Should().NotBeNull();
    }

    private static LoginAttemptService CreateService(InMemoryCacheService cache, string ip)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        return new LoginAttemptService(cache, new ConfigurationBuilder().Build(), new FixedHttpContextAccessor(context));
    }

    // The framework HttpContextAccessor is backed by a shared AsyncLocal, so each service needs its own accessor.
    private sealed class FixedHttpContextAccessor(HttpContext context) : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get => context; set { } }
    }
}
