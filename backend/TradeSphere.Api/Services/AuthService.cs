using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
namespace TradeSphere.Api.Services;

public class AuthService(UserManager<ApplicationUser> users, IConfiguration config)
{
    public async Task<UserDto> DescribeAsync(ApplicationUser user) => new(user.Id, user.Email!, user.FullName,
        (await users.GetRolesAsync(user)).Contains("Admin") ? "Admin" : "User", user.IsActive, user.CreatedAt);
    public async Task<string> CreateTokenAsync(ApplicationUser user)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.Email!),
            new("stamp", user.SecurityStamp!), new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) };
        claims.AddRange((await users.GetRolesAsync(user)).Select(r => new Claim(ClaimTypes.Role, r)));
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            expires: DateTime.UtcNow.AddHours(2), signingCredentials: new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
