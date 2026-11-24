using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
namespace TradeSphere.Api.Controllers;

[ApiController, Route("api/portfolio"), Authorize]
public class PortfolioController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var wallet = await db.Wallets.AsNoTracking().SingleAsync(x => x.UserId == id);
        var holdings = await db.PortfolioHoldings.AsNoTracking().Where(x => x.UserId == id).OrderBy(x => x.Asset.Symbol)
            .Select(x => new HoldingDto(x.AssetId, x.Asset.Symbol, x.Asset.Name, x.Asset.Category.Name, x.Quantity, x.AveragePurchasePrice, x.Asset.CurrentPrice,
                x.Quantity * x.Asset.CurrentPrice, x.Quantity * x.AveragePurchasePrice, x.Quantity * (x.Asset.CurrentPrice - x.AveragePurchasePrice))).ToListAsync();
        var portfolioValue = holdings.Sum(x => x.Value);
        var costBasis = holdings.Sum(x => x.CostBasis);
        return Ok(new
        {
            walletBalance = wallet.Balance,
            portfolioValue,
            totalEquity = wallet.Balance + portfolioValue,
            costBasis,
            profitLoss = portfolioValue - costBasis,
            holdings
        });
    }
    [HttpGet("activity")]
    public async Task<IActionResult> Activity()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        // Executed trade volume is historical fact; seed prices do not imply market price history.
        var points = await db.Transactions.AsNoTracking().Where(x => x.UserId == id)
            .GroupBy(x => x.CreatedAt.Date).Select(g => new { date = g.Key, buyVolume = g.Where(x => x.Type == Models.TradeType.Buy).Sum(x => x.TotalAmount), sellVolume = g.Where(x => x.Type == Models.TradeType.Sell).Sum(x => x.TotalAmount) })
            .OrderByDescending(x => x.date).Take(30).ToListAsync();
        return Ok(points.OrderBy(x => x.date));
    }
}
