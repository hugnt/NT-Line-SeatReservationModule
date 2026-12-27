export type ApiVersion = 'v1' | 'v2';

export type SeatTier = 'Standard' | 'Vip' | 'Sweetbox';

export type SeatStatus = 'Available' | 'Locked' | 'Confirmed';

export type PaymentProvider = 'Momo' | 'Vnpay' | 'Cash';

export type ReservationStatus = 'Locked' | 'Confirmed' | 'Released' | 'Expired';

export interface HateoasLink {
  href: string;
  method: string;
  title?: string;
}

export type HateoasLinks = Record<string, HateoasLink | undefined>;

export interface SeatLinks extends HateoasLinks {
  self?: HateoasLink;
  'seat-types'?: HateoasLink;
  seats?: HateoasLink;
  'hold-seats'?: HateoasLink;
}

export interface ReservationLinks extends HateoasLinks {
  self?: HateoasLink;
  'confirm-payment'?: HateoasLink;
  'release-seat'?: HateoasLink;
  'download-eticket'?: HateoasLink;
}

export interface SeatType {
  tier: SeatTier;
  displayName?: string | null;
  unitPrice: number;
}

export interface Seat {
  id: string;
  tier: SeatTier;
  status: SeatStatus;
}

export interface SeatResponse {
  seats: Seat[];
  _links: SeatLinks;
}

export interface SeatTypeResponse {
  seatTypes: SeatType[];
  _links: SeatLinks;
}

export interface SeatMapData {
  seats: Seat[];
  seatTypes: SeatType[];
  links: SeatLinks;
}

export interface ReservationSeatItem {
  id: string;
  tier: SeatTier;
  unitPrice: number;
}

export interface ReservationV2Response {
  reservationId: string;
  seats: ReservationSeatItem[];
  totalAmount: number;
  status: ReservationStatus;
  expiresAt?: string | null;
  invoiceId?: string | null;
  invoiceNumber?: string | null;
  paymentProvider?: PaymentProvider | null;
  _links: ReservationLinks;
}

export interface ReservationV1Response {
  reservationId: string;
  seatId: string;
  totalPrice: number;
  status: ReservationStatus;
  expiresAt?: string | null;
  invoiceNumber?: string | null;
  _links: ReservationLinks;
}

export interface NormalizedReservation {
  reservationId: string;
  version: ApiVersion;
  seats: ReservationSeatItem[];
  totalAmount: number;
  status: ReservationStatus;
  expiresAt: string | null;
  invoiceId?: string | null;
  invoiceNumber: string;
  paymentProvider: PaymentProvider | null;
  contactInfo: string | null;
  _links: ReservationLinks;
}

export interface ETicketResponse {
  ticketCode: string;
  invoiceNumber: string;
  reservationId: string;
  seats: ReservationSeatItem[];
  totalAmount: number;
  paymentProvider: PaymentProvider | string;
  contactInfo?: string | null;
  paidAt: string;
}

export interface ApiVersionInfo {
  supportedVersions: ApiVersion[];
  deprecatedVersions: ApiVersion[];
  sunset: string | null;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

export interface ApiRequestLog {
  id: string;
  timestamp: string;
  method: string;
  url: string;
  status: number;
  latencyMs: number;
  headers: Record<string, string>;
}

export interface ToastItem {
  id: string;
  variant: 'error' | 'warning' | 'success' | 'info';
  title: string;
  detail?: string;
  status?: number;
}
