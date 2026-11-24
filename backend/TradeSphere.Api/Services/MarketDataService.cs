using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
namespace TradeSphere.Api.Services;

public interface IMarketDataService
{
    string? GetProvider(Asset asset);
    Task<MarketQuote> GetQuoteAsync(Asset asset, CancellationToken ct = default);
    Task<MarketHistory> GetHistoryAsync(Asset asset, string range, CancellationToken ct = default);
}

// Public market data only. No exchange credentials or order-placement API is used.
public class MarketDataService(IHttpClientFactory clients, IMemoryCache cache, IConfiguration config, TimeProvider clock) : IMarketDataService, IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private DateTimeOffset krakenNextRequest;
    private DateTimeOffset twelveNextRequest;
    public string? GetProvider(Asset asset)
    {
        if (!config.GetValue<bool>("MarketData:Enabled", true)) return null;
        if (asset.Category.Name.Equals("Crypto", StringComparison.OrdinalIgnoreCase)) return "Kraken";
        return !string.IsNullOrWhiteSpace(config["MarketData:TwelveDataApiKey"]) &&
            (asset.Category.Name.Equals("Stocks", StringComparison.OrdinalIgnoreCase) || asset.Category.Name.Equals("ETFs", StringComparison.OrdinalIgnoreCase)) ? "Twelve Data" : null;
    }
    public async Task<MarketQuote> GetQuoteAsync(Asset asset, CancellationToken ct = default)
    {
        var provider = GetProvider(asset);
        if (provider == null) return new(asset.Symbol, asset.CurrentPrice, "Manual", clock.GetUtcNow(), null, null, 60, false);
        var key = $"quote:{provider}:{asset.Symbol}";
        return await CachedAsync(key, TimeSpan.FromSeconds(provider == "Kraken" ? 10 : 60), async () =>
        {
            using var json = await FetchAsync(provider, provider == "Kraken" ? $"Ticker?pair={KrakenPair(asset.Symbol)}" : $"quote?symbol={Uri.EscapeDataString(asset.Symbol)}", ct);
            if (provider == "Kraken") return ParseKrakenQuote(json.RootElement, asset.Symbol, clock.GetUtcNow());
            var root = json.RootElement;
            if (root.GetProperty("symbol").GetString() != asset.Symbol) throw new BusinessException("The provider returned a different symbol.", 503);
            if (root.GetProperty("currency").GetString() != "USD") throw new BusinessException("Only USD market quotes are supported.", 503);
            var price = ValidatePrice(Number(root.GetProperty("close")));
            DateTimeOffset? timestamp = root.TryGetProperty("timestamp", out var ts) && ts.TryGetInt64(out var unix) ? DateTimeOffset.FromUnixTimeSeconds(unix) : null;
            bool? open = root.TryGetProperty("is_market_open", out var market) && market.ValueKind is JsonValueKind.True or JsonValueKind.False ? market.GetBoolean() : null;
            return new MarketQuote(asset.Symbol, price, provider, clock.GetUtcNow(), timestamp, open, 60, true);
        }, ct);
    }
    public async Task<MarketHistory> GetHistoryAsync(Asset asset, string range, CancellationToken ct = default)
    {
        var provider = GetProvider(asset) ?? throw new BusinessException("Live stock/ETF charts need a Twelve Data API key configured on the server. This asset currently uses a manual price.", 503);
        var (minutes, days, interval) = range switch { "1D" => (5, 1, "5min"), "1W" => (30, 7, "30min"), "1M" => (60, 30, "1h"), "1Y" => (1440, 365, "1day"), _ => throw new BusinessException("Unsupported chart range.") };
        return await CachedAsync($"candles:{provider}:{asset.Symbol}:{range}", TimeSpan.FromSeconds(60), async () =>
        {
            using var json = await FetchAsync(provider, provider == "Kraken" ? $"OHLC?pair={KrakenPair(asset.Symbol)}&interval={minutes}" : $"time_series?symbol={Uri.EscapeDataString(asset.Symbol)}&interval={interval}&outputsize=720&timezone=UTC", ct);
            if (provider != "Kraken")
            {
                var meta = json.RootElement.GetProperty("meta");
                if (meta.GetProperty("symbol").GetString() != asset.Symbol || meta.GetProperty("currency").GetString() != "USD") throw new BusinessException("The provider returned a different symbol or currency.", 503);
            }
            var cutoff = clock.GetUtcNow().AddDays(-days).ToUnixTimeSeconds();
            var candles = provider == "Kraken" ? ParseKrakenCandles(json.RootElement) : ParseTwelveCandles(json.RootElement);
            if (provider != "Kraken" && candles.Count > 0) cutoff = candles.Max(c => c.Time) - (long)TimeSpan.FromDays(days).TotalSeconds;
            candles = candles.Where(c => c.Time >= cutoff).OrderBy(c => c.Time).DistinctBy(c => c.Time).ToList();
            if (candles.Count == 0) throw new BusinessException("No market history was returned for this range.", 503);
            return new MarketHistory(asset.Symbol, provider, range, clock.GetUtcNow(), candles);
        }, ct);
    }
    private async Task<T> CachedAsync<T>(string key, TimeSpan lifetime, Func<Task<T>> fetch, CancellationToken ct) where T : class
    {
        if (cache.TryGetValue<T>(key, out var cached)) return cached!;
        await gate.WaitAsync(ct);
        try
        {
            if (cache.TryGetValue<T>(key, out cached)) return cached!;
            try { var result = await fetch(); cache.Set(key, result, lifetime); return result; }
            catch (BusinessException) { throw; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or FormatException or InvalidOperationException or ArgumentOutOfRangeException or OverflowException)
            { throw new BusinessException("Market data is temporarily unavailable. Wait a moment and refresh; no trade has been placed.", 503); }
        }
        finally { gate.Release(); }
    }
    private async Task<JsonDocument> FetchAsync(string provider, string path, CancellationToken ct)
    {
        // Serialize misses and pace requests. Cached responses are shared across all users.
        var next = provider == "Kraken" ? krakenNextRequest : twelveNextRequest;
        if (next > clock.GetUtcNow()) await Task.Delay(next - clock.GetUtcNow(), ct);
        if (provider == "Kraken") krakenNextRequest = clock.GetUtcNow().AddSeconds(1);
        else twelveNextRequest = clock.GetUtcNow().AddSeconds(8);
        var url = provider == "Kraken" ? $"https://api.kraken.com/0/public/{path}" : $"https://api.twelvedata.com/{path}&apikey={Uri.EscapeDataString(config["MarketData:TwelveDataApiKey"]!)}";
        using var response = await clients.CreateClient("market-data").GetAsync(url, ct);
        if (!response.IsSuccessStatusCode) throw new BusinessException("The market data provider is unavailable or rate-limited. Please try again shortly.", 503);
        var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        if (provider == "Kraken" && json.RootElement.GetProperty("error").GetArrayLength() > 0 ||
            provider != "Kraken" && json.RootElement.TryGetProperty("status", out var status) && status.GetString() == "error")
        { json.Dispose(); throw new BusinessException("The provider could not supply this symbol. Check its availability, API key, plan, and rate limits.", 503); }
        return json;
    }
    public static string KrakenPair(string symbol) => Uri.EscapeDataString((symbol == "BTC" ? "XBT" : symbol) + "USD");
    public static decimal ValidatePrice(decimal price)
    {
        var value = decimal.Round(price, 4, MidpointRounding.AwayFromZero);
        if (value <= 0 || value > 1000000000m) throw new BusinessException("The provider returned an unsupported price.", 503);
        return value;
    }
    public static MarketQuote ParseKrakenQuote(JsonElement root, string symbol, DateTimeOffset retrievedAt)
    {
        var item = root.GetProperty("result").EnumerateObject().First().Value;
        return new(symbol, ValidatePrice(Number(item.GetProperty("c")[0])), "Kraken", retrievedAt, null, true, 10, true);
    }
    public static List<MarketCandle> ParseKrakenCandles(JsonElement root) => root.GetProperty("result").EnumerateObject().First(p => p.Name != "last").Value.EnumerateArray()
        .Select(row => Candle(row[0].GetInt64(), Number(row[1]), Number(row[2]), Number(row[3]), Number(row[4]), Number(row[6]))).ToList();
    public static List<MarketCandle> ParseTwelveCandles(JsonElement root) => root.GetProperty("values").EnumerateArray().Select(row => Candle(
        new DateTimeOffset(DateTime.Parse(row.GetProperty("datetime").GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)).ToUnixTimeSeconds(),
        Number(row.GetProperty("open")), Number(row.GetProperty("high")), Number(row.GetProperty("low")), Number(row.GetProperty("close")), row.TryGetProperty("volume", out var v) ? Number(v) : 0)).ToList();
    private static MarketCandle Candle(long time, decimal open, decimal high, decimal low, decimal close, decimal volume)
    {
        if (time <= 0 || low <= 0 || high < low || open < low || open > high || close < low || close > high || volume < 0) throw new BusinessException("The provider returned invalid chart data.", 503);
        return new(time, open, high, low, close, volume);
    }
    private static decimal Number(JsonElement value) => value.ValueKind == JsonValueKind.String ? decimal.Parse(value.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture) : value.GetDecimal();
    public void Dispose() => gate.Dispose();
}
