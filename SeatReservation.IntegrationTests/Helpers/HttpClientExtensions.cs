using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Adapters.In.Contracts.Shared;

namespace SeatReservation.IntegrationTests.Helpers;

public static class HttpClientExtensions
{
    public static readonly JsonSerializerOptions ApiJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static string NewGuestId() => $"guest-{Guid.NewGuid():N}";

    public static string NewIdempotencyKey() => Guid.NewGuid().ToString("N");

    public static Task<HttpResponseMessage> SendWithHeadersAsync(
        this HttpClient client,
        HttpMethod method,
        string requestUri,
        string? guestId = null,
        string? idempotencyKey = null,
        object? body = null,
        CancellationToken ct = default)
    {
        var request = new HttpRequestMessage(method, requestUri);

        if (!string.IsNullOrWhiteSpace(guestId))
        {
            request.Headers.Add(ApiHeaders.GuestId, guestId);
        }

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            request.Headers.Add(ApiHeaders.IdempotencyKey, idempotencyKey);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: ApiJsonOptions);
        }

        return client.SendAsync(request, ct);
    }

    public static Task<HttpResponseMessage> SendLinkAsync(
        this HttpClient client,
        HateoasLink link,
        string? guestId = null,
        string? idempotencyKey = null,
        object? body = null,
        CancellationToken ct = default)
        => client.SendWithHeadersAsync(
            new HttpMethod(link.Method),
            link.Href,
            guestId: guestId,
            idempotencyKey: idempotencyKey,
            body: body,
            ct: ct);

    public static Task<HttpResponseMessage> GetSeatsAsync(
        this HttpClient client,
        string versionSegment = "v2",
        CancellationToken ct = default)
        => client.GetAsync($"/api/{versionSegment}/seats", ct);

    public static Task<HttpResponseMessage> HoldSeatV1Async(
        this HttpClient client,
        string guestId,
        string seatId,
        string? idempotencyKey = null,
        CancellationToken ct = default)
        => client.SendWithHeadersAsync(
            HttpMethod.Post,
            "/api/v1/reservations",
            guestId: guestId,
            idempotencyKey: idempotencyKey,
            body: new HoldSeatRequestV1 { SeatId = seatId },
            ct: ct);

    public static Task<HttpResponseMessage> HoldSeatsV2Async(
        this HttpClient client,
        string guestId,
        IEnumerable<string> seatIds,
        string? idempotencyKey = null,
        CancellationToken ct = default)
        => client.SendWithHeadersAsync(
            HttpMethod.Post,
            "/api/v2/reservations",
            guestId: guestId,
            idempotencyKey: idempotencyKey,
            body: new HoldSeatRequestV2 { SeatIds = seatIds.ToList() },
            ct: ct);

    public static Task<HttpResponseMessage> ConfirmReservationV1Async(
        this HttpClient client,
        string guestId,
        Guid reservationId,
        string? idempotencyKey = null,
        CancellationToken ct = default)
        => client.SendWithHeadersAsync(
            HttpMethod.Post,
            $"/api/v1/reservations/{reservationId}/confirm",
            guestId: guestId,
            idempotencyKey: idempotencyKey,
            ct: ct);

    public static Task<HttpResponseMessage> ConfirmReservationV2Async(
        this HttpClient client,
        string guestId,
        Guid reservationId,
        ConfirmReservationRequest? body = null,
        string? idempotencyKey = null,
        CancellationToken ct = default)
        => client.SendWithHeadersAsync(
            HttpMethod.Post,
            $"/api/v2/reservations/{reservationId}/confirm",
            guestId: guestId,
            idempotencyKey: idempotencyKey,
            body: body,
            ct: ct);

    public static Task<HttpResponseMessage> ReleaseReservationAsync(
        this HttpClient client,
        string guestId,
        Guid reservationId,
        string versionSegment = "v2",
        CancellationToken ct = default)
        => client.SendWithHeadersAsync(
            HttpMethod.Delete,
            $"/api/{versionSegment}/reservations/{reservationId}",
            guestId: guestId,
            ct: ct);

    public static Task<HttpResponseMessage> GetReservationAsync(
        this HttpClient client,
        Guid reservationId,
        string versionSegment = "v2",
        CancellationToken ct = default)
        => client.GetAsync($"/api/{versionSegment}/reservations/{reservationId}", ct);

    public static Task<HttpResponseMessage> GetTicketAsync(
        this HttpClient client,
        Guid reservationId,
        string versionSegment = "v2",
        CancellationToken ct = default)
        => client.GetAsync($"/api/{versionSegment}/reservations/{reservationId}/ticket", ct);

    public static Task<T?> ReadJsonAsync<T>(this HttpResponseMessage response, CancellationToken ct = default)
        => response.Content.ReadFromJsonAsync<T>(ApiJsonOptions, ct);

    public static Task<ProblemDetails?> ReadProblemDetailsAsync(this HttpResponseMessage response, CancellationToken ct = default)
        => response.Content.ReadFromJsonAsync<ProblemDetails>(ApiJsonOptions, ct);
}
