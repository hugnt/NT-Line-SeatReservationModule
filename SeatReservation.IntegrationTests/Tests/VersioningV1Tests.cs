using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.IntegrationTests.Fixtures;
using SeatReservation.IntegrationTests.Helpers;

namespace SeatReservation.IntegrationTests.Tests;

[Collection(AspireCollection.Name)]
public sealed class VersioningV1Tests(AspireAppFixture fixture)
{
    [Fact]
    public async Task V1_HoldAndConfirm_ReturnsDeprecationHeadersAndDefaultsToCash()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();
        const string seatId = "G1";

        // 1. V1 Hold single seat
        using var holdResponse = await client.HoldSeatV1Async(guestId, seatId);
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);

        // Check deprecation & Sunset headers configured for V1
        Assert.True(
            holdResponse.Headers.TryGetValues("api-deprecated-versions", out var deprecatedVersions),
            "Expected 'api-deprecated-versions' header on V1 response.");
        Assert.Contains(deprecatedVersions, v => v.Contains("1.0", StringComparison.Ordinal));

        Assert.True(
            holdResponse.Headers.TryGetValues("Sunset", out var sunsetValues),
            "Expected 'Sunset' header on V1 response.");
        Assert.NotEmpty(sunsetValues);

        var hold = await holdResponse.ReadJsonAsync<ReservationResponseV1>();
        Assert.NotNull(hold);
        Assert.Equal(seatId, hold.SeatId);
        Assert.Equal(ReservationStatus.Locked, hold.Status);

        // 2. V1 Confirm without payment provider -> defaults to Cash
        using var confirmResponse = await client.ConfirmReservationV1Async(guestId, hold.ReservationId);
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmed = await confirmResponse.ReadJsonAsync<ReservationResponseV1>();
        Assert.NotNull(confirmed);
        Assert.Equal(ReservationStatus.Confirmed, confirmed.Status);
        Assert.False(string.IsNullOrWhiteSpace(confirmed.InvoiceNumber));

        // Verify via V2 reservation detail that payment provider defaulted to Cash
        using var detailResponse = await client.GetReservationAsync(hold.ReservationId, "v2");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await detailResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(detail);
        Assert.Equal(PaymentProvider.Cash, detail.PaymentProvider);
    }

    [Fact]
    public async Task V1_GetTicket_ReturnsOk_FollowingHateoasLink()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();

        using var holdResponse = await client.HoldSeatV1Async(guestId, "G2");
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.ReadJsonAsync<ReservationResponseV1>();
        Assert.NotNull(hold);

        using var confirmResponse = await client.ConfirmReservationV1Async(guestId, hold.ReservationId);
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmed = await confirmResponse.ReadJsonAsync<ReservationResponseV1>();
        Assert.NotNull(confirmed?.Links.DownloadETicket);

        using var ticketResponse = await client.SendLinkAsync(confirmed.Links.DownloadETicket!);
        Assert.Equal(HttpStatusCode.OK, ticketResponse.StatusCode);

        var ticket = await ticketResponse.ReadJsonAsync<TicketResponse>();
        Assert.NotNull(ticket);
        Assert.Equal(hold.ReservationId, ticket.ReservationId);
        Assert.Equal(confirmed.InvoiceNumber, ticket.InvoiceNumber);
        Assert.Equal(PaymentProvider.Cash, ticket.PaymentProvider);
    }
}
