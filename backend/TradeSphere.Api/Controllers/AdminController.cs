using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using TradeSphere.Api.Services;
namespace TradeSphere.Api.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = "Admin")]
public class AdminController(AppDbContext db, UserManager<ApplicationUser> users, AuthService auth) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard() => Ok(new
    {
        users = await db.Users.CountAsync(),
        assets = await db.Assets.CountAsync(),
        categories = await db.AssetCategories.CountAsync(),
        transactions = await db.Transactions.CountAsync(),
        virtualVolume = await db.Transactions.SumAsync(x => (decimal?)x.TotalAmount) ?? 0
    });
    [HttpGet("users")]
    public async Task<ActionResult<PageResult<UserDto>>> Users([FromQuery] PageQuery filter)
    {
        var q = db.Users.AsNoTracking(); var count = await q.CountAsync();
        var list = await q.OrderBy(x => x.Email).Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync();
        var result = new List<UserDto>(); foreach (var user in list) result.Add(await auth.DescribeAsync(user));
        return new PageResult<UserDto>(result, count, filter.Page, filter.PageSize);
    }
    [HttpPut("users/{id}")]
    public async Task<ActionResult<UserDto>> Update(string id, ManageUserRequest request)
    {
        if (id == User.FindFirstValue(ClaimTypes.NameIdentifier) && (!request.IsActive || request.Role != "Admin")) throw new BusinessException("You cannot deactivate or demote your own admin account.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await users.FindByIdAsync(id); if (user == null) return NotFound();
        var roles = await users.GetRolesAsync(user);
        if (roles.Contains("Admin") && (!request.IsActive || request.Role != "Admin"))
        {
            var activeAdmins = await (from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id where u.IsActive && r.Name == "Admin" select u.Id).CountAsync();
            if (activeAdmins <= 1 && user.IsActive) throw new BusinessException("At least one active administrator is required.");
        }
        Ensure(await users.RemoveFromRolesAsync(user, roles));
        Ensure(await users.AddToRoleAsync(user, request.Role));
        user.IsActive = request.IsActive;
        Ensure(await users.UpdateAsync(user));
        Ensure(await users.UpdateSecurityStampAsync(user));
        await tx.CommitAsync(); return await auth.DescribeAsync(user);
    }
    private static void Ensure(IdentityResult r) { if (!r.Succeeded) throw new BusinessException(string.Join(" ", r.Errors.Select(x => x.Description))); }
}
