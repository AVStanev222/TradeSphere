using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Services;
namespace TradeSphere.Api.Controllers;

[ApiController, Route("api/transactions"), Authorize]
public class TransactionsController(AppDbContext db, TradingService trading) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TransactionDto>> Trade(TradeRequest request, CancellationToken ct) =>
        StatusCode(201, await trading.ExecuteAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, request, ct));
    [HttpGet]
    public async Task<ActionResult<PageResult<TransactionDto>>> List([FromQuery] TransactionQuery filter, CancellationToken ct)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var q = db.Transactions.AsNoTracking().Where(x => x.UserId == id);
        if (filter.Type.HasValue) q = q.Where(x => x.Type == filter.Type);
        if (filter.From.HasValue) q = q.Where(x => x.CreatedAt >= filter.From.Value);
        if (filter.To.HasValue) q = q.Where(x => x.CreatedAt <= filter.To.Value);
        var count = await q.CountAsync(ct);
        bool desc = filter.Direction == "desc";
        var sorted = filter.SortBy == "amount"
            ? (desc ? q.OrderByDescending(x => x.TotalAmount) : q.OrderBy(x => x.TotalAmount))
            : (desc ? q.OrderByDescending(x => x.CreatedAt) : q.OrderBy(x => x.CreatedAt));
        var items = await sorted.ThenBy(x => x.Id).Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize)
            .Select(x => new TransactionDto(x.Id, x.AssetId, x.Asset.Symbol, x.Asset.Name, x.Type, x.Quantity, x.UnitPrice, x.TotalAmount, x.CreatedAt)).ToListAsync(ct);
        return new PageResult<TransactionDto>(items, count, filter.Page, filter.PageSize);
    }
}
