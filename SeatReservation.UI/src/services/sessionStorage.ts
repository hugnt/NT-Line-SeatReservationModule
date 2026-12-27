import type {ApiVersion} from '../types/cinema';

const GUEST_ID_STORAGE_KEY = 'seatreservation_guest_id';
const RESERVATION_STORAGE_KEY = 'seatreservation_active_reservation';
const API_VERSION_STORAGE_KEY = 'seatreservation_api_version';

export interface PersistedReservationRef {
  reservationId: string;
  version: ApiVersion;
}

export function generateUuid(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0;
    const v = c === 'x' ? r : (r & 0x3) | 0x8;
    return v.toString(16);
  });
}

export function getOrCreateGuestId(): string {
  try {
    const existing = localStorage.getItem(GUEST_ID_STORAGE_KEY);
    if (existing && existing.trim().length >= 4) {
      return existing;
    }
    const created = generateUuid();
    localStorage.setItem(GUEST_ID_STORAGE_KEY, created);
    return created;
  } catch {
    return generateUuid();
  }
}

export function rotateGuestId(): string {
  const nextId = generateUuid();
  try {
    localStorage.setItem(GUEST_ID_STORAGE_KEY, nextId);
  } catch {
    // Ignore storage quota errors
  }
  return nextId;
}

export function getSavedApiVersion(): ApiVersion {
  try {
    const val = localStorage.getItem(API_VERSION_STORAGE_KEY);
    return val === 'v1' ? 'v1' : 'v2';
  } catch {
    return 'v2';
  }
}

export function saveApiVersion(version: ApiVersion): void {
  try {
    localStorage.setItem(API_VERSION_STORAGE_KEY, version);
  } catch {
    // Ignore storage quota errors
  }
}

export function loadPersistedReservation(): PersistedReservationRef | null {
  try {
    const raw = localStorage.getItem(RESERVATION_STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as Partial<PersistedReservationRef>;
    if (
      typeof parsed.reservationId === 'string' &&
      parsed.reservationId.length > 0 &&
      (parsed.version === 'v1' || parsed.version === 'v2')
    ) {
      return {reservationId: parsed.reservationId, version: parsed.version};
    }
    return null;
  } catch {
    return null;
  }
}

export function savePersistedReservation(ref: PersistedReservationRef | null): void {
  try {
    if (!ref) {
      localStorage.removeItem(RESERVATION_STORAGE_KEY);
    } else {
      localStorage.setItem(RESERVATION_STORAGE_KEY, JSON.stringify(ref));
    }
  } catch {
    // Ignore storage quota errors
  }
}
