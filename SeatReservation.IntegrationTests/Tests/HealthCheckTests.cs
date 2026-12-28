using SeatReservation.IntegrationTests.Fixtures;

namespace SeatReservation.IntegrationTests.Tests;

[Collection(AspireCollection.Name)]
public sealed class HealthCheckTests(AspireAppFixture fixture)
{
    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        using var client = fixture.CreateApiClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AliveEndpoint_ReturnsOk()
    {
        using var client = fixture.CreateApiClient();

        using var response = await client.GetAsync("/alive");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
