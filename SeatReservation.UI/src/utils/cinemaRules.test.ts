import assert from 'node:assert/strict';
import test from 'node:test';
import type {ReservationV1Response, ReservationV2Response, Seat, SeatType} from '../types/cinema';
import {
  calculateSelectionTotal,
  formatCountdown,
  formatVnd,
  generateQrMatrix,
  getHateoasLink,
  getSweetboxPair,
  isSafeApiHref,
  normalizeReservationResponse,
  parseApiVersionInfo,
  removeSeatFromSelection,
  toggleSeatSelection,
} from './cinemaRules';

const seatTypes: SeatType[] = [
  {tier: 'Standard', displayName: 'Ghế Thường', unitPrice: 65000},
  {tier: 'Vip', displayName: 'Ghế VIP', unitPrice: 85000},
  {tier: 'Sweetbox', displayName: 'Ghế Đôi Sweetbox', unitPrice: 90000},
];

const sampleSeats: Seat[] = [
  {id: 'A1', tier: 'Standard', status: 'Available'},
  {id: 'E5', tier: 'Vip', status: 'Available'},
  {id: 'E6', tier: 'Vip', status: 'Available'},
  {id: 'I1', tier: 'Sweetbox', status: 'Available'},
  {id: 'I2', tier: 'Sweetbox', status: 'Available'},
  {id: 'I3', tier: 'Sweetbox', status: 'Confirmed'},
  {id: 'I4', tier: 'Sweetbox', status: 'Available'},
];

test('Sweetbox pair toggling selects and deselects both coupled seats in v2', () => {
  const first = toggleSeatSelection([], sampleSeats[3], sampleSeats, 'v2');
  assert.deepEqual(first.nextSelected, ['I1', 'I2']);

  const second = toggleSeatSelection(first.nextSelected, sampleSeats[4], sampleSeats, 'v2');
  assert.deepEqual(second.nextSelected, []);
});

test('v1 replaces existing single seat and blocks Sweetbox row I', () => {
  const s1 = toggleSeatSelection([], sampleSeats[0], sampleSeats, 'v1');
  assert.deepEqual(s1.nextSelected, ['A1']);

  const s2 = toggleSeatSelection(s1.nextSelected, sampleSeats[1], sampleSeats, 'v1');
  assert.deepEqual(s2.nextSelected, ['E5']);

  const s3 = toggleSeatSelection(s2.nextSelected, sampleSeats[3], sampleSeats, 'v1');
  assert.deepEqual(s3.nextSelected, ['E5']);
  assert.ok(s3.warning);
});

test('price lookup sums seats accurately from seatTypes', () => {
  const total = calculateSelectionTotal(['A1', 'E5', 'I1', 'I2'], sampleSeats, seatTypes);
  assert.equal(total, 65000 + 85000 + 90000 + 90000);
  assert.equal(formatVnd(total), '330.000đ');
});

test('removeSeatFromSelection removes full Sweetbox pair when removing one side', () => {
  assert.deepEqual(removeSeatFromSelection(['E5', 'I1', 'I2'], 'I1'), ['E5']);
  assert.deepEqual(getSweetboxPair('I7'), ['I7', 'I8']);
});

test('countdown formatting and safe HATEOAS href validation', () => {
  assert.equal(formatCountdown(298), '04:58');
  assert.equal(formatCountdown(0), '00:00');
  assert.equal(isSafeApiHref('/api/v2/reservations/123/confirm'), true);
  assert.equal(isSafeApiHref('https://evil.example/api/v2/confirm'), false);
  assert.equal(isSafeApiHref('javascript:alert(1)'), false);

  const valid = getHateoasLink(
    {'hold-seats': {href: '/api/v2/reservations', method: 'POST', title: 'Giữ ghế'}},
    'hold-seats',
  );
  assert.equal(valid?.href, '/api/v2/reservations');
  assert.equal(
    getHateoasLink({'hold-seats': {href: 'https://evil.test/x', method: 'POST'}}, 'hold-seats'),
    null,
  );
});

test('normalizeReservationResponse handles real backend v1 and v2 contracts', () => {
  const v1Raw: ReservationV1Response = {
    reservationId: 'res-1',
    seatId: 'A1',
    totalPrice: 65000,
    status: 'Locked',
    expiresAt: '2026-12-28T00:00:00Z',
    _links: {
      self: {href: '/api/v1/reservations/res-1', method: 'GET'},
      'confirm-payment': {href: '/api/v1/reservations/res-1/confirm', method: 'POST'},
    },
  };
  const v1Norm = normalizeReservationResponse(
    v1Raw,
    'v1',
    new Map(sampleSeats.map((s) => [s.id, s])),
    seatTypes,
  );
  assert.equal(v1Norm.seats[0].id, 'A1');
  assert.equal(v1Norm.totalAmount, 65000);
  assert.equal(v1Norm.version, 'v1');

  const v2Raw: ReservationV2Response = {
    reservationId: 'res-2',
    seats: [{id: 'E5', tier: 'Vip', unitPrice: 85000}],
    totalAmount: 85000,
    status: 'Confirmed',
    invoiceNumber: 'INV-001',
    paymentProvider: 'Momo',
    _links: {
      self: {href: '/api/v2/reservations/res-2', method: 'GET'},
      'download-eticket': {href: '/api/v2/reservations/res-2/ticket', method: 'GET'},
    },
  };
  const v2Norm = normalizeReservationResponse(v2Raw, 'v2');
  assert.equal(v2Norm.seats[0].id, 'E5');
  assert.equal(v2Norm.invoiceNumber, 'INV-001');
  assert.equal(v2Norm.paymentProvider, 'Momo');
});

test('parseApiVersionInfo reads ASP.NET API Versioning headers', () => {
  const info = parseApiVersionInfo({
    'api-supported-versions': '2.0',
    'api-deprecated-versions': '1.0',
    sunset: 'Tue, 01 Jun 2027 00:00:00 GMT',
  });
  assert.deepEqual(info.supportedVersions, ['v1', 'v2']);
  assert.deepEqual(info.deprecatedVersions, ['v1']);
  assert.equal(info.sunset, 'Tue, 01 Jun 2027 00:00:00 GMT');
});

test('deterministic QR matrix generator produces 21x21 grid with finder corners', () => {
  const m1 = generateQrMatrix('BETA-1041-ABC123');
  const m2 = generateQrMatrix('BETA-1041-ABC123');
  assert.equal(m1.length, 21);
  assert.equal(m1[0].length, 21);
  assert.deepEqual(m1, m2);
  assert.equal(m1[0][0], true);
  assert.equal(m1[3][3], true);
});
