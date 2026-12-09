using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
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
    public async Task ProductionCorsPreflightMatchesFrontendAccessContract()
    {
        using var factory = CreateFactory(TestKey);
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(HttpMethod.Options, "/Parking");
        request.Headers.Add("Origin", "https://frontend.example");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("GET", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task ConfiguredLoginIssuesValidJwtWithoutAuthorizingSensorWrites()
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using var factory = CreateAdminFactory(password);
        using var client = CreateClient(factory);
        using var rejectedLogin = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-admin", password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, rejectedLogin.StatusCode);

        using var response = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-admin", password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var responseJson = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(new[] { "role", "token" }, responseJson.RootElement.EnumerateObject()
            .Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.Equal("Admin", login.Role);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(login.Token);
        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains("test-audience", jwt.Audiences);
        Assert.Equal("test-admin", jwt.Subject);
        Assert.Contains(jwt.Claims, claim => claim.Type == System.Security.Claims.ClaimTypes.Name && claim.Value == "test-admin");
        Assert.Contains(jwt.Claims, claim => claim.Type == System.Security.Claims.ClaimTypes.Role && claim.Value == "Admin");
        Assert.InRange(jwt.ValidTo, DateTime.UtcNow.AddMinutes(119), DateTime.UtcNow.AddMinutes(121));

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
    public async Task LoginReturnsServiceUnavailableWhenRequiredConfigurationIsMissing()
    {
        using var factory = CreateFactory(TestKey);
        using var client = CreateClient(factory);

        using var response = await client.PostAsJsonAsync("/api/auth/login", new { username = "admin", password = "unused" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task OnlyAdminCanDeleteParkingSpace()
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using var factory = CreateAdminFactory(password);
        using var client = CreateClient(factory);
        using var sensorRequest = new HttpRequestMessage(HttpMethod.Delete, "/Parking/1");
        sensorRequest.Headers.Add("X-Api-Key", TestKey);
        using var denied = await client.SendAsync(sensorRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-admin", password });
        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        using var deleted = await client.DeleteAsync("/Parking/1");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var remaining = await client.GetFromJsonAsync<ParkingSpace[]>("/Parking");
        Assert.NotNull(remaining);
        Assert.DoesNotContain(remaining, space => space.Id == 1);
        using var missing = await client.DeleteAsync("/Parking/1");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task CreatesParkingSpacesWithTextTypesAndRejectsOtherValues()
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using var factory = CreateAdminFactory(password);
        using var client = CreateClient(factory);
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { username = "test-admin", password });
        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        foreach (var (type, spaceNumber) in new[] { ("normal", 41), ("el", 42), ("handicappet", 43) })
        {
            using var response = await client.PostAsJsonAsync("/Parking", new { type, spaceNumber });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            using var created = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(type, created.RootElement.GetProperty("type").GetString());

            var location = response.Headers.Location;
            Assert.NotNull(location);
            using var fetched = JsonDocument.Parse(await client.GetStringAsync(location));
            Assert.Equal(type, fetched.RootElement.GetProperty("type").GetString());
        }

        foreach (var input in new object[]
        {
            new { spaceNumber = 44 },
            new { type = "andet", spaceNumber = 44 },
            new { type = 1, spaceNumber = 44 }
        })
        {
            using var response = await client.PostAsJsonAsync("/Parking", input);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    private sealed record LoginResponse(string Token, string Role);

    private static WebApplicationFactory<ParkingController> CreateAdminFactory(string password) =>
        CreateFactory(TestKey, builder =>
        {
            builder.UseSetting("Jwt:Key", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            builder.UseSetting("Jwt:AdminUsername", "test-admin");
            builder.UseSetting("Jwt:AdminPassword", password);
            builder.UseSetting("Jwt:Issuer", "test-issuer");
            builder.UseSetting("Jwt:Audience", "test-audience");
        });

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
