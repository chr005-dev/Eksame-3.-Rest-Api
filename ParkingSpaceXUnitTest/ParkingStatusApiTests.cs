using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rest_Api.Controllers;
using Rest_Api.Model;

namespace ParkingSpaceXUnitTest;

public class ParkingStatusApiTests
{
    private const string TestKey = "test-only-parking-status-key";

    [Fact]
    public async Task ValidKeyAllowsStatusUpdateWithJsonBoolean()
    {
        using var factory = CreateFactory(TestKey);
        using var client = CreateClient(factory);
        using var request = CreateStatusRequest();
        request.Headers.Add("X-Api-Key", TestKey);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var space = await response.Content.ReadFromJsonAsync<ParkingSpace>();
        Assert.NotNull(space);
        Assert.True(space.IsOccupied);
    }

    [Theory]
    [InlineData(TestKey, null)]
    [InlineData(TestKey, "incorrect-test-key")]
    [InlineData("", TestKey)]
    public async Task MissingOrInvalidCredentialsDoNotUpdateStatus(string configuredKey, string? requestKey)
    {
        using var factory = CreateFactory(configuredKey);
        using var client = CreateClient(factory);
        using var request = CreateStatusRequest();
        if (requestKey != null)
        {
            request.Headers.Add("X-Api-Key", requestKey);
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var space = await client.GetFromJsonAsync<ParkingSpace>("/Parking/1");
        Assert.NotNull(space);
        Assert.False(space.IsOccupied);
    }

    [Fact]
    public async Task MultipleHeaderValuesAreRejectedEvenWhenOneIsValid()
    {
        using var factory = CreateFactory(TestKey);
        using var client = CreateClient(factory);
        using var request = CreateStatusRequest();
        request.Headers.Add("X-Api-Key", new[] { TestKey, "incorrect-test-key" });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/Parking")]
    [InlineData("/Parking/1")]
    public async Task ParkingReadsRemainAccessibleWithoutKey(string path)
    {
        using var factory = CreateFactory(TestKey);
        using var client = CreateClient(factory);

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ConfiguredLoginIssuesValidJwtWithoutAuthorizingSensorWrites()
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using var factory = CreateFactory(TestKey, builder =>
        {
            builder.UseSetting("Jwt:Key", secret);
            builder.UseSetting("Jwt:AdminUsername", "test-admin");
            builder.UseSetting("Jwt:AdminPassword", password);
            builder.UseSetting("Jwt:Issuer", "test-issuer");
            builder.UseSetting("Jwt:Audience", "test-audience");
        });
        using var client = CreateClient(factory);
        using var rejectedLogin = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-admin", password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, rejectedLogin.StatusCode);

        using var response = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-admin", password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);

        using var scope = factory.Services.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Headers.Authorization = $"Bearer {login.Token}";
        var auth = await context.AuthenticateAsync();
        Assert.True(auth.Succeeded);
        Assert.True(auth.Principal!.IsInRole("Admin"));
        Assert.Equal("Admin", login.Role);

        using var request = CreateStatusRequest();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        using var status = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, status.StatusCode);
    }

    [Fact]
    public async Task MissingJwtSecretLeavesHealthAvailableButDisablesLogin()
    {
        using var factory = CreateFactory(TestKey, builder => builder.UseSetting("Jwt:Key", ""));
        using var client = CreateClient(factory);
        using var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-admin", password = "unused" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, login.StatusCode);
    }

    private sealed record LoginResponse(string Token, string Role);

    private static WebApplicationFactory<ParkingController> CreateFactory(string configuredKey, Action<IWebHostBuilder>? configure = null) =>
        new WebApplicationFactory<ParkingController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=(local);Database=UnusedSmartParkingTest;Integrated Security=true");
            builder.UseSetting("RaspberryPi:ApiKey", configuredKey);
            configure?.Invoke(builder);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IParkingRepository>();
                services.AddSingleton<IParkingRepository, ParkingRepository>();
            });
        });

    private static HttpClient CreateClient(WebApplicationFactory<ParkingController> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static HttpRequestMessage CreateStatusRequest() =>
        new(HttpMethod.Post, "/Parking/1/status") { Content = JsonContent.Create(true) };
}
