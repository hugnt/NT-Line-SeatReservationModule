using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Adapters.In.Contracts.Shared;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.IntegrationTests.Fixtures;
using SeatReservation.IntegrationTests.Helpers;

namespace SeatReservation.IntegrationTests.Tests;

[Collection(AspireCollection.Name)]
public sealed class IdempotencyTests(AspireAppFixture fixture)
{
    [Fact]
    public async Task HoldSeats_WithDuplicateIdempotencyKey_Replays201AndSameReservationId()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();
        var idempotencyKey = HttpClientExtensions.NewIdempotencyKey();

        using var firstResponse = await client.HoldSeatsV2Async(guestId, ["C2"], idempotencyKey);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.False(firstResponse.Headers.Contains(ApiHeaders.IdempotencyReplay));
        var firstHold = await firstResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(firstHold);

        using var secondResponse = await client.HoldSeatsV2Async(guestId, ["C2"], idempotencyKey);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        Assert.True(secondResponse.Headers.TryGetValues(ApiHeaders.IdempotencyReplay, out var replayValues));
        Assert.Equal("true", replayValues.Single());

        var secondHold = await secondResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(secondHold);
        Assert.Equal(firstHold.ReservationId, secondHold.ReservationId);
    }

    [Fact]
    public async Task ConfirmReservation_WithDuplicateIdempotencyKey_Replays200AndSameInvoice()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();

        using var holdResponse = await client.HoldSeatsV2Async(guestId, ["C3"]);
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(hold);

        var confirmKey = HttpClientExtensions.NewIdempotencyKey();
        var confirmRequest = new ConfirmReservationRequest
        {
            PaymentProvider = PaymentProvider.Momo,
            ContactInfo = "idempotency-test@example.com"
        };

        using var firstConfirm = await client.ConfirmReservationV2Async(guestId, hold.ReservationId, confirmRequest, confirmKey);
        Assert.Equal(HttpStatusCode.OK, firstConfirm.StatusCode);
        Assert.False(firstConfirm.Headers.Contains(ApiHeaders.IdempotencyReplay));
        var firstInvoice = await firstConfirm.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(firstInvoice);
        Assert.NotNull(firstInvoice.InvoiceId);
        Assert.False(string.IsNullOrWhiteSpace(firstInvoice.InvoiceNumber));

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var replayConfirm = await client.ConfirmReservationV2Async(guestId, hold.ReservationId, confirmRequest, confirmKey);
            Assert.Equal(HttpStatusCode.OK, replayConfirm.StatusCode);
            Assert.True(replayConfirm.Headers.TryGetValues(ApiHeaders.IdempotencyReplay, out var replayValues));
            Assert.Equal("true", replayValues.Single());

            var replayInvoice = await replayConfirm.ReadJsonAsync<ReservationResponseV2>();
            Assert.NotNull(replayInvoice);
            Assert.Equal(firstInvoice.InvoiceId, replayInvoice.InvoiceId);
            Assert.Equal(firstInvoice.InvoiceNumber, replayInvoice.InvoiceNumber);
            Assert.Equal(firstInvoice.ReservationId, replayInvoice.ReservationId);
        }
    }
}
