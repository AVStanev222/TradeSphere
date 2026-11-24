using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using TradeSphere.Api.Services;
namespace TradeSphere.Api.Controllers;

[ApiController, Route("api/categories"), Authorize]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List() => Ok(await db.AssetCategories.AsNoTracking().OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Description }).ToListAsync());
    [HttpGet("{id:int}")] public async Task<IActionResult> Get(int id) => await db.AssetCategories.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.Id, x.Name, x.Description }).SingleOrDefaultAsync() is { } category ? Ok(category) : NotFound();
    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CategoryRequest request)
    {
        await Validate(request.Name); var category = new AssetCategory { Name = request.Name.Trim(), Description = request.Description.Trim() };
        db.AssetCategories.Add(category); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = category.Id }, new { category.Id, category.Name, category.Description });
    }
    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, CategoryRequest request)
    {
        var category = await db.AssetCategories.FindAsync(id); if (category == null) return NotFound();
        await Validate(request.Name, id); category.Name = request.Name.Trim(); category.Description = request.Description.Trim(); await db.SaveChangesAsync(); return Ok(new { category.Id, category.Name, category.Description });
    }
    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.AssetCategories.FindAsync(id); if (category == null) return NotFound();
        if (await db.Assets.AnyAsync(x => x.CategoryId == id)) throw new BusinessException("Move or delete assets in this category first.", 409);
        db.AssetCategories.Remove(category); await db.SaveChangesAsync(); return NoContent();
    }
    private async Task Validate(string name, int id = 0)
    {
        if (await db.AssetCategories.AnyAsync(x => x.Name == name.Trim() && x.Id != id)) throw new BusinessException("Category name already exists.", 409);
    }
}
