using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using Xunit;

namespace TradeSphere.Tests;

public partial class SqlServerIntegrationTests
{
    private async Task<HttpClient> RegisterAdmin()
    {
        var client = await Register();
        var me = (await client.GetFromJsonAsync<UserDto>("/api/auth/me"))!;
        using (var scope = factory!.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByIdAsync(me.Id))!;
            Assert.True((await users.RemoveFromRoleAsync(user, "User")).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, "Admin")).Succeeded);
        }
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { email = me.Email, password = "Integration123!" })).StatusCode);
        return client;
    }

    private static async Task<HttpResponseMessage> Delete(HttpClient client, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, path) { Content = JsonContent.Create(new { }) };
        return await client.SendAsync(request);
    }

    [SqlServerFact]
    public async Task CategoriesAndAssetsSupportCompleteCrudWithReferenceAndUniquenessChecks()
    {
        using var admin = await RegisterAdmin();
        var category = new { name = "Assignment category", description = "CRUD demonstration" };
        var createdCategory = await admin.PostAsJsonAsync("/api/categories", category);
        Assert.Equal(HttpStatusCode.Created, createdCategory.StatusCode);
        var categoryPath = createdCategory.Headers.Location!.ToString();
        var categoryId = (await createdCategory.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<int>();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(categoryPath)).StatusCode);
        Assert.Contains((await admin.GetFromJsonAsync<List<JsonObject>>("/api/categories"))!, c => c["id"]!.GetValue<int>() == categoryId);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/categories", category)).StatusCode);
        var updatedCategory = await admin.PutAsJsonAsync(categoryPath, category with { name = "Updated category" });
        Assert.Equal(HttpStatusCode.OK, updatedCategory.StatusCode);
        Assert.Equal("Updated category", (await updatedCategory.Content.ReadFromJsonAsync<JsonObject>())!["name"]!.GetValue<string>());

        var asset = new { symbol = "ASSIGN", name = "Assignment asset", description = "CRUD asset", currentPrice = 12.5000m, categoryId };
        var createdAsset = await admin.PostAsJsonAsync("/api/assets", asset);
        Assert.Equal(HttpStatusCode.Created, createdAsset.StatusCode);
        var assetPath = createdAsset.Headers.Location!.ToString();
        Assert.Equal("ASSIGN", (await admin.GetFromJsonAsync<AssetDto>(assetPath))!.Symbol);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/assets", asset)).StatusCode);
        var updatedAsset = await admin.PutAsJsonAsync(assetPath, asset with { name = "Updated asset", currentPrice = 15.1234m });
        Assert.Equal(HttpStatusCode.OK, updatedAsset.StatusCode);
        var persisted = (await admin.GetFromJsonAsync<AssetDto>(assetPath))!;
        Assert.Equal("Updated asset", persisted.Name);
        Assert.Equal(15.1234m, persisted.CurrentPrice);
        Assert.Equal(HttpStatusCode.Conflict, (await Delete(admin, categoryPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(admin, assetPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(assetPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(admin, categoryPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(categoryPath)).StatusCode);
    }

    [SqlServerFact]
    public async Task InvalidResourceTradeAndQueryInputsAreRejectedWithoutPersistingChanges()
    {
        using var admin = await RegisterAdmin();
        var initial = (await admin.GetFromJsonAsync<PageResult<AssetDto>>("/api/assets"))!;
        var asset = new { symbol = "VALID", name = "Valid asset", description = "Validation example", currentPrice = 1m, categoryId = 1 };
        var invalidAssets = new[]
        {
            asset with { name = " a " }, asset with { name = "   " },
            asset with { symbol = "lowercase" }, asset with { symbol = "TOO-LONG-SYMBOL" },
            asset with { currentPrice = 0 }, asset with { currentPrice = -1 },
            asset with { currentPrice = 1.12345m }, asset with { categoryId = int.MaxValue },
            asset with { description = "   " }
        };
        foreach (var invalid in invalidAssets)
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/assets", invalid)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/categories", new { name = " a ", description = "Invalid name" })).StatusCode);
        var me = (await admin.GetFromJsonAsync<UserDto>("/api/auth/me"))!;
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/auth/profile", new { fullName = " a " })).StatusCode);
        Assert.Equal(me.FullName, (await admin.GetFromJsonAsync<UserDto>("/api/auth/me"))!.FullName);

        var assetId = await AssetId(admin);
        foreach (var quantity in new[] { "0", "-1", "0.000000001", "1000000001" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/transactions", new { assetId, quantity, type = "Buy" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/transactions", new { assetId, quantity = 1, type = "Invalid" })).StatusCode);
        foreach (var query in new[] { "page=0", "pageSize=0", "pageSize=101", "sortBy=invalid", "direction=invalid", "categoryId=0" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/assets?" + query)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/transactions?from=2026-12-01&to=2026-01-01")).StatusCode);
        Assert.Equal(initial.TotalCount, (await admin.GetFromJsonAsync<PageResult<AssetDto>>("/api/assets"))!.TotalCount);
        Assert.Equal(0, (await admin.GetFromJsonAsync<PageResult<TransactionDto>>("/api/transactions"))!.TotalCount);
        Assert.Equal(10000m, (await admin.GetFromJsonAsync<JsonObject>("/api/portfolio"))!["walletBalance"]!.GetValue<decimal>());
    }

    [SqlServerFact]
    public async Task CombinedAssetSearchCategorySortingAndPaginationReturnStableCompleteResults()
    {
        using var client = await Register();
        List<Asset> fixtures;
        int categoryId;
        using (var scope = factory!.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var category = new AssetCategory { Name = "Query fixtures", Description = "Combined query checks" };
            db.AssetCategories.Add(category);
            await db.SaveChangesAsync();
            categoryId = category.Id;
            fixtures = Enumerable.Range(0, 5).Select(i => new Asset
            {
                Symbol = $"QUERY{i}", Name = $"Needle asset {4 - i}", Description = "Query fixture",
                CategoryId = categoryId, CurrentPrice = 10 + i / 2,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(i / 2)
            }).ToList();
            db.Assets.AddRange(fixtures);
            // A matching keyword in another category and a nonmatching name in this category must be excluded.
            db.Assets.Add(new Asset { Symbol = "OTHER", Name = "Needle other", Description = "Other category", CategoryId = 1, CurrentPrice = 1 });
            db.Assets.Add(new Asset { Symbol = "OUTSIDE", Name = "Unrelated asset", Description = "Different keyword", CategoryId = categoryId, CurrentPrice = 1 });
            await db.SaveChangesAsync();
        }
        foreach (var sort in new[] { "name", "price", "date" })
        foreach (var direction in new[] { "asc", "desc" })
        {
            Func<Asset, IComparable> key = sort switch { "price" => a => a.CurrentPrice, "date" => a => a.CreatedAt, _ => a => a.Name };
            var expected = (direction == "asc" ? fixtures.OrderBy(key) : fixtures.OrderByDescending(key)).ThenBy(a => a.Id).Select(a => a.Id).ToArray();
            var received = new List<int>();
            for (var page = 1; page <= 3; page++)
            {
                var result = (await client.GetFromJsonAsync<PageResult<AssetDto>>($"/api/assets?search=needle&categoryId={categoryId}&sortBy={sort}&direction={direction}&page={page}&pageSize=2"))!;
                Assert.Equal(5, result.TotalCount);
                Assert.Equal(3, result.TotalPages);
                Assert.Equal(page, result.Page);
                Assert.Equal(2, result.PageSize);
                Assert.Equal(page == 3 ? 1 : 2, result.Items.Count);
                received.AddRange(result.Items.Select(a => a.Id));
            }
            Assert.Equal(expected, received);
        }
        var beyondLastPage = (await client.GetFromJsonAsync<PageResult<AssetDto>>($"/api/assets?search=needle&categoryId={categoryId}&page=4&pageSize=2"))!;
        Assert.Empty(beyondLastPage.Items);
        Assert.Equal(5, beyondLastPage.TotalCount);
    }

    [SqlServerFact]
    public async Task RoleChangesAndDeactivationRevokeSessionsAndRegistrationCannotAssignAdmin()
    {
        using var admin = await RegisterAdmin();
        using var user = await Register();
        var me = (await user.GetFromJsonAsync<UserDto>("/api/auth/me"))!;
        Assert.Equal("User", me.Role);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/admin/users/{me.Id}", new { role = "Admin", isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.PostAsJsonAsync("/api/auth/login", new { email = me.Email, password = "Integration123!" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/admin/users/{me.Id}", new { role = "User", isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.PostAsJsonAsync("/api/auth/login", new { email = me.Email, password = "Integration123!" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/admin/users/{me.Id}", new { role = "User", isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.PostAsJsonAsync("/api/auth/login", new { email = me.Email, password = "Integration123!" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PutAsJsonAsync($"/api/admin/users/{me.Id}", new { role = "Admin", isActive = true })).StatusCode);

        var adminMe = (await admin.GetFromJsonAsync<UserDto>("/api/auth/me"))!;
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/admin/users/{adminMe.Id}", new { role = "User", isActive = false })).StatusCode);
        using var registration = factory!.CreateClient();
        registration.DefaultRequestHeaders.Add("X-TradeSphere-Client", "web");
        Assert.Equal(HttpStatusCode.Created, (await registration.PostAsJsonAsync("/api/auth/register", new { email = $"{Guid.NewGuid():N}@test.local", fullName = "Role injection", password = "Integration123!", role = "Admin" })).StatusCode);
        Assert.Equal("User", (await registration.GetFromJsonAsync<UserDto>("/api/auth/me"))!.Role);
    }

    [SqlServerFact]
    public async Task SqlServerEnforcesConstraintsAndSeedInitializationIsRepeatable()
    {
        using var client = await Register();
        var me = (await client.GetFromJsonAsync<UserDto>("/api/auth/me"))!;
        var assetId = await AssetId(client);
        using var scope = factory!.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await SeedData.InitializeAsync(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<IConfiguration>());
        Assert.Equal(3, await db.AssetCategories.CountAsync());
        Assert.Equal(12, await db.Assets.CountAsync());
        Assert.Equal(2, await db.Roles.CountAsync());
        Assert.Equal(1, await db.Users.CountAsync());
        Assert.Equal(1, await db.Wallets.CountAsync());
        var negativeWallet = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Wallets SET Balance = -1 WHERE UserId = {me.Id}"));
        Assert.Equal(547, negativeWallet.Number);
        var invalidPrice = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Assets SET CurrentPrice = 0 WHERE Id = {assetId}"));
        Assert.Equal(547, invalidPrice.Number);
        var invalidForeignKey = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Assets SET CategoryId = {int.MaxValue} WHERE Id = {assetId}"));
        Assert.Equal(547, invalidForeignKey.Number);
        var duplicateWallet = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Wallets (UserId, Balance) VALUES ({me.Id}, 0)"));
        Assert.Contains(duplicateWallet.Number, new[] { 2601, 2627 });
        var invalidTradeType = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Transactions (UserId, AssetId, Type, Quantity, UnitPrice, TotalAmount, CreatedAt) VALUES ({me.Id}, {assetId}, 'Bad', 1, 1, 1, SYSUTCDATETIME())"));
        Assert.Equal(547, invalidTradeType.Number);
        var invalidQuantity = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO PortfolioHoldings (UserId, AssetId, Quantity, AveragePurchasePrice) VALUES ({me.Id}, {assetId}, 0, 1)"));
        Assert.Equal(547, invalidQuantity.Number);
        Assert.Equal(10000m, (await db.Wallets.AsNoTracking().SingleAsync()).Balance);
        Assert.Empty(await db.Transactions.ToListAsync());
        Assert.Empty(await db.PortfolioHoldings.ToListAsync());
    }
}
