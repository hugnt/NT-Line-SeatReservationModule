using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Adapters.In.Contracts.Seats;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.IntegrationTests.Fixtures;
using SeatReservation.IntegrationTests.Helpers;

namespace SeatReservation.IntegrationTests.Tests;

[Collection(AspireCollection.Name)]
public sealed class SeatMapTests(AspireAppFixture fixture)
{
    private const int ExpectedTotalSeats = 72; // 9 rows (A-I) x 8 columns (1-8)

    [Theory]
    [InlineData("v1")]
    [InlineData("v2")]
    public async Task GetSeats_ReturnsOkWithAll72Seats(string version)
    {
        using var client = fixture.CreateApiClient();

        using var response = await client.GetSeatsAsync(version);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.ReadJsonAsync<SeatResponse>();
        Assert.NotNull(payload);
        Assert.Equal(ExpectedTotalSeats, payload.Seats.Count);
    }

    [Fact]
    public async Task GetSeats_InvalidatesCacheImmediately_WhenSeatStateChanges()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();
        const string seatId = "C1";

        // 1. Prime the seats cache
        using var initialResponse = await client.GetSeatsAsync("v2");
        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);
        var initialMap = await initialResponse.ReadJsonAsync<SeatResponse>();
        Assert.NotNull(initialMap);
        Assert.Equal(SeatStatus.Available, initialMap.Seats.Single(s => s.Id == seatId).Status);

        // 2. Hold seat -> should invalidate seat cache immediately
        using var holdResponse = await client.HoldSeatsV2Async(guestId, [seatId]);
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(hold);

        // 3. Query seats immediately (no sleep) -> must reflect Locked
        using var afterHoldResponse = await client.GetSeatsAsync("v2");
        Assert.Equal(HttpStatusCode.OK, afterHoldResponse.StatusCode);
        var afterHoldMap = await afterHoldResponse.ReadJsonAsync<SeatResponse>();
        Assert.NotNull(afterHoldMap);
        Assert.Equal(SeatStatus.Locked, afterHoldMap.Seats.Single(s => s.Id == seatId).Status);

        // 4. Release seat -> should invalidate seat cache immediately
        using var releaseResponse = await client.ReleaseReservationAsync(guestId, hold.ReservationId);
        Assert.Equal(HttpStatusCode.NoContent, releaseResponse.StatusCode);

        // 5. Query seats immediately (no sleep) -> must reflect Available again
        using var afterReleaseResponse = await client.GetSeatsAsync("v2");
        Assert.Equal(HttpStatusCode.OK, afterReleaseResponse.StatusCode);
        var afterReleaseMap = await afterReleaseResponse.ReadJsonAsync<SeatResponse>();
        Assert.NotNull(afterReleaseMap);
        Assert.Equal(SeatStatus.Available, afterReleaseMap.Seats.Single(s => s.Id == seatId).Status);
    }
}
