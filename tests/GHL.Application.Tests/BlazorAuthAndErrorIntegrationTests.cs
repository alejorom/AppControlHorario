extern alias BlazorApp;

using System.Net;
using System.Text.RegularExpressions;
using GHL.Domain.Entities;
using GHL.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GHL.Application.Tests;

public class BlazorAuthAndErrorIntegrationTests : IClassFixture<BlazorAuthAndErrorIntegrationTests.BlazorFactory>
{
    private readonly BlazorFactory _factory;

    public BlazorAuthAndErrorIntegrationTests(BlazorFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/history")]
    [InlineData("/statistics")]
    [InlineData("/settings")]
    public async Task ProtectedPages_WhenAnonymous_RedirectToLogin(string path)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.StartsWith("/Account/Login", response.Headers.Location.AbsolutePath, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("/Account/Login")]
    [InlineData("/Account/Register")]
    [InlineData("/Account/ForgotPassword")]
    [InlineData("/Account/ResetPassword")]
    [InlineData("/Account/ConfirmEmail")]
    [InlineData("/Account/ConfirmEmailChange")]
    [InlineData("/Error")]
    public async Task PublicAccountAndErrorPages_WhenAnonymous_Return200Ok(string path)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WhenDatabaseUnavailable_ShowsGenericMessageWithoutInternalDetails()
    {
        using var failingFactory = new FailingLoginBlazorFactory();
        using var client = failingFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
            HandleCookies = true
        });

        var loginPageHtml = await client.GetStringAsync("/Account/Login");
        var tokenMatch = Regex.Match(
            loginPageHtml,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        Assert.True(tokenMatch.Success, "Antiforgery token not found on /Account/Login");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = tokenMatch.Groups[1].Value,
            ["email"] = "user@example.com",
            ["password"] = "Password123!",
            ["rememberMe"] = "false",
            ["returnUrl"] = "/"
        });

        var response = await client.PostAsync("/Account/PerformLogin", form);
        var responseHtml = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("El servicio no está disponible temporalmente", responseHtml);
        Assert.DoesNotContain("internal-sql-server-01", responseHtml);
        Assert.DoesNotContain("GHLWorkHours_SecretDb", responseHtml);
    }

    public class BlazorFactory : WebApplicationFactory<BlazorApp::Program>
    {
        private readonly string _dbName = $"GHLBlazorTestDb_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<GHLDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<GHLDbContext>>();
                services.AddDbContext<GHLDbContext>(options => options.UseInMemoryDatabase(_dbName));
            });
        }
    }

    private sealed class FailingLoginBlazorFactory : BlazorFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<SignInManager<ApplicationUser>>();
                services.AddScoped<SignInManager<ApplicationUser>, FailingSignInManager>();
            });
        }
    }

    private sealed class FailingSignInManager(
        UserManager<ApplicationUser> userManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        ILogger<SignInManager<ApplicationUser>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<ApplicationUser> confirmation)
        : SignInManager<ApplicationUser>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
    {
        public override Task<SignInResult> PasswordSignInAsync(
            string userName,
            string password,
            bool isPersistent,
            bool lockoutOnFailure)
        {
            throw new InvalidOperationException(
                "Simulated failure connecting to server 'internal-sql-server-01' and database 'GHLWorkHours_SecretDb'.");
        }
    }
}
