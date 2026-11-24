using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TradeSphere.Api.Models;
namespace TradeSphere.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider provider, IConfiguration config)
    {
        var db = provider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        var roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "User" }) if (!await roles.RoleExistsAsync(role)) Ensure(await roles.CreateAsync(new IdentityRole(role)));
        if (!await db.AssetCategories.AnyAsync())
        {
            db.AssetCategories.AddRange(new AssetCategory { Name = "Stocks", Description = "Shares in publicly listed companies." }, new AssetCategory { Name = "Crypto", Description = "Simulated digital assets." }, new AssetCategory { Name = "ETFs", Description = "Diversified exchange-traded funds." });
            await db.SaveChangesAsync();
        }
        if (!await db.Assets.AnyAsync())
        {
            var c = await db.AssetCategories.ToDictionaryAsync(x => x.Name, x => x.Id);
            (string Symbol, string Name, decimal Price, string Category, string Description)[] assets = [
                ("AAPL", "Apple Inc.", 227.55m, "Stocks", "Consumer electronics, software, and services."),
                ("MSFT", "Microsoft", 428.76m, "Stocks", "Enterprise software, cloud computing, and productivity tools."),
                ("NVDA", "NVIDIA", 138.25m, "Stocks", "Accelerated computing and graphics technology."),
                ("GOOGL", "Alphabet", 175.98m, "Stocks", "Search, digital advertising, and cloud services."),
                ("AMZN", "Amazon", 208.91m, "Stocks", "Global commerce and cloud infrastructure."),
                ("TSLA", "Tesla", 352.56m, "Stocks", "Electric vehicles and energy systems."),
                ("META", "Meta Platforms", 589.24m, "Stocks", "Social applications and digital communication."),
                ("BTC", "Bitcoin", 97425.80m, "Crypto", "A decentralized digital currency on the Bitcoin network."),
                ("ETH", "Ethereum", 3326.45m, "Crypto", "A programmable blockchain network, represented as a simulated asset."),
                ("SOL", "Solana", 241.35m, "Crypto", "A blockchain platform for decentralized applications."),
                ("SPY", "SPDR S&P 500 ETF", 596.80m, "ETFs", "A fund tracking a broad basket of US companies."),
                ("QQQ", "Invesco QQQ Trust", 505.79m, "ETFs", "A fund tracking the Nasdaq-100 index.") ];
            db.Assets.AddRange(assets.Select(a => new Asset { Symbol = a.Symbol, Name = a.Name, CurrentPrice = a.Price, CategoryId = c[a.Category], Description = a.Description }));
            await db.SaveChangesAsync();
        }
        if (!config.GetValue<bool>("Seed:DemoUsers")) return;
        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (email, name, role, key) in new[] { ("admin@tradesphere.local", "Alex Morgan", "Admin", "AdminPassword"), ("demo@tradesphere.local", "Jordan Taylor", "User", "UserPassword") })
        {
            if (await users.FindByEmailAsync(email) != null) continue;
            await using var tx = await db.Database.BeginTransactionAsync();
            var user = new ApplicationUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
            Ensure(await users.CreateAsync(user, config[$"Seed:{key}"] ?? throw new InvalidOperationException($"Seed:{key} is required.")));
            Ensure(await users.AddToRoleAsync(user, role));
            db.Wallets.Add(new Wallet { UserId = user.Id, Balance = config.GetValue<decimal>("Trading:StartingBalance", 10000) });
            await db.SaveChangesAsync(); await tx.CommitAsync();
        }
    }
    private static void Ensure(IdentityResult r) { if (!r.Succeeded) throw new InvalidOperationException(string.Join(" ", r.Errors.Select(x => x.Description))); }
}
