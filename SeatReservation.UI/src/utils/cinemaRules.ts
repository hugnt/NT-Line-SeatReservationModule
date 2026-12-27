import type {
  ApiVersion,
  ApiVersionInfo,
  HateoasLink,
  HateoasLinks,
  NormalizedReservation,
  ReservationSeatItem,
  ReservationV1Response,
  ReservationV2Response,
  Seat,
  SeatTier,
  SeatType,
} from '../types/cinema';

export const MAX_SEATS_V2 = 8;

export const ROWS = ['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I'] as const;
export const COLS = [1, 2, 3, 4, 5, 6, 7, 8] as const;

export const SWEETBOX_PAIR_MAP: Record<string, [string, string]> = {
  I1: ['I1', 'I2'],
  I2: ['I1', 'I2'],
  I3: ['I3', 'I4'],
  I4: ['I3', 'I4'],
  I5: ['I5', 'I6'],
  I6: ['I5', 'I6'],
  I7: ['I7', 'I8'],
  I8: ['I7', 'I8'],
};

export function getSweetboxPair(seatId: string): [string, string] | null {
  return SWEETBOX_PAIR_MAP[seatId.toUpperCase()] ?? null;
}

export function buildPriceMap(seatTypes: SeatType[]): Record<SeatTier, number> {
  const map: Record<SeatTier, number> = {
    Standard: 65000,
    Vip: 85000,
    Sweetbox: 90000,
  };
  for (const item of seatTypes) {
    map[item.tier] = item.unitPrice;
  }
  return map;
}

export function buildSeatTypeLabelMap(seatTypes: SeatType[]): Record<SeatTier, string> {
  const map: Record<SeatTier, string> = {
    Standard: 'Ghế Thường',
    Vip: 'Ghế VIP',
    Sweetbox: 'Ghế Đôi Sweetbox',
  };
  for (const item of seatTypes) {
    if (item.displayName?.trim()) {
      map[item.tier] = item.displayName.trim();
    }
  }
  return map;
}

export function formatVnd(amount: number): string {
  const safe = Number.isFinite(amount) ? Math.round(amount) : 0;
  return `${safe.toLocaleString('vi-VN')}đ`;
}

