using FluentAssertions;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.UnitTests.Infrastructure;

public class ConnectionStringNormalizerTests
{
    [Fact]
    public void Postgres_ShouldConvertUriToKeyValueFormat()
    {
        var result = ConnectionStringNormalizer.Postgres("postgresql://app:p%40ss%3Bword@db-host/tradeturk");

        var parsed = new Npgsql.NpgsqlConnectionStringBuilder(result);
        parsed.Host.Should().Be("db-host");
        parsed.Port.Should().Be(5432);
        parsed.Database.Should().Be("tradeturk");
        parsed.Username.Should().Be("app");
        parsed.Password.Should().Be("p@ss;word");
    }

    [Theory]
    [InlineData("Host=localhost;Port=5432;Database=tradeturk")]
    [InlineData(null)]
    public void Postgres_ShouldKeepOtherValues(string? value)
    {
        ConnectionStringNormalizer.Postgres(value).Should().Be(value);
    }

    [Theory]
    [InlineData("redis://red-abc:6379", "red-abc:6379")]
    [InlineData("redis://user:secret@red-abc:6379", "red-abc:6379,user=user,password=secret")]
    [InlineData("rediss://:secret@red-abc:6380", "red-abc:6380,password=secret,ssl=true")]
    [InlineData("localhost:6379", "localhost:6379")]
    [InlineData("redis:6379,password=x", "redis:6379,password=x")]
    public void Redis_ShouldConvertUriAndKeepOtherValues(string value, string expected)
    {
        ConnectionStringNormalizer.Redis(value).Should().Be(expected);
    }
}
