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

[ApiController, Route("api/auth")]
public class AuthController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, AppDbContext db, AuthService auth, IConfiguration config) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = new ApplicationUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), FullName = request.FullName.Trim() };
        var result = await users.CreateAsync(user, request.Password);
        Ensure(result);
        Ensure(await users.AddToRoleAsync(user, "User"));
        db.Wallets.Add(new Wallet { UserId = user.Id, Balance = config.GetValue<decimal>("Trading:StartingBalance", 10000) });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await SetCookie(user);
        return StatusCode(201, new AuthResponse(await auth.DescribeAsync(user)));
    }
    [HttpPost("login"), AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user == null || !user.IsActive) return Unauthorized(new ProblemDetails { Title = "Invalid email or password.", Status = 401 });
        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded) return Unauthorized(new ProblemDetails { Title = "Invalid credentials or account temporarily locked.", Status = 401 });
        await SetCookie(user);
        return new AuthResponse(await auth.DescribeAsync(user));
    }
    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        var user = (await users.GetUserAsync(User))!;
        Ensure(await users.UpdateSecurityStampAsync(user)); // Revoke all of this user's issued JWTs.
        Response.Cookies.Delete("tradesphere_session", CookieOptions());
        return NoContent();
    }
    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UserDto>> Me() => await auth.DescribeAsync((await users.GetUserAsync(User))!);
    [HttpPut("profile"), Authorize]
    public async Task<ActionResult<UserDto>> Profile(ProfileRequest request)
    {
        var user = (await users.GetUserAsync(User))!;
        user.FullName = request.FullName.Trim();
        Ensure(await users.UpdateAsync(user));
        return await auth.DescribeAsync(user);
    }
    private async Task SetCookie(ApplicationUser user) => Response.Cookies.Append("tradesphere_session", await auth.CreateTokenAsync(user), CookieOptions());
    private CookieOptions CookieOptions() => new() { HttpOnly = true, Secure = Request.IsHttps || config.GetValue<bool>("Cookies:Secure"), SameSite = SameSiteMode.Strict, Path = "/", MaxAge = TimeSpan.FromHours(2) };
    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new BusinessException(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
