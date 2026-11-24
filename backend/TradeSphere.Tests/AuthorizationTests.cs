using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace TradeSphere.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Development").ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Database:Initialize"] = "false", ["MarketData:Enabled"] = "false",
        ["Jwt:Key"] = "test-only-signing-key-with-at-least-32-characters"
    }));
}
public class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("/api/assets")]
    [InlineData("/api/categories")]
    [InlineData("/api/portfolio")]
    [InlineData("/api/portfolio/activity")]
    [InlineData("/api/transactions")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/market/assets/1/quote")] [InlineData("/api/market/assets/1/candles")]
    [InlineData("/api/admin/dashboard")]
    [InlineData("/api/admin/users")]
    public async Task PrivateEndpointsRejectAnonymousRequests(string path)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
    }
    [Fact]
    public async Task MutationWithoutJsonClientHeaderIsRejected()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsync("/api/auth/login", new StringContent("{}"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    [Fact]
    public async Task InvalidRegistrationIsRejectedBeforeDatabaseAccess()
    {
        using var client = factory.CreateClient(); client.DefaultRequestHeaders.Add("X-TradeSphere-Client", "web");
        var response = await client.PostAsync("/api/auth/register", new StringContent("{\"email\":\"invalid\",\"fullName\":\"x\",\"password\":\"short\"}", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    [Theory]
    [InlineData(" a ")]
    [InlineData("\tЯ\t")]
    [InlineData("   ")]
    public async Task RegistrationValidatesTrimmedNameBeforeDatabaseAccess(string fullName)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-TradeSphere-Client", "web");
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = "valid@test.local", fullName, password = "ValidPassword123!" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
