using System.Reflection;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using TRadeTurk.Infrastructure.Hubs;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.UnitTests.Infrastructure;

public class SecurityConfigurationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too-short-secret")]
    public void JwtSettings_WithMissingOrShortSecret_ShouldThrow(string? secret)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Secret"] = secret })
            .Build();

        var act = () => JwtSettings.FromConfiguration(configuration);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void JwtSettings_WithStrongSecret_ShouldLoad()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Secret"] = new string('x', 48) })
            .Build();

        var settings = JwtSettings.FromConfiguration(configuration);

        settings.AccessTokenLifetime.Should().Be(TimeSpan.FromMinutes(15));
    }

    [Fact]
    public void PriceHub_ShouldNotExposeClientCallableMethods()
    {
        typeof(PriceHub)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Should().BeEmpty();
    }
}
