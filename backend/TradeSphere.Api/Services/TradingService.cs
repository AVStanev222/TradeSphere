using System.Data;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
namespace TradeSphere.Api.Services;

public sealed class BusinessException(string message, int statusCode = 400) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
public record TradeCalculation(decimal Balance, decimal Quantity, decimal AveragePrice, decimal Total);
public static class TradeMath
{
    public static TradeCalculation Calculate(TradeType type, decimal balance, decimal owned, decimal average, decimal price, decimal quantity)
    {
        if (!Enum.IsDefined(type)) throw new BusinessException("Invalid trade type.");
        if (quantity <= 0 || quantity > 1000000000m || decimal.Round(quantity, 8) != quantity) throw new BusinessException("Quantity must be positive with at most eight decimals.");
        if (price <= 0) throw new BusinessException("Asset price must be positive.");
        decimal total = decimal.Round(price * quantity, 4, MidpointRounding.AwayFromZero);
        if (total <= 0) throw new BusinessException("Trade value must be at least $0.0001.");
        if (type == TradeType.Buy)
        {
            if (total > balance) throw new BusinessException("Insufficient virtual balance.");
            if (owned + quantity >= 100000000000m) throw new BusinessException("Holding quantity limit exceeded.");
            var newAverage = decimal.Round((owned * average + total) / (owned + quantity), 8, MidpointRounding.AwayFromZero);
            return new(balance - total, owned + quantity, newAverage, total);
        }
        if (quantity > owned) throw new BusinessException("You cannot sell more than you own.");
        if (balance + total >= 1000000000000000m) throw new BusinessException("Wallet balance limit exceeded.");
        return new(balance + total, owned - quantity, owned == quantity ? 0 : average, total);
    }
}
public class TradingService(AppDbContext db, IMarketDataService market, TimeProvider clock)
{
    public async Task<TransactionDto> ExecuteAsync(string userId, TradeRequest request, CancellationToken ct = default)
    {
        // Obtain data before acquiring SQL locks. Provider failure never falls back to a seed price.
        var instrument = await db.Assets.AsNoTracking().Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == request.AssetId, ct)
            ?? throw new BusinessException("Asset not found.", 404);
        var liveQuote = market.GetProvider(instrument) == null ? null : await market.GetQuoteAsync(instrument, ct);
        if (liveQuote != null && (!liveQuote.IsLive || !liveQuote.IsFresh(clock.GetUtcNow()))) throw new BusinessException("A fresh market quote is required to trade this asset.", 503);
        // Serializable isolation holds the wallet and holding locks until commit, preventing overspending/overselling.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var wallet = await db.Wallets.SingleOrDefaultAsync(x => x.UserId == userId, ct)
            ?? throw new BusinessException("Wallet not found.", 404);
        var asset = await db.Assets.Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == request.AssetId, ct)
            ?? throw new BusinessException("Asset not found.", 404);
        if (asset.Symbol != instrument.Symbol || market.GetProvider(asset) != market.GetProvider(instrument)) throw new BusinessException("Asset settings changed. Refresh and try again.", 409);
        if (liveQuote != null)
        {
            if (liveQuote.Symbol != asset.Symbol || liveQuote.Source != market.GetProvider(asset) || !liveQuote.IsFresh(clock.GetUtcNow())) throw new BusinessException("The market quote has expired or does not match this asset.", 503);
            asset.CurrentPrice = MarketDataService.ValidatePrice(liveQuote.Price);
            asset.PriceSource = liveQuote.Source;
            asset.PriceUpdatedAt = liveQuote.RetrievedAt.UtcDateTime;
        }
        var holding = await db.PortfolioHoldings.SingleOrDefaultAsync(x => x.UserId == userId && x.AssetId == asset.Id, ct);
        var result = TradeMath.Calculate(request.Type, wallet.Balance, holding?.Quantity ?? 0, holding?.AveragePurchasePrice ?? 0, asset.CurrentPrice, request.Quantity);
        wallet.Balance = result.Balance;
        if (result.Quantity == 0 && holding != null) db.PortfolioHoldings.Remove(holding);
        else if (holding != null) { holding.Quantity = result.Quantity; holding.AveragePurchasePrice = result.AveragePrice; }
        else db.PortfolioHoldings.Add(new PortfolioHolding { UserId = userId, AssetId = asset.Id, Quantity = result.Quantity, AveragePurchasePrice = result.AveragePrice });
        var trade = new Transaction { UserId = userId, AssetId = asset.Id, Type = request.Type, Quantity = request.Quantity, UnitPrice = asset.CurrentPrice, TotalAmount = result.Total };
        db.Transactions.Add(trade);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(trade.Id, asset.Id, asset.Symbol, asset.Name, trade.Type, trade.Quantity, trade.UnitPrice, trade.TotalAmount, trade.CreatedAt);
    }
}
