using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using TradeSphere.Api.Services;
namespace TradeSphere.Api.Controllers;

[ApiController, Route("api/market/assets/{id:int}"), Authorize]
public class MarketController(AppDbContext db, IMarketDataService market) : ControllerBase
{
    [HttpGet("quote")]
    public async Task<ActionResult<MarketQuote>> Quote(int id, CancellationToken ct)
    {
        var asset = await Asset(id, ct);
        var quote = await market.GetQuoteAsync(asset, ct);
        if (!quote.IsFresh(DateTimeOffset.UtcNow)) throw new BusinessException("The market quote has expired. Refresh before trading.", 503);
        if (quote.IsLive) await MarketPrices.SaveAsync(db, id, quote, ct);
        return quote;
    }
    [HttpGet("candles")]
    public async Task<ActionResult<MarketHistory>> Candles(int id, [FromQuery] MarketHistoryQuery query, CancellationToken ct) => await market.GetHistoryAsync(await Asset(id, ct), query.Range, ct);
    private async Task<Asset> Asset(int id, CancellationToken ct) => await db.Assets.AsNoTracking().Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new BusinessException("Asset not found.", 404);
}
