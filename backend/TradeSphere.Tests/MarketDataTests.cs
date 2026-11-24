using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using TradeSphere.Api.Services;
using Xunit;
namespace TradeSphere.Tests;

public class MarketDataTests
{
    private static Asset Crypto() => new() { Symbol = "BTC", CurrentPrice = 1, Category = new AssetCategory { Name = "Crypto" } };
    private const string Ticker = "{\"error\":[],\"result\":{\"XXBTZUSD\":{\"c\":[\"98765.43215\",\"1\"]}}}";
    [Fact] public void KrakenQuotesUseDecimalPricesAndFourPlaceRounding()
    {
        using var json = JsonDocument.Parse(Ticker);
        var quote = MarketDataService.ParseKrakenQuote(json.RootElement, "BTC", DateTimeOffset.UtcNow);
        Assert.Equal(98765.4322m, quote.Price); Assert.Equal("Kraken", quote.Source); Assert.True(quote.IsLive);
    }
    [Fact] public async Task ConcurrentQuoteRequestsShareOneProviderCall()
    {
        using var handler = new ProviderHandler(Ticker);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var service = Service(handler, cache);
        var quotes = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => service.GetQuoteAsync(Crypto())));
        Assert.Equal(1, handler.Calls); Assert.All(quotes, q => Assert.Equal(98765.4322m, q.Price));
    }
    [Fact] public async Task ProviderFailureDoesNotReturnTheSeedPrice()
    {
        using var handler = new ProviderHandler("{}", HttpStatusCode.TooManyRequests);
        using var cache = new MemoryCache(new MemoryCacheOptions()); using var service = Service(handler, cache);
        var error = await Assert.ThrowsAsync<BusinessException>(() => service.GetQuoteAsync(Crypto()));
        Assert.Equal(503, error.StatusCode);
    }
    [Fact] public async Task ProviderErrorPayloadCannotBecomeATradeQuote()
    {
        using var handler = new ProviderHandler("{\"error\":[\"EQuery:Unknown asset pair\"]}");
        using var cache = new MemoryCache(new MemoryCacheOptions()); using var service = Service(handler, cache);
        Assert.Equal(503, (await Assert.ThrowsAsync<BusinessException>(() => service.GetQuoteAsync(Crypto()))).StatusCode);
    }
    [Fact] public async Task MissingEquityKeyIsClearlyManualAndHistoryIsUnavailable()
    {
        using var handler = new ProviderHandler("{}"); using var cache = new MemoryCache(new MemoryCacheOptions()); using var service = Service(handler, cache);
        var asset = new Asset { Symbol = "AAPL", CurrentPrice = 100, Category = new AssetCategory { Name = "Stocks" } };
        var quote = await service.GetQuoteAsync(asset);
        Assert.False(quote.IsLive); Assert.Equal("Manual", quote.Source); Assert.Equal(100, quote.Price);
        Assert.Equal(503, (await Assert.ThrowsAsync<BusinessException>(() => service.GetHistoryAsync(asset, "1D"))).StatusCode);
        Assert.Equal(0, handler.Calls);
    }
    [Theory] [InlineData(0)] [InlineData(29)] [InlineData(30)]
    public void RecentCryptoQuoteIsFresh(int age)
    {
        var now = DateTimeOffset.UtcNow;
        Assert.True(new MarketQuote("BTC", 100, "Kraken", now.AddSeconds(-age), null, true, 10, true).IsFresh(now));
    }
    [Theory] [InlineData(-10)] [InlineData(31)] [InlineData(120)]
    public void ExpiredOrFutureDatedCryptoQuoteIsRejected(int age)
    {
        var now = DateTimeOffset.UtcNow;
        Assert.False(new MarketQuote("BTC", 100, "Kraken", now.AddSeconds(-age), null, true, 10, true).IsFresh(now));
    }
    [Fact] public void KrakenCandlesPreserveOhlcAndVolume()
    {
        using var json = JsonDocument.Parse("{\"result\":{\"XXBTZUSD\":[[1700000000,\"100\",\"110\",\"90\",\"105\",\"102\",\"12.345\",42]],\"last\":1700000000}}");
        var candle = Assert.Single(MarketDataService.ParseKrakenCandles(json.RootElement));
        Assert.Equal(1700000000, candle.Time); Assert.Equal(100, candle.Open); Assert.Equal(110, candle.High); Assert.Equal(90, candle.Low); Assert.Equal(105, candle.Close); Assert.Equal(12.345m, candle.Volume);
    }
    [Fact] public void InvalidCandleCannotBeDisplayedAsRealData()
    {
        using var json = JsonDocument.Parse("{\"result\":{\"XXBTZUSD\":[[1700000000,\"100\",\"90\",\"110\",\"105\",\"102\",\"1\",42]]}}");
        Assert.Throws<BusinessException>(() => MarketDataService.ParseKrakenCandles(json.RootElement));
    }
    [Fact] public void TwelveDataDatesAreParsedInUtc()
    {
        using var json = JsonDocument.Parse("{\"values\":[{\"datetime\":\"2026-01-02 14:30:00\",\"open\":\"100\",\"high\":\"110\",\"low\":\"90\",\"close\":\"105\",\"volume\":\"10\"}]}");
        var candle = Assert.Single(MarketDataService.ParseTwelveCandles(json.RootElement));
        Assert.Equal(new DateTimeOffset(2026,1,2,14,30,0,TimeSpan.Zero).ToUnixTimeSeconds(), candle.Time);
    }

    [Fact] public async Task ConfiguredStockFeedReturnsUsdQuoteAndMarketMetadata()
    {
        using var handler = new ProviderHandler("{\"symbol\":\"AAPL\",\"currency\":\"USD\",\"close\":\"205.55555\",\"timestamp\":1700000000,\"is_market_open\":false}", expectedHost: "api.twelvedata.com");
        using var cache = new MemoryCache(new MemoryCacheOptions()); using var service = Service(handler, cache, "test-key");
        var quote = await service.GetQuoteAsync(new Asset { Symbol = "AAPL", Category = new AssetCategory { Name = "Stocks" } });
        Assert.Equal(205.5556m,quote.Price); Assert.Equal("Twelve Data",quote.Source); Assert.True(quote.IsLive); Assert.False(quote.IsMarketOpen); Assert.NotNull(quote.MarketTimestamp);
    }
    [Theory] [InlineData("MSFT","USD")] [InlineData("AAPL","EUR")]
    public async Task StockQuoteCannotUseAnotherSymbolOrCurrency(string symbol,string currency)
    {
        using var handler = new ProviderHandler($"{{\"symbol\":\"{symbol}\",\"currency\":\"{currency}\",\"close\":\"100\"}}",expectedHost:"api.twelvedata.com");
        using var cache = new MemoryCache(new MemoryCacheOptions()); using var service = Service(handler,cache,"test-key");
        var error = await Assert.ThrowsAsync<BusinessException>(()=>service.GetQuoteAsync(new Asset{Symbol="AAPL",Category=new AssetCategory{Name="Stocks"}}));
        Assert.Equal(503,error.StatusCode);
    }
    private static MarketDataService Service(ProviderHandler handler, IMemoryCache cache, string? stockKey = null) => new(new ClientFactory(handler), cache,
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["MarketData:Enabled"] = "true", ["MarketData:TwelveDataApiKey"] = stockKey }).Build(), TimeProvider.System);
    private class ClientFactory(HttpMessageHandler handler) : IHttpClientFactory { public HttpClient CreateClient(string name) => new(handler, false); }
    private class ProviderHandler(string body, HttpStatusCode status = HttpStatusCode.OK, string expectedHost = "api.kraken.com") : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++; Assert.Equal(expectedHost, request.RequestUri!.Host);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
