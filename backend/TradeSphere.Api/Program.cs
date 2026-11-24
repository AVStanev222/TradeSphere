using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TradeSphere.Api.Data;
using TradeSphere.Api.Models;
using TradeSphere.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var key = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Configure Jwt:Key with a random secret of at least 32 characters.");
if (key.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");
var initialBalance = builder.Configuration.GetValue<decimal>("Trading:StartingBalance", 10000);
if (initialBalance < 0 || initialBalance > 1000000000 || decimal.Round(initialBalance, 4) != initialBalance) throw new InvalidOperationException("Trading:StartingBalance must be 0–1,000,000,000 with at most four decimals.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddIdentityCore<ApplicationUser>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 10;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
}).AddRoles<IdentityRole>().AddSignInManager().AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        ClockSkew = TimeSpan.FromSeconds(15)
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx => { if (string.IsNullOrEmpty(ctx.Request.Headers.Authorization)) ctx.Token = ctx.Request.Cookies["tradesphere_session"]; return Task.CompletedTask; },
        OnTokenValidated = async ctx =>
        {
            var users = ctx.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(ctx.Principal!.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (user == null || !user.IsActive || user.SecurityStamp != ctx.Principal!.FindFirstValue("stamp") || await users.IsLockedOutAsync(user)) ctx.Fail("Session revoked.");
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient("market-data", c => { c.Timeout = TimeSpan.FromSeconds(12); c.DefaultRequestHeaders.UserAgent.ParseAdd("TradeSphere-SchoolProject/1.0"); }).RemoveAllLoggers();
builder.Services.AddSingleton<IMarketDataService, MarketDataService>();
builder.Services.AddHostedService<MarketPriceUpdater>();
builder.Services.AddScoped<AuthService>(); builder.Services.AddScoped<TradingService>();
builder.Services.AddControllers().AddJsonOptions(o => { o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)); o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString; });
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen(o => o.SupportNonNullableReferenceTypes()); builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 150, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var app = builder.Build();
app.UseExceptionHandler(error => error.Run(async ctx =>
{
    var ex = ctx.Features.Get<IExceptionHandlerFeature>()!.Error;
    // EF can wrap transient SQL failures in more than one exception layer.
    var sql = ex as SqlException ?? ex.GetBaseException() as SqlException;
    var status = ex is BusinessException business ? business.StatusCode : sql?.Number is 2601 or 2627 or 547 or 1205 ? 409 : 500;
    var title = ex is BusinessException ? ex.Message : status == 409 ? "The record changed or is referenced by another record. Refresh and try again." : "The service could not complete your request. Check the API and SQL Server connection.";
    if (status == 500) app.Logger.LogError(ex, "Request failed: {TraceId}", ctx.TraceIdentifier);
    ctx.Response.StatusCode = status;
    await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = title, Extensions = { ["traceId"] = ctx.TraceIdentifier } });
}));
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.Headers.CacheControl = "no-store";
    // Cookie-authenticated mutations must originate from our JSON client. A cross-site HTML form cannot send this header/content type.
    if (ctx.Request.Method is "POST" or "PUT" or "DELETE" or "PATCH")
    {
        if (!ctx.Request.HasJsonContentType() || ctx.Request.Headers["X-TradeSphere-Client"] != "web")
        { ctx.Response.StatusCode = 400; await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = 400, Title = "Send application/json and X-TradeSphere-Client: web." }); return; }
    }
    await next();
});
app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(o => o.UseRequestInterceptor("request => { request.headers[\"X-TradeSphere-Client\"] = \"web\"; if ([\"POST\", \"PUT\", \"DELETE\"].includes(request.method.toUpperCase())) request.headers[\"Content-Type\"] = \"application/json\"; return request; }")); }
app.MapControllers();
app.MapGet("/health", async (AppDbContext db) =>
{
    try { return await db.Database.CanConnectAsync() ? Results.Ok(new { status = "healthy", database = "SQL Server" }) : Results.Problem("SQL Server is unavailable.", statusCode: 503); }
    catch { return Results.Problem("SQL Server is unavailable.", statusCode: 503); }
}).AllowAnonymous();
if (builder.Configuration.GetValue<bool>("Database:Initialize") || args.Contains("--initialize-db"))
{
    using var scope = app.Services.CreateScope(); await SeedData.InitializeAsync(scope.ServiceProvider, builder.Configuration);
    if (args.Contains("--initialize-db")) return;
}
app.Run();
public partial class Program { }
