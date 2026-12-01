using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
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

    private static WebApplicationFactory<ParkingController> CreateFactory(string configuredKey) =>
        new WebApplicationFactory<ParkingController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=(local);Database=UnusedSmartParkingTest;Integrated Security=true");
            builder.UseSetting("RaspberryPi:ApiKey", configuredKey);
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
