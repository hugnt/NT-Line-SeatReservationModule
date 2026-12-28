using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Adapters.In.Contracts.Seats;
using SeatReservation.API.Adapters.In.Endpoints;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.IntegrationTests.Fixtures;
using SeatReservation.IntegrationTests.Helpers;

namespace SeatReservation.IntegrationTests.Tests;

[Collection(AspireCollection.Name)]
public sealed class HoldSeatsTests(AspireAppFixture fixture)
{
    [Fact]
    public async Task HoldSeats_ConcurrentRequestsForSameSeat_OneCreatedAndOneConflict()
    {
        using var client = fixture.CreateApiClient();
        var guest1 = HttpClientExtensions.NewGuestId();
        var guest2 = HttpClientExtensions.NewGuestId();
        const string seatId = "A1";

        var task1 = client.HoldSeatsV2Async(guest1, [seatId]);
        var task2 = client.HoldSeatsV2Async(guest2, [seatId]);
        var responses = await Task.WhenAll(task1, task2);

        try
        {
            var statusCodes = responses.Select(r => r.StatusCode).ToList();
            Assert.Single(statusCodes, s => s == HttpStatusCode.Created);
            Assert.Single(statusCodes, s => s == HttpStatusCode.Conflict);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    [Fact]
    public async Task HoldSeats_AllOrNothing_DoesNotLockAvailableSeatWhenAnotherConflicts()
    {
        using var client = fixture.CreateApiClient();
        var guest1 = HttpClientExtensions.NewGuestId();
        var guest2 = HttpClientExtensions.NewGuestId();

        // Guest 1 holds B1
        using var hold1 = await client.HoldSeatsV2Async(guest1, ["B1"]);
        Assert.Equal(HttpStatusCode.Created, hold1.StatusCode);

        // Guest 2 attempts to hold B1 and B2 atomically -> must fail with 409
        using var hold2 = await client.HoldSeatsV2Async(guest2, ["B1", "B2"]);
        Assert.Equal(HttpStatusCode.Conflict, hold2.StatusCode);

        // B2 must remain Available (not partially locked)
        using var seatsResponse = await client.GetSeatsAsync("v2");
        Assert.Equal(HttpStatusCode.OK, seatsResponse.StatusCode);
        var seatMap = await seatsResponse.ReadJsonAsync<SeatResponse>();
        Assert.NotNull(seatMap);
        Assert.Equal(SeatStatus.Locked, seatMap.Seats.Single(s => s.Id == "B1").Status);
        Assert.Equal(SeatStatus.Available, seatMap.Seats.Single(s => s.Id == "B2").Status);
    }

    [Fact]
    public async Task HoldSeats_ExceedingPermitLimitInWindow_Returns429TooManyRequests()
    {
        using var client = fixture.CreateApiClient();
        var dedicatedGuestId = HttpClientExtensions.NewGuestId();
        var permitLimit = RateLimitPolicies.HoldSeatsLimits.PermitLimit;

        for (var i = 0; i < permitLimit; i++)
        {
            using var response = await client.HoldSeatsV2Async(dedicatedGuestId, ["A2"]);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        using var throttledResponse = await client.HoldSeatsV2Async(dedicatedGuestId, ["A2"]);
        Assert.Equal(HttpStatusCode.TooManyRequests, throttledResponse.StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidHoldSeatPayloads))]
    public async Task HoldSeats_InvalidRequest_Returns400ProblemDetails(string[] seatIds)
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();

        using var response = await client.HoldSeatsV2Async(guestId, seatIds);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadProblemDetailsAsync();
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
    }

    public static IEnumerable<object[]> InvalidHoldSeatPayloads()
    {
        // Unpaired Sweetbox seat in row I
        yield return [new[] { "I1" }];
        // Out-of-range seat code
        yield return [new[] { "Z9" }];
        // Exceeds max 8 seats per booking
        yield return [new[] { "A3", "A4", "A5", "A6", "A7", "A8", "B3", "B4", "B5" }];
    }

    [Fact]
    public async Task HoldSeats_SetsExpiresAtAroundConfigured5MinuteTtl()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();
        var beforeRequest = DateTimeOffset.UtcNow;

        using var response = await client.HoldSeatsV2Async(guestId, ["A3"]);
        var afterRequest = DateTimeOffset.UtcNow;

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var hold = await response.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(hold);
        Assert.NotNull(hold.ExpiresAt);

        var expectedMin = beforeRequest.AddMinutes(4.5);
        var expectedMax = afterRequest.AddMinutes(5.5);
        Assert.InRange(hold.ExpiresAt.Value, expectedMin, expectedMax);
    }
}
