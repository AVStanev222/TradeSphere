using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TradeSphere.Api.Services;
using TradeSphere.Api.Data;
using TradeSphere.Api.DTOs;
using TradeSphere.Api.Models;
using Xunit;
namespace TradeSphere.Tests;

public class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute() { if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TRADESPHERE_TEST_SQL"))) Skip = "Set TRADESPHERE_TEST_SQL to a SQL Server connection string to run real database tests."; }
}
public partial class SqlServerIntegrationTests : IAsyncLifetime
{
    private WebApplicationFactory<Program>? factory;
    public async Task InitializeAsync()
    {
        var source = Environment.GetEnvironmentVariable("TRADESPHERE_TEST_SQL"); if (string.IsNullOrEmpty(source)) return;
        var connection = new SqlConnectionStringBuilder(source) { InitialCatalog = "TradeSphereTests_" + Guid.NewGuid().ToString("N") };
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Development").ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connection.ConnectionString,
            ["Database:Initialize"] = "false",
            ["MarketData:Enabled"] = "false",
            ["Seed:DemoUsers"] = "false",
            ["Trading:StartingBalance"] = "10000",
            ["Jwt:Key"] = "integration-test-signing-secret-more-than-32-characters"
        })));
        using var scope = factory.Services.CreateScope(); await SeedData.InitializeAsync(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<IConfiguration>());
    }
    public async Task DisposeAsync()
    {
        if (factory == null) return;
        using var scope = factory.Services.CreateScope(); await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync(); await factory.DisposeAsync();
    }
    private async Task<HttpClient> Register()
    {
        var client = factory!.CreateClient(); client.DefaultRequestHeaders.Add("X-TradeSphere-Client", "web");
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = $"{Guid.NewGuid():N}@test.local", fullName = "Integration Tester", password = "Integration123!" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return client;
    }
    private async Task<int> AssetId(HttpClient client) => (await client.GetFromJsonAsync<PageResult<AssetDto>>("/api/assets?search=AAPL"))!.Items.Single().Id;
    [SqlServerFact]
    public async Task BuySellRoundTripAndLogout()
    {
        using var client = await Register(); var id = await AssetId(client);
        var initial = await client.GetFromJsonAsync<System.Text.Json.Nodes.JsonObject>("/api/portfolio");
        Assert.Equal(10000m, initial!["walletBalance"]!.GetValue<decimal>());
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/transactions", new { assetId = id, quantity = 2, type = "Buy" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/transactions", new { assetId = id, quantity = 2, type = "Sell" })).StatusCode);
        var result = await client.GetFromJsonAsync<System.Text.Json.Nodes.JsonObject>("/api/portfolio");
        Assert.Equal(10000m, result!["walletBalance"]!.GetValue<decimal>()); Assert.Empty(result["holdings"]!.AsArray());
        var history = await client.GetFromJsonAsync<PageResult<System.Text.Json.Nodes.JsonObject>>("/api/transactions?type=Sell&sortBy=amount&direction=desc&pageSize=1");
        Assert.Equal(1, history!.TotalCount); Assert.Single(history.Items);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/logout", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
    [SqlServerFact]
    public async Task RejectedTradesLeaveAllTablesUnchanged()
    {
        using var client = await Register(); var id = await AssetId(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/transactions", new { assetId = id, quantity = 1000, type = "Buy" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/transactions", new { assetId = id, quantity = 1, type = "Sell" })).StatusCode);
        var p = await client.GetFromJsonAsync<System.Text.Json.Nodes.JsonObject>("/api/portfolio"); Assert.Equal(10000m, p!["walletBalance"]!.GetValue<decimal>()); Assert.Empty(p["holdings"]!.AsArray());
        var t = await client.GetFromJsonAsync<PageResult<System.Text.Json.Nodes.JsonObject>>("/api/transactions"); Assert.Equal(0, t!.TotalCount);
    }
    [SqlServerFact]
    public async Task ConcurrentBuysCannotOverspend()
    {
        using var client = await Register(); var id = await AssetId(client);
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostAsJsonAsync("/api/transactions", new { assetId = id, quantity = 30, type = "Buy" })));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created);
        Assert.All(results.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Conflict }));
        var p = await client.GetFromJsonAsync<System.Text.Json.Nodes.JsonObject>("/api/portfolio"); Assert.Equal(3173.5m, p!["walletBalance"]!.GetValue<decimal>()); Assert.Equal(30m, p["holdings"]![0]!["quantity"]!.GetValue<decimal>());
    }
    [SqlServerFact]
    public async Task UserCannotAccessAdminOrOtherUsersHoldings()
    {
        using var a = await Register(); using var b = await Register(); var id = await AssetId(a);
        Assert.Equal(HttpStatusCode.Created, (await a.PostAsJsonAsync("/api/transactions", new { assetId = id, quantity = 1, type = "Buy" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await b.PostAsJsonAsync("/api/assets", new { symbol = "TEST", name = "Test asset", description = "Test", currentPrice = 1, categoryId = 1 })).StatusCode);
        var p = await b.GetFromJsonAsync<System.Text.Json.Nodes.JsonObject>("/api/portfolio"); Assert.Empty(p!["holdings"]!.AsArray());
        var t = await b.GetFromJsonAsync<PageResult<System.Text.Json.Nodes.JsonObject>>("/api/transactions"); Assert.Equal(0, t!.TotalCount);
    }
    [SqlServerFact]
    public async Task AdminCrudAndReferencedAssetProtection()
    {
        using var client = await Register(); var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me");
        using (var scope = factory!.Services.CreateScope()) { var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(); var u = await users.FindByIdAsync(me!.Id); Assert.True((await users.AddToRoleAsync(u!, "Admin")).Succeeded); }
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { email = me!.Email, password = "Integration123!" })).StatusCode);
        var c = await client.PostAsJsonAsync("/api/categories", new { name = "Test-" + Guid.NewGuid().ToString("N"), description = "Integration category" }); Assert.Equal(HttpStatusCode.Created, c.StatusCode);
        var categoryId = (await c.Content.ReadFromJsonAsync<System.Text.Json.Nodes.JsonObject>())!["id"]!.GetValue<int>();
        var asset = new { symbol = "T" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), name = "Test asset", description = "Integration asset", currentPrice = 12.5m, categoryId };
        var created = await client.PostAsJsonAsync("/api/assets", asset); Assert.Equal(HttpStatusCode.Created, created.StatusCode); var id = (await created.Content.ReadFromJsonAsync<AssetDto>())!.Id;
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/assets/{id}", asset with { currentPrice = 15m })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/transactions", new { assetId = id, quantity = 1, type = "Buy" })).StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/assets/{id}") { Content = JsonContent.Create(new { }) }; Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(request)).StatusCode);
        var search = await client.GetFromJsonAsync<PageResult<AssetDto>>($"/api/assets?categoryId={categoryId}&search={asset.symbol}&sortBy=price&direction=desc&pageSize=1"); Assert.Equal(id, search!.Items.Single().Id);
    }
    [SqlServerFact]
    public async Task LiveExecutionUsesProviderPriceAndRollsBackWhenFeedExpires()
    {
        var feed = new ControlledFeed();
        using var liveFactory = factory!.WithWebHostBuilder(b => b.ConfigureServices(services =>
        {
            services.RemoveAll<IMarketDataService>(); services.AddSingleton<IMarketDataService>(feed);
        }));
        using var client = liveFactory.CreateClient(); client.DefaultRequestHeaders.Add("X-TradeSphere-Client", "web");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/auth/register", new {email=$"{Guid.NewGuid():N}@test.local",fullName="Live Price Tester",password="Integration123!"})).StatusCode);
        var id = await AssetId(client);
        var buy = await client.PostAsJsonAsync("/api/transactions", new {assetId=id,quantity=2,type="Buy"});
        Assert.Equal(HttpStatusCode.Created, buy.StatusCode);
        var trade = await buy.Content.ReadFromJsonAsync<System.Text.Json.Nodes.JsonObject>();
        Assert.Equal(123.4567m, trade!["unitPrice"]!.GetValue<decimal>()); Assert.Equal(246.9134m, trade["totalAmount"]!.GetValue<decimal>());
        feed.Expired = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.PostAsJsonAsync("/api/transactions",new {assetId=id,quantity=1,type="Sell"})).StatusCode);
        var p = await client.GetFromJsonAsync<System.Text.Json.Nodes.JsonObject>("/api/portfolio");
        Assert.Equal(9753.0866m,p!["walletBalance"]!.GetValue<decimal>()); Assert.Equal(2m,p["holdings"]![0]!["quantity"]!.GetValue<decimal>());
        var history = await client.GetFromJsonAsync<PageResult<System.Text.Json.Nodes.JsonObject>>("/api/transactions"); Assert.Equal(1,history!.TotalCount);
        feed.Expired = false; feed.Unavailable = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.PostAsJsonAsync("/api/transactions",new {assetId=id,quantity=1,type="Buy"})).StatusCode);
        history = await client.GetFromJsonAsync<PageResult<System.Text.Json.Nodes.JsonObject>>("/api/transactions"); Assert.Equal(1,history!.TotalCount);
    }
    private class ControlledFeed : IMarketDataService
    {
        public bool Expired { get; set; }
        public bool Unavailable { get; set; }
        public string? GetProvider(Asset asset) => "Kraken";
        public Task<MarketQuote> GetQuoteAsync(Asset asset, CancellationToken ct = default)
        {
            if(Unavailable) throw new BusinessException("Feed unavailable",503);
            return Task.FromResult(new MarketQuote(asset.Symbol,123.4567m,"Kraken",DateTimeOffset.UtcNow.AddMinutes(Expired?-5:0),null,true,10,true));
        }
        public Task<MarketHistory> GetHistoryAsync(Asset asset,string range,CancellationToken ct=default) => throw new NotSupportedException();
    }

}
