using System.ComponentModel.DataAnnotations;
namespace TradeSphere.Api.DTOs;

public record MarketQuote(string Symbol, decimal Price, string Source, DateTimeOffset RetrievedAt,
    DateTimeOffset? MarketTimestamp, bool? IsMarketOpen, int RefreshSeconds, bool IsLive)
{
    public bool IsFresh(DateTimeOffset now) => !IsLive || (RetrievedAt <= now.AddSeconds(5) && now - RetrievedAt <= TimeSpan.FromSeconds(Source == "Kraken" ? 30 : 90));
}
public record MarketCandle(long Time, decimal Open, decimal High, decimal Low, decimal Close, decimal Volume);
public record MarketHistory(string Symbol, string Source, string Range, DateTimeOffset RetrievedAt, IReadOnlyList<MarketCandle> Candles);
public class MarketHistoryQuery
{
    [RegularExpression("^(1D|1W|1M|1Y)$")] public string Range { get; set; } = "1D";
}
