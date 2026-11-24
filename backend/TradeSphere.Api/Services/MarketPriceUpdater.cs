using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
namespace TradeSphere.Api.Services;

public static class MarketPrices
{
    public static Task<int> SaveAsync(AppDbContext db, int assetId, MarketQuote quote, CancellationToken ct) => db.Assets
        .Where(x => x.Id == assetId && x.Symbol == quote.Symbol && (x.PriceUpdatedAt == null || x.PriceUpdatedAt <= quote.RetrievedAt.UtcDateTime))
        .ExecuteUpdateAsync(s => s.SetProperty(x => x.CurrentPrice, quote.Price).SetProperty(x => x.PriceSource, quote.Source).SetProperty(x => x.PriceUpdatedAt, quote.RetrievedAt.UtcDateTime), ct);
}
public class MarketPriceUpdater(IServiceScopeFactory scopes, IConfiguration config, ILogger<MarketPriceUpdater> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!config.GetValue<bool>("MarketData:Enabled", true)) return;
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        var stockIndex = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var market = scope.ServiceProvider.GetRequiredService<IMarketDataService>();
                var assets = await db.Assets.AsNoTracking().Include(x => x.Category).OrderBy(x => x.Id).ToListAsync(stoppingToken);
                // Crypto refreshes every cycle. Rotate one equity per cycle to respect free-plan quotas.
                var stocks = assets.Where(x => market.GetProvider(x) == "Twelve Data").ToList();
                var selected = assets.Where(x => market.GetProvider(x) == "Kraken").ToList();
                if (stocks.Count > 0) selected.Add(stocks[stockIndex++ % stocks.Count]);
                foreach (var asset in selected)
                {
                    try { var quote = await market.GetQuoteAsync(asset, stoppingToken); await MarketPrices.SaveAsync(db, asset.Id, quote, stoppingToken); }
                    catch (BusinessException ex) { logger.LogWarning("Market refresh unavailable for {Symbol}: {Reason}", asset.Symbol, ex.Message); }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning("Market refresh could not finish ({ExceptionType}).", ex.GetType().Name); }
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        }
    }
}