export function formatCountdown(remainingSeconds: number): string {
  const clamped = Math.max(0, Math.floor(remainingSeconds));
  const mins = Math.floor(clamped / 60);
  const secs = clamped % 60;
  return `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
}

export function computeRemainingSeconds(expiresAtIso: string | null | undefined, nowMs = Date.now()): number {
  if (!expiresAtIso) return 0;
  const expMs = Date.parse(expiresAtIso);
  if (Number.isNaN(expMs)) return 0;
  return Math.max(0, Math.ceil((expMs - nowMs) / 1000));
}

export interface SeatToggleResult {
  nextSelected: string[];
  warning?: {title: string; detail: string};
}

export function toggleSeatSelection(
  currentSelected: string[],
  clickedSeat: Seat,
  allSeats: Seat[],
  version: ApiVersion,
): SeatToggleResult {
  if (clickedSeat.status !== 'Available') {
    return {nextSelected: currentSelected};
  }

  // v1: single seat A-H only; Sweetbox unsupported
  if (version === 'v1') {
    if (clickedSeat.tier === 'Sweetbox') {
      return {
        nextSelected: currentSelected,
        warning: {
          title: 'API v1 không hỗ trợ ghế đôi Sweetbox',
          detail: 'Chế độ v1 chỉ cho chọn 1 ghế đơn thuộc hàng A–H. Chuyển sang v2 trong Dev Lab để đặt hàng I.',
        },
      };
    }
    if (currentSelected.includes(clickedSeat.id)) {
      return {nextSelected: []};
    }
    return {nextSelected: [clickedSeat.id]};
  }

  // v2: Sweetbox coupled pair toggle
  if (clickedSeat.tier === 'Sweetbox') {
    const pair = getSweetboxPair(clickedSeat.id);
    if (!pair) return {nextSelected: currentSelected};
    const [leftId, rightId] = pair;
    const isPairSelected = currentSelected.includes(leftId) && currentSelected.includes(rightId);
    if (isPairSelected) {
      return {
        nextSelected: currentSelected.filter((id) => id !== leftId && id !== rightId),
      };
    }
    const leftSeat = allSeats.find((s) => s.id === leftId);
    const rightSeat = allSeats.find((s) => s.id === rightId);
    if (leftSeat?.status !== 'Available' || rightSeat?.status !== 'Available') {
      return {
        nextSelected: currentSelected,
        warning: {
          title: 'Cặp ghế đôi không còn trống',
          detail: `Cặp ghế ${leftId}-${rightId} cần cả hai ghế trống để đặt.`,
        },
      };
    }
    const additions = [leftId, rightId].filter((id) => !currentSelected.includes(id));
    if (currentSelected.length + additions.length > MAX_SEATS_V2) {
      return {
        nextSelected: currentSelected,
        warning: {
          title: `Tối đa ${MAX_SEATS_V2} ghế mỗi đơn`,
          detail: 'Bạn đã chọn đủ số ghế tối đa cho một lần thanh toán.',
        },
      };
    }
    return {nextSelected: sortSeatIds([...currentSelected, ...additions])};
  }

  // v2: Standard / VIP single toggle
  if (currentSelected.includes(clickedSeat.id)) {
    return {
      nextSelected: currentSelected.filter((id) => id !== clickedSeat.id),
    };
  }

  if (currentSelected.length >= MAX_SEATS_V2) {
    return {
      nextSelected: currentSelected,
      warning: {
        title: `Tối đa ${MAX_SEATS_V2} ghế mỗi đơn`,
        detail: 'Bạn chỉ có thể giữ tối đa 8 ghế trong một đơn đặt vé.',
      },
    };
  }

  return {nextSelected: sortSeatIds([...currentSelected, clickedSeat.id])};
}

export function removeSeatFromSelection(currentSelected: string[], seatId: string): string[] {
  const pair = getSweetboxPair(seatId);
  if (pair) {
    return currentSelected.filter((id) => id !== pair[0] && id !== pair[1]);
  }
  return currentSelected.filter((id) => id !== seatId);
}

export function sortSeatIds(ids: string[]): string[] {
  return [...ids].sort((a, b) => {
    const rowDiff = a.charCodeAt(0) - b.charCodeAt(0);
    if (rowDiff !== 0) return rowDiff;
    return Number(a.slice(1)) - Number(b.slice(1));
  });
}

export function calculateSelectionTotal(
  selectedIds: string[],
  seats: Seat[],
  seatTypes: SeatType[],
): number {
  const priceMap = buildPriceMap(seatTypes);
  const seatById = new Map(seats.map((s) => [s.id, s]));
  return selectedIds.reduce((sum, id) => {
    const seat = seatById.get(id);
    if (!seat) return sum;
    return sum + (priceMap[seat.tier] ?? 0);
  }, 0);
}

/**
 * Normalizes both v1 (`seatId`, `totalPrice`) and v2 (`seats[]`, `totalAmount`)
 * reservation responses from SeatReservation.API into a unified UI model.
 */
export function normalizeReservationResponse(
  raw: ReservationV1Response | ReservationV2Response,
  version: ApiVersion,
  seatLookup?: Map<string, Seat>,
  seatTypes?: SeatType[],
  contactInfoFallback?: string | null,
): NormalizedReservation {
  if ('seats' in raw && Array.isArray(raw.seats)) {
    return {
      reservationId: raw.reservationId,
      version,
      seats: raw.seats,
      totalAmount: raw.totalAmount,
      status: raw.status,
      expiresAt: raw.expiresAt ?? null,
      invoiceId: raw.invoiceId ?? null,
      invoiceNumber: raw.invoiceNumber ?? '',
      paymentProvider: raw.paymentProvider ?? null,
      contactInfo: contactInfoFallback ?? null,
      _links: raw._links ?? {},
    };
  }

  const v1 = raw as ReservationV1Response;
  const seat = seatLookup?.get(v1.seatId);
  const tier: SeatTier =
    seat?.tier ??
    (v1.seatId.startsWith('I')
      ? 'Sweetbox'
      : ['A', 'B', 'C'].includes(v1.seatId[0])
        ? 'Standard'
        : 'Vip');
  const priceMap = seatTypes ? buildPriceMap(seatTypes) : undefined;
  const seatItem: ReservationSeatItem = {
    id: v1.seatId,
    tier,
    unitPrice: v1.totalPrice ?? priceMap?.[tier] ?? 0,
  };

  return {
    reservationId: v1.reservationId,
    version: 'v1',
    seats: v1.seatId ? [seatItem] : [],
    totalAmount: v1.totalPrice ?? 0,
    status: v1.status,
    expiresAt: v1.expiresAt ?? null,
    invoiceNumber: v1.invoiceNumber ?? '',
    paymentProvider: v1.status === 'Confirmed' ? 'Cash' : null,
    contactInfo: null,
    _links: v1._links ?? {},
  };
}

/**
 * Safely retrieves a HATEOAS link by relation key if it exists and points to an allowed `/api/` path.
 */
export function getHateoasLink(
  links: HateoasLinks | null | undefined,
  rel: string,
): HateoasLink | null {
  const link = links?.[rel];
  if (!link || !isSafeApiHref(link.href)) {
    return null;
  }
  return link;
}

export function isSafeApiHref(href: string): boolean {
  if (typeof href !== 'string') return false;
  const trimmed = href.trim();
  // Only allow relative /api/... paths to prevent unsafe schemes or open redirects
  return trimmed.startsWith('/api/') && !trimmed.includes('..') && !trimmed.includes('://');
}

/**
 * Parses `api-supported-versions`, `api-deprecated-versions`, and `sunset` headers
 * emitted by ASP.NET API Versioning (`ReportApiVersions = true`).
 */
export function parseApiVersionInfo(headers: Record<string, string>): ApiVersionInfo {
  const parseList = (raw?: string): ApiVersion[] => {
    if (!raw) return [];
    const parsed: ApiVersion[] = [];
    for (const token of raw.split(',')) {
      const major = token.trim().replace(/^v/i, '').split('.')[0];
      if (major === '1' && !parsed.includes('v1')) parsed.push('v1');
      if (major === '2' && !parsed.includes('v2')) parsed.push('v2');
    }
    return parsed;
  };

  const supported = parseList(headers['api-supported-versions']);
  const deprecated = parseList(headers['api-deprecated-versions']);
  const combined: ApiVersion[] = Array.from(new Set([...deprecated, ...supported])).sort();

  return {
    supportedVersions: combined.length > 0 ? combined : ['v1', 'v2'],
    deprecatedVersions: deprecated,
    sunset: headers['sunset'] ?? null,
  };
}

export function isVersionDeprecated(
  version: ApiVersion,
  versionInfo: ApiVersionInfo | null,
): boolean {
  if (versionInfo && versionInfo.deprecatedVersions.length > 0) {
    return versionInfo.deprecatedVersions.includes(version);
  }
  return version === 'v1';
}

export function formatPaymentProviderLabel(provider: string | null | undefined): string {
  switch (provider) {
    case 'Momo':
      return 'Ví MoMo';
    case 'Vnpay':
      return 'VNPay';
    case 'Cash':
      return 'Tiền mặt tại quầy';
    default:
      return provider || 'Tiền mặt tại quầy';
  }
}

/**
 * Generates a deterministic 21x21 QR-like visual matrix (with valid 7x7 finder patterns)
 * derived purely from the ticketCode string.
 */
export function generateQrMatrix(code: string): boolean[][] {
  const size = 21;
  const grid: boolean[][] = Array.from({length: size}, () => Array(size).fill(false));
  const reserved: boolean[][] = Array.from({length: size}, () => Array(size).fill(false));

  const placeFinder = (rowOffset: number, colOffset: number) => {
    for (let r = -1; r <= 7; r++) {
      for (let c = -1; c <= 7; c++) {
        const rr = rowOffset + r;
        const cc = colOffset + c;
        if (rr < 0 || rr >= size || cc < 0 || cc >= size) continue;
        reserved[rr][cc] = true;
        if (r === -1 || r === 7 || c === -1 || c === 7) {
          grid[rr][cc] = false;
        } else if (
          r === 0 ||
          r === 6 ||
          c === 0 ||
          c === 6 ||
          (r >= 2 && r <= 4 && c >= 2 && c <= 4)
        ) {
          grid[rr][cc] = true;
        }
      }
    }
  };

  placeFinder(0, 0);
  placeFinder(0, size - 7);
  placeFinder(size - 7, 0);

  for (let i = 8; i < size - 8; i++) {
    reserved[6][i] = true;
    reserved[i][6] = true;
    grid[6][i] = i % 2 === 0;
    grid[i][6] = i % 2 === 0;
  }

  let hash = 2166136261;
  for (let i = 0; i < code.length; i++) {
    hash ^= code.charCodeAt(i);
    hash = Math.imul(hash, 16777619);
  }
  if (hash === 0) hash = 0x9e3779b9;

  for (let r = 0; r < size; r++) {
    for (let c = 0; c < size; c++) {
      if (reserved[r][c]) continue;
      hash ^= hash << 13;
      hash ^= hash >>> 17;
      hash ^= hash << 5;
      grid[r][c] = (hash & 1) === 1;
    }
  }

  return grid;
}
