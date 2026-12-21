using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;

namespace TRadeTurk.Infrastructure.Services;

public class YahooFinanceService : IStockMarketDataService, IFxRateService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);
    private const int MaxParallelRequests = 8;

    private readonly HttpClient _httpClient;
    private readonly ICacheService _cache;
    private readonly ILogger<YahooFinanceService> _logger;

    public YahooFinanceService(HttpClient httpClient, ICacheService cache, ILogger<YahooFinanceService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<StockQuoteDto>> GetQuotesAsync(ExchangeDefinition exchange, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"Stocks_Quotes_{exchange.Code}";
        var cached = await _cache.GetAsync<List<StockQuoteDto>>(cacheKey, cancellationToken);
        if (cached is { Count: > 0 })
        {
            return cached;
        }

        using var gate = new SemaphoreSlim(MaxParallelRequests);
        var tasks = exchange.Symbols.Select(async symbol =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                return await FetchQuoteAsync(exchange, symbol, cancellationToken);
            }
            finally
            {
                gate.Release();
            }
        });

        var quotes = (await Task.WhenAll(tasks)).Where(q => q is not null).Select(q => q!).ToList();

        if (quotes.Count > 0)
        {
            await _cache.SetAsync(cacheKey, quotes, CacheDuration, cancellationToken);
        }

        return quotes;
    }

    public async Task<StockQuoteDto?> GetQuoteAsync(ExchangeDefinition exchange, string symbol, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"Stocks_Quote_{exchange.Code}_{symbol}";
        var cached = await _cache.GetAsync<StockQuoteDto>(cacheKey, cancellationToken);
        if (cached is { Price: > 0 })
        {
            return cached;
        }

        var quote = await FetchQuoteAsync(exchange, symbol, cancellationToken);
        if (quote is not null)
        {
            await _cache.SetAsync(cacheKey, quote, TimeSpan.FromSeconds(15), cancellationToken);
        }

        return quote;
    }

    public async Task<StockHistoryDto?> GetHistoryAsync(ExchangeDefinition exchange, string symbol, StockHistoryRange range, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"Stocks_History_{exchange.Code}_{symbol}_{range.Code}";
        var cached = await _cache.GetAsync<StockHistoryDto>(cacheKey, cancellationToken);
        if (cached is { Points.Count: > 0 })
        {
            return cached;
        }

        var providerSymbol = exchange.ToProviderSymbol(symbol);
        try
        {
            using var response = await _httpClient.GetAsync(
                $"v8/finance/chart/{Uri.EscapeDataString(providerSymbol)}?range={range.ProviderRange}&interval={range.ProviderInterval}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("History request for {Symbol} returned {Status}", providerSymbol, (int)response.StatusCode);
                return null;
            }

            var history = ParseHistory(await response.Content.ReadAsStringAsync(cancellationToken), symbol, exchange.Currency, range.Code);
            if (history is not null)
            {
                var duration = range.Code == "1D" ? TimeSpan.FromMinutes(1) : TimeSpan.FromMinutes(10);
                await _cache.SetAsync(cacheKey, history, duration, cancellationToken);
            }

            return history;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "History request for {Symbol} failed", providerSymbol);
            return null;
        }
    }

    public async Task<decimal> GetUsdtPerUnitAsync(string currency, CancellationToken cancellationToken = default)
    {
        var code = currency.Trim().ToUpperInvariant();
        if (code is "USD" or "USDT") return 1m;

        var cacheKey = $"Fx_UsdtPer_{code}";
        var cached = await _cache.GetAsync<decimal>(cacheKey, cancellationToken);
        if (cached > 0) return cached;

        try
        {
            using var response = await _httpClient.GetAsync($"v8/finance/chart/{Uri.EscapeDataString(code + "=X")}?range=1d&interval=1d", cancellationToken);
            if (!response.IsSuccessStatusCode) return 0m;

            var quote = ParseQuote(await response.Content.ReadAsStringAsync(cancellationToken), code, code);
            if (quote is null || quote.Price <= 0) return 0m;

            var rate = 1m / quote.Price;
            await _cache.SetAsync(cacheKey, rate, TimeSpan.FromMinutes(5), cancellationToken);
            return rate;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "FX rate request for {Currency} failed", code);
            return 0m;
        }
    }

    private async Task<StockQuoteDto?> FetchQuoteAsync(ExchangeDefinition exchange, string symbol, CancellationToken cancellationToken)
    {
        var providerSymbol = exchange.ToProviderSymbol(symbol);
        try
        {
            using var response = await _httpClient.GetAsync(
                $"v8/finance/chart/{Uri.EscapeDataString(providerSymbol)}?range=1d&interval=1d", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Quote request for {Symbol} returned {Status}", providerSymbol, (int)response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseQuote(json, symbol, exchange.Currency);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Quote request for {Symbol} failed", providerSymbol);
            return null;
        }
    }

    public static StockQuoteDto? ParseQuote(string json, string symbol, string fallbackCurrency)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("chart", out var chart)
            || !chart.TryGetProperty("result", out var result)
            || result.ValueKind != JsonValueKind.Array
            || result.GetArrayLength() == 0
            || !result[0].TryGetProperty("meta", out var meta))
        {
            return null;
        }

        var price = ReadDecimal(meta, "regularMarketPrice");
        if (price is null or <= 0)
        {
            return null;
        }

        var previousClose = ReadDecimal(meta, "chartPreviousClose") ?? ReadDecimal(meta, "previousClose");
        var change = previousClose is > 0 ? (price.Value - previousClose.Value) / previousClose.Value * 100m : 0m;

        return new StockQuoteDto
        {
            Symbol = symbol,
            Name = ReadString(meta, "longName") ?? ReadString(meta, "shortName") ?? symbol,
            Currency = ReadString(meta, "currency") ?? fallbackCurrency,
            Price = price.Value,
            ChangePercent = Math.Round(change, 2),
            High = ReadDecimal(meta, "regularMarketDayHigh") ?? price.Value,
            Low = ReadDecimal(meta, "regularMarketDayLow") ?? price.Value,
            Volume = ReadDecimal(meta, "regularMarketVolume") ?? 0m,
            RetrievedAtUtc = DateTime.UtcNow
        };
    }

    public static StockHistoryDto? ParseHistory(string json, string symbol, string fallbackCurrency, string range)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("chart", out var chart)
            || !chart.TryGetProperty("result", out var result)
            || result.ValueKind != JsonValueKind.Array
            || result.GetArrayLength() == 0
            || !result[0].TryGetProperty("meta", out var meta)
            || !result[0].TryGetProperty("timestamp", out var timestamps)
            || timestamps.ValueKind != JsonValueKind.Array
            || !result[0].TryGetProperty("indicators", out var indicators)
            || !indicators.TryGetProperty("quote", out var quotes)
            || quotes.ValueKind != JsonValueKind.Array
            || quotes.GetArrayLength() == 0
            || !quotes[0].TryGetProperty("close", out var closes)
            || closes.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        // The provider sends null for intervals without trades; those points are skipped.
        var points = timestamps.EnumerateArray().Zip(closes.EnumerateArray())
            .Where(pair => pair.First.ValueKind == JsonValueKind.Number && pair.Second.ValueKind == JsonValueKind.Number && pair.Second.GetDouble() > 0)
            .Select(pair => new StockHistoryPointDto
            {
                TimeUtc = DateTimeOffset.FromUnixTimeSeconds(pair.First.GetInt64()).UtcDateTime,
                Close = Math.Round(Convert.ToDecimal(pair.Second.GetDouble(), CultureInfo.InvariantCulture), 4)
            })
            .ToList();

        if (points.Count == 0)
        {
            return null;
        }

        return new StockHistoryDto
        {
            Symbol = symbol,
            Currency = ReadString(meta, "currency") ?? fallbackCurrency,
            Range = range,
            PreviousClose = ReadDecimal(meta, "chartPreviousClose") ?? ReadDecimal(meta, "previousClose"),
            FiftyTwoWeekHigh = ReadDecimal(meta, "fiftyTwoWeekHigh"),
            FiftyTwoWeekLow = ReadDecimal(meta, "fiftyTwoWeekLow"),
            Points = points
        };
    }

    private static decimal? ReadDecimal(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? Convert.ToDecimal(value.GetDouble(), CultureInfo.InvariantCulture)
            : null;
    }

    private static string? ReadString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }
}
