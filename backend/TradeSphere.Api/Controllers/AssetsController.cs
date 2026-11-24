using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using TradeSphere.Api.Services;
namespace TradeSphere.Api.Controllers;

[ApiController, Route("api/assets"), Authorize]
public class AssetsController(AppDbContext db, IMarketDataService market) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResult<AssetDto>>> List([FromQuery] AssetQuery filter, CancellationToken ct)
    {
        var q = db.Assets.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Search)) { var term = filter.Search.Trim(); q = q.Where(x => x.Name.Contains(term) || x.Symbol.Contains(term)); }
        if (filter.CategoryId.HasValue) q = q.Where(x => x.CategoryId == filter.CategoryId);
        var count = await q.CountAsync(ct);
        bool desc = filter.Direction == "desc";
        var ordered = filter.SortBy switch
        {
            "price" => desc ? q.OrderByDescending(x => x.CurrentPrice) : q.OrderBy(x => x.CurrentPrice),
            "date" => desc ? q.OrderByDescending(x => x.CreatedAt) : q.OrderBy(x => x.CreatedAt),
            _ => desc ? q.OrderByDescending(x => x.Name) : q.OrderBy(x => x.Name)
        };
        var rows = await ordered.ThenBy(x => x.Id).Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).Include(x => x.Category).ToListAsync(ct);
        var items = rows.Select(Map).ToList();
        return new PageResult<AssetDto>(items, count, filter.Page, filter.PageSize);
    }
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AssetDto>> Get(int id)
    {
        var x = await db.Assets.AsNoTracking().Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == id);
        return x == null ? NotFound() : Map(x);
    }
    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<ActionResult<AssetDto>> Create(AssetRequest request)
    {
        await Validate(request);
        var asset = new Asset(); Apply(asset, request); db.Assets.Add(asset);
        await db.SaveChangesAsync();
        await db.Entry(asset).Reference(x => x.Category).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = asset.Id }, Map(asset));
    }
    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<ActionResult<AssetDto>> Update(int id, AssetRequest request)
    {
        var asset = await db.Assets.FindAsync(id);
        if (asset == null) return NotFound();
        await Validate(request, id); Apply(asset, request); asset.PriceSource = "Manual"; asset.PriceUpdatedAt = null; await db.SaveChangesAsync();
        await db.Entry(asset).Reference(x => x.Category).LoadAsync();
        return Map(asset);
    }
    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var asset = await db.Assets.FindAsync(id); if (asset == null) return NotFound();
        if (await db.Transactions.AnyAsync(x => x.AssetId == id) || await db.PortfolioHoldings.AnyAsync(x => x.AssetId == id)) throw new BusinessException("Assets with holdings or transaction history cannot be deleted.", 409);
        db.Assets.Remove(asset); await db.SaveChangesAsync(); return NoContent();
    }
    private async Task Validate(AssetRequest r, int id = 0)
    {
        if (!await db.AssetCategories.AnyAsync(x => x.Id == r.CategoryId)) throw new BusinessException("Category not found.");
        if (await db.Assets.AnyAsync(x => x.Symbol == r.Symbol && x.Id != id)) throw new BusinessException("Symbol already exists.", 409);
    }
    private static void Apply(Asset x, AssetRequest r) { x.Symbol = r.Symbol; x.Name = r.Name.Trim(); x.Description = r.Description.Trim(); x.CurrentPrice = r.CurrentPrice; x.CategoryId = r.CategoryId; }
    private AssetDto Map(Asset x) => new(x.Id, x.Symbol, x.Name, x.Description, x.CurrentPrice, x.CategoryId, x.Category.Name, x.CreatedAt, x.PriceSource, x.PriceUpdatedAt, market.GetProvider(x));
}
