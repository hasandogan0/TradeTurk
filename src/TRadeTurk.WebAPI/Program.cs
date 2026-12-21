using FluentValidation;
using StackExchange.Redis;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TRadeTurk.Application.Common.Behaviors;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.Features.Assets.Commands;
using TRadeTurk.Infrastructure.BackgroundJobs;
using TRadeTurk.Infrastructure.Data;
using TRadeTurk.Infrastructure.Hubs;
using TRadeTurk.Infrastructure.Repositories;
using TRadeTurk.Infrastructure.Services;
using TRadeTurk.WebAPI.Authentication;
using TRadeTurk.WebAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

var redisConnection = RedisConfiguration.GetConnectionString(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Access token from /api/auth/login (without the 'Bearer ' prefix)."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

if (!builder.Environment.IsDevelopment())
{
    // Structured JSON logs for log collectors in non-development environments.
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(options =>
    {
        options.IncludeScopes = true;
        options.UseUtcTimestamp = true;
        options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
    });
}
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(
                builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:5173",
                "http://127.0.0.1:5173",
                "https://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(ConnectionStringNormalizer.Postgres(builder.Configuration.GetConnectionString("DefaultConnection"))));

builder.Services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();
builder.Services.AddScoped<IVirtualCardFactory, VirtualCardFactory>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditLoggingService>();
builder.Services.AddScoped<ILoginAttemptService, LoginAttemptService>();

var jwtSettings = JwtSettings.FromConfiguration(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = jwtSettings.CreateValidationParameters();
        options.Events = new JwtBearerEvents
        {
            // Browsers cannot send headers on WebSocket/SSE connections, so SignalR passes the
            // token in the query string. Accept it only for the hub endpoint.
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments(HubRoutes.PriceHub))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    var globalPermit = builder.Configuration.GetValue("RateLimiting:GlobalPermitPerMinute", 120);
    var authPermit = builder.Configuration.GetValue("RateLimiting:AuthPermitPerMinute", 10);

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Authenticated traffic is partitioned per user, anonymous traffic per client IP.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var partition = userId != null
            ? $"user:{userId}"
            : $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "anonymous"}";

        return RateLimitPartition.GetFixedWindowLimiter(partition, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = globalPermit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    // Stricter limit for credential endpoints (login/register/refresh) to slow brute force attempts.
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var proxy in builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
    {
        if (IPAddress.TryParse(proxy, out var address)) options.KnownProxies.Add(address);
    }

    foreach (var network in builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
    {
        if (System.Net.IPNetwork.TryParse(network, out var parsed)) options.KnownIPNetworks.Add(parsed);
    }
});

builder.Services.AddHealthChecks();

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<InMemoryCacheService>();
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnection;
    options.InstanceName = "tradeturk:";
});
builder.Services.AddSingleton<ICacheService, RedisCacheService>();
builder.Services.AddHttpClient<BinanceService>();
builder.Services.AddHttpClient<YahooFinanceService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["YahooFinance:BaseUrl"] ?? "https://query1.finance.yahoo.com/");
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; TradeTurk)");
});
builder.Services.AddTransient<IStockMarketDataService>(sp => sp.GetRequiredService<YahooFinanceService>());
builder.Services.AddTransient<IFxRateService>(sp => sp.GetRequiredService<YahooFinanceService>());
builder.Services.AddScoped<IBinancePriceService, BinanceProxyService>();
builder.Services.AddScoped<IMarketDataService, BinanceProxyService>();
builder.Services.AddScoped<IPriceProviderStrategy, BinancePriceProviderStrategy>();
builder.Services.AddScoped<IPriceProviderStrategy, MockPriceProviderStrategy>();
builder.Services.AddScoped<PriceProviderContext>();
builder.Services.AddScoped<IPriceProviderContext>(sp => new StockPriceProviderContext(
    sp.GetRequiredService<PriceProviderContext>(),
    sp.GetRequiredService<IStockMarketDataService>(),
    sp.GetRequiredService<IFxRateService>()));

builder.Services.AddSingleton<IDistributedLockService, RedisDistributedLockService>();
builder.Services.AddHostedService<BinanceDataWorker>();
builder.Services.AddHostedService<PendingOrderWorker>();
builder.Services.AddHostedService<PortfolioSnapshotWorker>();

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(BuyAssetCommandHandler).Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(typeof(BuyAssetCommandHandler).Assembly);
builder.Services.AddSignalR()
    .AddStackExchangeRedis(redisConnection, options =>
    {
        options.Configuration.ChannelPrefix = RedisChannel.Literal("tradeturk-signalr");
    });

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseCors("Frontend");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHub<PriceHub>(HubRoutes.PriceHub);
app.MapHealthChecks("/health");

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!string.Equals(
            dbContext.Database.ProviderName,
            "Microsoft.EntityFrameworkCore.Sqlite",
            StringComparison.Ordinal))
    {
        dbContext.Database.Migrate();
    }
}

app.Run();

public partial class Program
{
}
