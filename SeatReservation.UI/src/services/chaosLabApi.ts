import type {
  ApiVersion,
  HateoasLink,
  NormalizedReservation,
  PaymentProvider,
} from '../types/cinema';
import {ApiProblemError} from './httpClient';
import {confirmPaymentByLink, fetchSeatsOnly, holdSeats} from './reservationApi';
import {generateUuid} from './sessionStorage';

export interface ConflictTestOutcome {
  targetSeatId: string;
  results: Array<{
    guestLabel: string;
    guestId: string;
    status: number;
    latencyMs: number;
    message: string;
  }>;
}

export async function runConcurrentConflictTest(
  version: ApiVersion,
  availableSeatId: string,
  holdLink?: HateoasLink | null,
): Promise<ConflictTestOutcome> {
  const guestA = `chaos-guest-a-${generateUuid().slice(0, 8)}`;
  const guestB = `chaos-guest-b-${generateUuid().slice(0, 8)}`;

  const fire = async (guestLabel: string, guestId: string) => {
    const start = performance.now();
    try {
      const res = await holdSeats({
        version,
        guestId,
        seatIds: [availableSeatId],
        holdLink,
      });
      return {
        guestLabel,
        guestId,
        status: res.status,
        latencyMs: res.latencyMs,
        message: `Giữ ghế ${availableSeatId} thành công (${res.data.reservationId.slice(0, 8)})`,
      };
    } catch (err) {
      const latencyMs = Math.max(1, Math.round(performance.now() - start));
      if (err instanceof ApiProblemError) {
        return {
          guestLabel,
          guestId,
          status: err.problem.status,
          latencyMs,
          message: err.problem.detail || err.problem.title || 'Conflict',
        };
      }
      return {
        guestLabel,
        guestId,
        status: 500,
        latencyMs,
        message: 'Lỗi không xác định',
      };
    }
  };

  const results = await Promise.all([fire('Khách A', guestA), fire('Khách B', guestB)]);
  return {targetSeatId: availableSeatId, results};
}

export interface IdempotencyTestOutcome {
  idempotencyKey: string;
  attempts: Array<{
    attempt: number;
    status: number;
    invoiceNumber: string;
    replayed: boolean;
    latencyMs: number;
  }>;
  finalReservation: NormalizedReservation | null;
}

export async function runIdempotencyReplayTest(
  confirmLink: HateoasLink,
  version: ApiVersion,
  guestId: string,
  paymentProvider: PaymentProvider,
  contactInfo?: string,
): Promise<IdempotencyTestOutcome> {
  const sharedKey = generateUuid();
  const attempts: IdempotencyTestOutcome['attempts'] = [];
  let finalReservation: NormalizedReservation | null = null;

  for (let i = 1; i <= 3; i++) {
    const res = await confirmPaymentByLink({
      link: confirmLink,
      version,
      guestId,
      payload: {paymentProvider, contactInfo: contactInfo?.trim() || undefined},
      idempotencyKey: sharedKey,
    });
    finalReservation = res.data;
    attempts.push({
      attempt: i,
      status: res.status,
      invoiceNumber: res.data.invoiceNumber,
      replayed: res.headers['x-idempotency-replay'] === 'true',
      latencyMs: res.latencyMs,
    });
  }

  return {idempotencyKey: sharedKey, attempts, finalReservation};
}

export interface RateLimitTestOutcome {
  guestId: string;
  attempts: Array<{
    attempt: number;
    status: number;
    latencyMs: number;
    retryAfter?: string;
  }>;
}

export async function runRateLimitBurstTest(
  version: ApiVersion,
  seatId: string,
  holdLink?: HateoasLink | null,
): Promise<RateLimitTestOutcome> {
  const burstGuestId = `ratelimit-test-${generateUuid().slice(0, 8)}`;
  const attempts: RateLimitTestOutcome['attempts'] = [];

  for (let i = 1; i <= 8; i++) {
    const start = performance.now();
    try {
      const res = await holdSeats({
        version,
        guestId: burstGuestId,
        seatIds: [seatId],
        holdLink,
      });
      attempts.push({
        attempt: i,
        status: res.status,
        latencyMs: res.latencyMs,
      });
    } catch (err) {
      const latencyMs = Math.max(1, Math.round(performance.now() - start));
      if (err instanceof ApiProblemError) {
        attempts.push({
          attempt: i,
          status: err.problem.status,
          latencyMs,
          retryAfter: err.headers['retry-after'],
        });
      } else {
        attempts.push({attempt: i, status: 500, latencyMs});
      }
    }
  }

  return {guestId: burstGuestId, attempts};
}

export interface CacheTestOutcome {
  firstCall: {latencyMs: number; cacheHeader: string};
  secondCall: {latencyMs: number; cacheHeader: string};
}

export async function runRedisCacheTest(
  version: ApiVersion,
  guestId: string,
): Promise<CacheTestOutcome> {
  const first = await fetchSeatsOnly(version, guestId);
  const second = await fetchSeatsOnly(version, guestId);
  return {
    firstCall: {
      latencyMs: first.latencyMs,
      cacheHeader: first.headers['x-cache'] || 'Response #1',
    },
    secondCall: {
      latencyMs: second.latencyMs,
      cacheHeader: second.headers['x-cache'] || 'Response #2',
    },
  };
}
