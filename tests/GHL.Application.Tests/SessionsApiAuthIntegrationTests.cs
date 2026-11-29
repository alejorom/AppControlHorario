using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using GHL.Application.DTOs;
using GHL.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace GHL.Application.Tests;

public class SessionsApiAuthIntegrationTests : IClassFixture<SessionsApiAuthIntegrationTests.ApiFactory>
{
    private const string TestSigningKey = "TestOnly_SuperSecretSigningKey_AtLeast32Bytes!";
    private const string TestIssuer = "GHL.Tests";
    private const string TestAudience = "GHL.Api";

    private readonly ApiFactory _factory;

    public SessionsApiAuthIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ClockIn_WithoutToken_Returns401Unauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/sessions/clock-in", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ClockIn_WithValidJwtToken_CreatesSessionForTokenUser()
    {
        const string expectedUserId = "jwt-user-42";
        var token = CreateJwtToken(expectedUserId);

        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync("/api/sessions/clock-in", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var createdSession = await response.Content.ReadFromJsonAsync<WorkSessionDto>();
        Assert.NotNull(createdSession);
        Assert.Equal(expectedUserId, createdSession.UserId);
        Assert.True(createdSession.IsActive);
    }

    private static string CreateJwtToken(string userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: [new Claim(ClaimTypes.NameIdentifier, userId)],
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"GHLWebApiTestDb_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Jwt:SigningKey", TestSigningKey);
            builder.UseSetting("Jwt:Issuer", TestIssuer);
            builder.UseSetting("Jwt:Audience", TestAudience);

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<GHLDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<GHLDbContext>>();
                services.AddDbContext<GHLDbContext>(options => options.UseInMemoryDatabase(_dbName));
            });
        }
    }
}
