using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.IntegrationTests.Fixtures;
using SeatReservation.IntegrationTests.Helpers;

namespace SeatReservation.IntegrationTests.Tests;

[Collection(AspireCollection.Name)]
public sealed class ReservationLifecycleTests(AspireAppFixture fixture)
{
    [Theory]
    [MemberData(nameof(PaymentProviderCases))]
    public async Task V2Lifecycle_HoldConfirmAndDownloadTicket_FollowsHateoasLinks(
        PaymentProvider provider,
        string[] seatIds)
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();
        var contactInfo = $"{provider.ToString().ToLowerInvariant()}@example.com";

        // 1. Hold seats (including a Sweetbox pair)
        using var holdResponse = await client.HoldSeatsV2Async(guestId, seatIds);
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(hold);
        Assert.Equal(ReservationStatus.Locked, hold.Status);
        Assert.Equal(seatIds.Length, hold.Seats.Count);

        // Verify HATEOAS links when Locked
        Assert.NotNull(hold.Links.Self);
        Assert.False(string.IsNullOrWhiteSpace(hold.Links.Self.Href));
        Assert.NotNull(hold.Links.ConfirmPayment);
        Assert.NotNull(hold.Links.ReleaseSeat);
        Assert.Null(hold.Links.DownloadETicket);

        // 2. Confirm payment using HATEOAS confirm-payment link
        var confirmRequest = new ConfirmReservationRequest
        {
            PaymentProvider = provider,
            ContactInfo = contactInfo
        };
        using var confirmResponse = await client.SendLinkAsync(
            hold.Links.ConfirmPayment!,
            guestId: guestId,
            body: confirmRequest);

        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmed = await confirmResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(confirmed);
        Assert.Equal(ReservationStatus.Confirmed, confirmed.Status);
        Assert.Equal(provider, confirmed.PaymentProvider);
        Assert.NotNull(confirmed.InvoiceId);
        Assert.False(string.IsNullOrWhiteSpace(confirmed.InvoiceNumber));

        // Verify HATEOAS links transitioned to Confirmed
        Assert.NotNull(confirmed.Links.Self);
        Assert.Null(confirmed.Links.ConfirmPayment);
        Assert.Null(confirmed.Links.ReleaseSeat);
        Assert.NotNull(confirmed.Links.DownloadETicket);

        // 3. Download e-ticket using HATEOAS download-eticket link
        using var ticketResponse = await client.SendLinkAsync(confirmed.Links.DownloadETicket!);
        Assert.Equal(HttpStatusCode.OK, ticketResponse.StatusCode);
        var ticket = await ticketResponse.ReadJsonAsync<TicketResponse>();
        Assert.NotNull(ticket);
        Assert.Equal(confirmed.ReservationId, ticket.ReservationId);
        Assert.Equal(confirmed.InvoiceNumber, ticket.InvoiceNumber);
        Assert.Equal(confirmed.TotalAmount, ticket.TotalAmount);
        Assert.Equal(provider, ticket.PaymentProvider);
        Assert.Equal(contactInfo, ticket.ContactInfo);
        Assert.False(string.IsNullOrWhiteSpace(ticket.TicketCode));
        Assert.Equal(seatIds.OrderBy(x => x), ticket.Seats.Select(s => s.Id).OrderBy(x => x));
    }

    public static IEnumerable<object[]> PaymentProviderCases()
    {
        yield return [PaymentProvider.Momo, new[] { "E1", "I1", "I2" }];
        yield return [PaymentProvider.Vnpay, new[] { "E2", "I3", "I4" }];
        yield return [PaymentProvider.Cash, new[] { "E3", "I5", "I6" }];
    }

    [Fact]
    public async Task ReleaseReservation_Returns204AndAllowsAnotherGuestToHoldSameSeat()
    {
        using var client = fixture.CreateApiClient();
        var guest1 = HttpClientExtensions.NewGuestId();
        var guest2 = HttpClientExtensions.NewGuestId();
        const string seatId = "F1";

        using var hold1Response = await client.HoldSeatsV2Async(guest1, [seatId]);
        Assert.Equal(HttpStatusCode.Created, hold1Response.StatusCode);
        var hold1 = await hold1Response.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(hold1?.Links.ReleaseSeat);

        using var releaseResponse = await client.SendLinkAsync(hold1.Links.ReleaseSeat!, guestId: guest1);
        Assert.Equal(HttpStatusCode.NoContent, releaseResponse.StatusCode);

        using var hold2Response = await client.HoldSeatsV2Async(guest2, [seatId]);
        Assert.Equal(HttpStatusCode.Created, hold2Response.StatusCode);
    }

    [Fact]
    public async Task ConfirmAndRelease_ByDifferentGuest_Return403Forbidden()
    {
        using var client = fixture.CreateApiClient();
        var ownerGuestId = HttpClientExtensions.NewGuestId();
        var otherGuestId = HttpClientExtensions.NewGuestId();

        using var holdResponse = await client.HoldSeatsV2Async(ownerGuestId, ["F2"]);
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(hold);

        using var confirmByOther = await client.ConfirmReservationV2Async(
            otherGuestId,
            hold.ReservationId,
            new ConfirmReservationRequest { PaymentProvider = PaymentProvider.Cash });
        Assert.Equal(HttpStatusCode.Forbidden, confirmByOther.StatusCode);

        using var releaseByOther = await client.ReleaseReservationAsync(otherGuestId, hold.ReservationId);
        Assert.Equal(HttpStatusCode.Forbidden, releaseByOther.StatusCode);
    }

    [Fact]
    public async Task NonExistentReservation_GetConfirmReleaseAndTicket_AllReturn404NotFound()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();
        var missingId = Guid.NewGuid();

        using var getResponse = await client.GetReservationAsync(missingId);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);

        using var confirmResponse = await client.ConfirmReservationV2Async(
            guestId,
            missingId,
            new ConfirmReservationRequest { PaymentProvider = PaymentProvider.Cash });
        Assert.Equal(HttpStatusCode.NotFound, confirmResponse.StatusCode);

        using var releaseResponse = await client.ReleaseReservationAsync(guestId, missingId);
        Assert.Equal(HttpStatusCode.NotFound, releaseResponse.StatusCode);

        using var ticketResponse = await client.GetTicketAsync(missingId);
        Assert.Equal(HttpStatusCode.NotFound, ticketResponse.StatusCode);
    }

    [Fact]
    public async Task ReleaseAfterConfirmed_ReturnsActualErrorStatusFromHandler()
    {
        using var client = fixture.CreateApiClient();
        var guestId = HttpClientExtensions.NewGuestId();

        using var holdResponse = await client.HoldSeatsV2Async(guestId, ["F3"]);
        Assert.Equal(HttpStatusCode.Created, holdResponse.StatusCode);
        var hold = await holdResponse.ReadJsonAsync<ReservationResponseV2>();
        Assert.NotNull(hold);

        using var confirmResponse = await client.ConfirmReservationV2Async(
            guestId,
            hold.ReservationId,
            new ConfirmReservationRequest { PaymentProvider = PaymentProvider.Cash });
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);

        // Note: ReservationService.ConfirmAsync removes the hold from holdCache, and ReleaseAsync
        // only checks holdCache (returning DomainErrors.Reservation.NotFound -> 404 Not Found)
        // rather than checking invoiceRepository to return 400 Bad Request / 409 Conflict.
        using var releaseResponse = await client.ReleaseReservationAsync(guestId, hold.ReservationId);
        Assert.Equal(HttpStatusCode.NotFound, releaseResponse.StatusCode);
    }
}
