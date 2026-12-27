import type {
  ApiVersion,
  ETicketResponse,
  HateoasLink,
  NormalizedReservation,
  PaymentProvider,
  ReservationV1Response,
  ReservationV2Response,
  Seat,
  SeatMapData,
  SeatResponse,
  SeatType,
  SeatTypeResponse,
} from '../types/cinema';
import {getHateoasLink, normalizeReservationResponse} from '../utils/cinemaRules';
import {type ApiResult, followLink, requestJson} from './httpClient';
import {generateUuid} from './sessionStorage';

/**
 * Loads the seat map from `GET /api/{version}/seats` and follows its
 * HATEOAS `_links["seat-types"]` link to load live seat tier pricing.
 */
export async function fetchSeatMap(
  version: ApiVersion,
  guestId: string,
): Promise<ApiResult<SeatMapData>> {
  const seatsResult = await requestJson<SeatResponse>({
    method: 'GET',
    url: `/api/${version}/seats`,
    guestId,
  });

  const seatTypesLink = getHateoasLink(seatsResult.data._links, 'seat-types') ?? {
    href: `/api/${version}/seats/types`,
    method: 'GET',
  };

  const seatTypesResult = await followLink<SeatTypeResponse>(seatTypesLink, {
    guestId,
    fallbackMethod: 'GET',
  });

  return {
    ...seatsResult,
    data: {
      seats: seatsResult.data.seats ?? [],
      seatTypes: seatTypesResult.data.seatTypes ?? [],
      links: seatsResult.data._links ?? {},
    },
  };
}

/**
 * Calls only `GET /api/{version}/seats` (used for single-endpoint cache latency measurement).
 */
export async function fetchSeatsOnly(
  version: ApiVersion,
  guestId: string,
): Promise<ApiResult<SeatResponse>> {
  return requestJson<SeatResponse>({
    method: 'GET',
    url: `/api/${version}/seats`,
    guestId,
  });
}

export interface HoldSeatsParams {
  version: ApiVersion;
  guestId: string;
  seatIds: string[];
  holdLink?: HateoasLink | null;
  seatLookup?: Map<string, Seat>;
  seatTypes?: SeatType[];
  idempotencyKey?: string;
}

export async function holdSeats(
  params: HoldSeatsParams,
): Promise<ApiResult<NormalizedReservation>> {
  const {version, guestId, seatIds, holdLink, seatLookup, seatTypes, idempotencyKey} = params;
  const body = version === 'v1' ? {seatId: seatIds[0]} : {seatIds};
  const targetLink: HateoasLink = holdLink ?? {
    href: `/api/${version}/reservations`,
    method: 'POST',
  };

  const result = await followLink<ReservationV1Response | ReservationV2Response>(targetLink, {
    guestId,
    body,
    idempotencyKey: idempotencyKey ?? generateUuid(),
    fallbackMethod: 'POST',
  });

  return {
    ...result,
    data: normalizeReservationResponse(result.data, version, seatLookup, seatTypes),
  };
}

export async function fetchReservation(
  version: ApiVersion,
  guestId: string,
  reservationId: string,
  seatLookup?: Map<string, Seat>,
  seatTypes?: SeatType[],
): Promise<ApiResult<NormalizedReservation>> {
  const result = await requestJson<ReservationV1Response | ReservationV2Response>({
    method: 'GET',
    url: `/api/${version}/reservations/${encodeURIComponent(reservationId)}`,
    guestId,
  });

  return {
    ...result,
    data: normalizeReservationResponse(result.data, version, seatLookup, seatTypes),
  };
}

export interface ConfirmPaymentParams {
  link: HateoasLink;
  version: ApiVersion;
  guestId: string;
  payload?: {paymentProvider: PaymentProvider; contactInfo?: string};
  seatLookup?: Map<string, Seat>;
  seatTypes?: SeatType[];
  idempotencyKey?: string;
}

export async function confirmPaymentByLink(
  params: ConfirmPaymentParams,
): Promise<ApiResult<NormalizedReservation>> {
  const {link, version, guestId, payload, seatLookup, seatTypes, idempotencyKey} = params;

  const result = await followLink<ReservationV1Response | ReservationV2Response>(link, {
    guestId,
    body: version === 'v2' ? payload : undefined,
    idempotencyKey: idempotencyKey ?? generateUuid(),
    fallbackMethod: 'POST',
  });

  return {
    ...result,
    data: normalizeReservationResponse(
      result.data,
      version,
      seatLookup,
      seatTypes,
      payload?.contactInfo ?? null,
    ),
  };
}

export async function releaseReservationByLink(
  link: HateoasLink,
  guestId: string,
): Promise<ApiResult<void>> {
  return followLink<void>(link, {
    guestId,
    fallbackMethod: 'DELETE',
  });
}

export async function fetchTicketByLink(
  link: HateoasLink,
  guestId: string,
): Promise<ApiResult<ETicketResponse>> {
  return followLink<ETicketResponse>(link, {
    guestId,
    fallbackMethod: 'GET',
  });
}
