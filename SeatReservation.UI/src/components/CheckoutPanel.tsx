import {
  Banknote,
  CheckCircle2,
  ChevronUp,
  Clock,
  CreditCard,
  Info,
  Loader2,
  Ticket,
  Wallet,
  X,
} from 'lucide-react';
import type {
  ApiVersion,
  NormalizedReservation,
  PaymentProvider,
  Seat,
  SeatLinks,
  SeatType,
} from '../types/cinema';
import {
  buildPriceMap,
  buildSeatTypeLabelMap,
  calculateSelectionTotal,
  formatCountdown,
  formatPaymentProviderLabel,
  formatVnd,
  getHateoasLink,
  MAX_SEATS_V2,
} from '../utils/cinemaRules';

interface CheckoutPanelProps {
  apiVersion: ApiVersion;
  seats: Seat[];
  seatTypes: SeatType[];
  seatLinks: SeatLinks;
  selectedSeatIds: string[];
  reservation: NormalizedReservation | null;
  remainingSeconds: number;
  paymentProvider: PaymentProvider;
  contactInfo: string;
  isHolding: boolean;
  isConfirming: boolean;
  isReleasing: boolean;
  isLoadingTicket: boolean;
  mobileSheetOpen: boolean;
  onSetMobileSheetOpen: (open: boolean) => void;
  onRemoveSeat: (seatId: string) => void;
  onPaymentProviderChange: (provider: PaymentProvider) => void;
  onContactInfoChange: (val: string) => void;
  onHoldSeats: () => void;
  onConfirmPayment: () => void;
  onReleaseReservation: () => void;
  onDownloadTicket: () => void;
  onStartNewBooking: () => void;
}

const PAYMENT_OPTIONS: Array<{
  id: PaymentProvider;
  label: string;
  sublabel: string;
  icon: typeof Wallet;
}> = [
  {id: 'Momo', label: 'Ví MoMo', sublabel: 'Quét mã nhanh, xác nhận tức thì', icon: Wallet},
  {id: 'Vnpay', label: 'VNPay', sublabel: 'QR ngân hàng & thẻ nội địa', icon: CreditCard},
  {id: 'Cash', label: 'Tiền mặt tại quầy', sublabel: 'Thanh toán trực tiếp tại rạp', icon: Banknote},
];

export function CheckoutPanel({
  apiVersion,
  seats,
  seatTypes,
  seatLinks,
  selectedSeatIds,
  reservation,
  remainingSeconds,
  paymentProvider,
  contactInfo,
  isHolding,
  isConfirming,
  isReleasing,
  isLoadingTicket,
  mobileSheetOpen,
  onSetMobileSheetOpen,
  onRemoveSeat,
  onPaymentProviderChange,
  onContactInfoChange,
  onHoldSeats,
  onConfirmPayment,
  onReleaseReservation,
  onDownloadTicket,
  onStartNewBooking,
}: CheckoutPanelProps) {
  const seatById = new Map(seats.map((s) => [s.id, s]));
  const priceMap = buildPriceMap(seatTypes);
  const seatTypeLabels = buildSeatTypeLabelMap(seatTypes);
  const selectedTotal = calculateSelectionTotal(selectedSeatIds, seats, seatTypes);

  const isLocked = reservation?.status === 'Locked';
  const isConfirmed = reservation?.status === 'Confirmed';
  const isUrgentCountdown = isLocked && remainingSeconds > 0 && remainingSeconds < 60;

  // Dynamic HATEOAS links strictly driven by backend `_links`
  const holdLink = getHateoasLink(seatLinks, 'hold-seats');
  const confirmLink = getHateoasLink(reservation?._links, 'confirm-payment');
  const releaseLink = getHateoasLink(reservation?._links, 'release-seat');
  const downloadTicketLink = getHateoasLink(reservation?._links, 'download-eticket');

  const canHold = Boolean(holdLink) || seats.length > 0;
  const canConfirm = Boolean(confirmLink);
  const canRelease = Boolean(releaseLink);
  const canDownloadTicket = Boolean(downloadTicketLink);

  const maxSeats = apiVersion === 'v1' ? 1 : MAX_SEATS_V2;

  const panelBody = (
    <div className="flex flex-col gap-4">
      {/* Showtime Summary Header */}
      <div className="pb-3.5 border-b border-slate-400/15">
        <div className="flex items-center justify-between gap-2">
          <h2 className="text-base font-bold text-[#F8FAFC] leading-snug tracking-[-0.01em] truncate">
            Lật Mặt 8: Vòng Tay Nắng
          </h2>
          <span className="shrink-0 font-mono text-[10px] font-semibold text-[#7DD3FC]">
            2D Phụ Đề
          </span>
        </div>
        <p className="text-xs text-[#94A3B8] mt-1">
          Beta Thanh Xuân · Phòng 04 · 20:00 Hôm nay
        </p>
      </div>

      {/* STATE 1: UNHELD (Selecting seats) */}
      {!reservation && (
        <>
          <div>
            <div className="flex items-center justify-between text-xs mb-2.5">
              <span className="font-medium text-[#CBD5E1]">Ghế đã chọn</span>
              <span className="font-mono tabular-nums text-[#94A3B8]">
                {selectedSeatIds.length}/{maxSeats} ghế
              </span>
            </div>

            {selectedSeatIds.length === 0 ? (
              <div className="rounded-xl bg-[#070E1F] border border-dashed border-slate-500/25 px-4 py-6 text-center">
                <p className="text-xs font-medium text-[#CBD5E1]">Chưa có ghế nào được chọn</p>
                <p className="text-[11px] text-[#64748B] mt-1">
                  Nhấn vào các ghế còn trống trên sơ đồ để bắt đầu đặt vé.
                </p>
              </div>
            ) : (
              <div className="flex flex-wrap gap-2" data-testid="selected-seat-chips">
                {selectedSeatIds.map((id) => {
                  const seat = seatById.get(id);
                  const tier = seat?.tier ?? 'Standard';
                  const chipTone =
                    tier === 'Sweetbox'
                      ? 'bg-[#231640]/90 border-[#A855F7]/50 text-[#E9D5FF]'
                      : tier === 'Vip'
                        ? 'bg-[#1E1B16]/95 border-[#D4A24C]/55 text-[#F3D08B]'
                        : 'bg-[#111E38] border-[#38BDF8]/40 text-[#E0F2FE]';

                  return (
                    <span
                      key={id}
                      className={`animate-chip-in inline-flex items-center gap-1.5 pl-2.5 pr-1.5 py-1 rounded-lg border text-xs ${chipTone}`}
                    >
                      <span className="font-mono tabular-nums font-semibold">{id}</span>
                      <span className="font-mono tabular-nums text-[11px] opacity-80">
                        {formatVnd(priceMap[tier])}
                      </span>
                      <button
                        type="button"
                        onClick={() => onRemoveSeat(id)}
                        aria-label={`Bỏ ghế ${id}`}
                        className="w-4 h-4 rounded-full inline-flex items-center justify-center hover:bg-white/15 transition-colors"
                      >
                        <X className="w-3 h-3" />
                      </button>
                    </span>
                  );
                })}
              </div>
            )}
          </div>

          <div className="pt-3.5 border-t border-slate-400/15 space-y-3">
            <div className="flex items-baseline justify-between">
              <span className="text-sm font-medium text-[#94A3B8]">Tổng cộng</span>
              <span
                className="text-xl font-bold font-mono tabular-nums text-[#F8FAFC]"
                data-testid="selection-total"
              >
                {formatVnd(selectedTotal)}
              </span>
            </div>

            <button
              type="button"
              onClick={onHoldSeats}
              disabled={selectedSeatIds.length === 0 || isHolding || !canHold}
              className="w-full h-11 px-4 rounded-xl bg-gradient-to-b from-[#2563EB] to-[#1D4ED8] hover:from-[#3B82F6] hover:to-[#1E40AF] text-white text-sm font-semibold shadow-[0_8px_22px_-6px_rgba(37,99,235,0.60)] ring-1 ring-inset ring-white/20 transition-all inline-flex items-center justify-center gap-2 disabled:opacity-40 disabled:shadow-none disabled:cursor-not-allowed focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#60A5FA] focus-visible:ring-offset-2 focus-visible:ring-offset-[#0B1324]"
            >
              {isHolding && <Loader2 className="w-4 h-4 animate-spin" />}
              <span>{holdLink?.title ? `${holdLink.title} & Thanh toán` : 'Giữ ghế & Thanh toán'}</span>
            </button>
          </div>
        </>
      )}

      {/* STATE 2: LOCKED (Holding seats, awaiting payment) */}
      {isLocked && reservation && (
        <>
          {/* Live Countdown Timer */}
          <div
            role="timer"
            aria-live="polite"
            className={`rounded-xl border px-3.5 py-3 flex items-center justify-between transition-colors ${
              isUrgentCountdown
                ? 'bg-rose-950/55 border-rose-500/45 text-rose-200'
                : 'bg-[#1D150B] border-amber-500/40 text-amber-200'
            }`}
          >
            <div className="flex items-center gap-2 text-xs font-medium">
              <Clock className="w-4 h-4 shrink-0" />
              <span>Thời gian giữ ghế</span>
            </div>
            <span
              className="font-mono tabular-nums text-lg font-bold tracking-tight"
              data-testid="hold-countdown"
            >
              {formatCountdown(remainingSeconds)}
            </span>
          </div>

          {/* Held Seat Breakdown */}
          <div className="space-y-2 text-xs">
            <div className="flex items-center justify-between text-[#94A3B8]">
              <span>Ghế đang giữ ({reservation.seats.length})</span>
              {reservation.invoiceNumber && (
                <span className="font-mono tabular-nums text-[#CBD5E1]">
                  {reservation.invoiceNumber}
                </span>
              )}
            </div>
            <div className="rounded-xl bg-[#070E1F] border border-slate-400/15 divide-y divide-slate-400/10">
              {reservation.seats.map((item) => (
                <div
                  key={item.id}
                  className="px-3 py-2 flex items-center justify-between gap-2"
                >
                  <div className="flex items-center gap-2">
                    <span className="font-mono tabular-nums font-bold text-[#7DD3FC]">
                      {item.id}
                    </span>
                    <span className="text-[#94A3B8]">
                      {seatTypeLabels[item.tier]}
                    </span>
                  </div>
                  <span className="font-mono tabular-nums font-medium text-[#E2E8F0]">
                    {formatVnd(item.unitPrice)}
                  </span>
                </div>
              ))}
            </div>
          </div>

          {/* Payment Method Selection (v2) OR Cash notice (v1) */}
          {reservation.version === 'v2' ? (
            <div className="space-y-3">
              <fieldset>
                <legend className="text-xs font-semibold text-[#CBD5E1] mb-2">
                  Phương thức thanh toán
                </legend>
                <div className="space-y-2">
                  {PAYMENT_OPTIONS.map((option) => {
                    const Icon = option.icon;
                    const active = paymentProvider === option.id;
                    return (
                      <label
                        key={option.id}
                        className={`flex items-center gap-3 p-2.5 rounded-xl border transition-all cursor-pointer ${
                          active
                            ? 'bg-[#0E2242] border-[#38BDF8] ring-1 ring-[#38BDF8]/30'
                            : 'bg-[#081022] border-slate-400/15 hover:border-slate-400/35'
                        }`}
                      >
                        <input
                          type="radio"
                          name="paymentProvider"
                          value={option.id}
                          checked={active}
                          onChange={() => onPaymentProviderChange(option.id)}
                          className="sr-only"
                        />
                        <span
                          className={`w-8 h-8 rounded-lg flex items-center justify-center shrink-0 ${
                            active
                              ? 'bg-[#0EA5E9] text-white'
                              : 'bg-[#111E38] text-[#94A3B8]'
                          }`}
                        >
                          <Icon className="w-4 h-4" />
                        </span>
                        <div className="min-w-0 flex-1">
                          <span className="block text-xs font-semibold text-[#F1F5F9]">
                            {option.label}
                          </span>
                          <span className="block text-[11px] text-[#94A3B8] truncate">
                            {option.sublabel}
                          </span>
                        </div>
                        <span
                          aria-hidden="true"
                          className={`w-4 h-4 rounded-full border flex items-center justify-center shrink-0 ${
                            active ? 'border-[#38BDF8]' : 'border-slate-600'
                          }`}
                        >
                          {active && <span className="w-2 h-2 rounded-full bg-[#38BDF8]" />}
                        </span>
                      </label>
                    );
                  })}
                </div>
              </fieldset>

              <div>
                <label
                  htmlFor="contact-info-input"
                  className="block text-xs font-medium text-[#CBD5E1] mb-1.5"
                >
                  Email hoặc SĐT nhận vé (tùy chọn)
                </label>
                <input
                  id="contact-info-input"
                  type="text"
                  value={contactInfo}
                  onChange={(e) => onContactInfoChange(e.target.value)}
                  placeholder="vd: 0912345678 hoặc email@domain.com"
                  maxLength={120}
                  className="w-full h-10 px-3 rounded-lg border border-slate-400/20 bg-[#070E1F] text-xs text-[#F1F5F9] placeholder:text-[#64748B] focus:outline-none focus:border-[#38BDF8] focus:ring-2 focus:ring-[#38BDF8]/20"
                />
              </div>
            </div>
          ) : (
            <div className="rounded-xl bg-[#070E1F] border border-slate-400/15 px-3.5 py-3 flex items-start gap-2.5 text-xs text-[#CBD5E1]">
              <Info className="w-4 h-4 text-[#38BDF8] shrink-0 mt-0.5" />
              <span>Phiên bản v1 thanh toán mặc định bằng Tiền mặt tại quầy.</span>
            </div>
          )}

          {/* Total & Dynamic HATEOAS Buttons */}
          <div className="pt-3.5 border-t border-slate-400/15 space-y-2.5">
            <div className="flex items-baseline justify-between">
              <span className="text-sm font-medium text-[#94A3B8]">Cần thanh toán</span>
              <span className="text-xl font-bold font-mono tabular-nums text-[#F8FAFC]">
                {formatVnd(reservation.totalAmount)}
              </span>
            </div>

            {canConfirm && (
              <button
                type="button"
                onClick={onConfirmPayment}
                disabled={isConfirming || isReleasing}
                className="w-full h-11 px-4 rounded-xl bg-gradient-to-b from-[#2563EB] to-[#1D4ED8] hover:from-[#3B82F6] hover:to-[#1E40AF] text-white text-sm font-semibold shadow-[0_8px_22px_-6px_rgba(37,99,235,0.60)] ring-1 ring-inset ring-white/20 transition-all inline-flex items-center justify-center gap-2 disabled:opacity-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#60A5FA] focus-visible:ring-offset-2 focus-visible:ring-offset-[#0B1324]"
              >
                {isConfirming && <Loader2 className="w-4 h-4 animate-spin" />}
                <span>{confirmLink?.title || 'Xác nhận thanh toán'}</span>
              </button>
            )}

            {canRelease && (
              <button
                type="button"
                onClick={onReleaseReservation}
                disabled={isConfirming || isReleasing}
                className="w-full h-10 px-4 rounded-xl border border-slate-400/20 bg-[#0D172D] hover:bg-[#162544] text-[#CBD5E1] hover:text-white text-xs font-semibold transition-colors inline-flex items-center justify-center gap-2 disabled:opacity-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-slate-400"
              >
                {isReleasing && <Loader2 className="w-3.5 h-3.5 animate-spin" />}
                <span>{releaseLink?.title || 'Hủy giữ ghế'}</span>
              </button>
            )}
          </div>
        </>
      )}

      {/* STATE 3: CONFIRMED (Paid) */}
      {isConfirmed && reservation && (
        <>
          <div className="rounded-xl bg-emerald-950/45 border border-emerald-500/35 px-3.5 py-3 flex items-start gap-2.5">
            <CheckCircle2 className="w-5 h-5 text-emerald-400 shrink-0 mt-0.5" />
            <div className="min-w-0">
              <p className="text-sm font-semibold text-emerald-200">Thanh toán thành công</p>
              <p className="text-xs text-emerald-300/85 mt-0.5">
                Hóa đơn:{' '}
                <span className="font-mono tabular-nums font-bold text-emerald-100" data-testid="confirmed-invoice">
                  {reservation.invoiceNumber}
                </span>
              </p>
            </div>
          </div>

          <div className="rounded-xl bg-[#070E1F] border border-slate-400/15 p-3.5 space-y-2 text-xs">
            <div className="flex items-center justify-between gap-2">
              <span className="text-[#94A3B8]">Ghế đã đặt</span>
              <span className="font-mono tabular-nums font-bold text-[#7DD3FC]">
                {reservation.seats.map((s) => s.id).join(', ')}
              </span>
            </div>
            <div className="flex items-center justify-between gap-2">
              <span className="text-[#94A3B8]">Phương thức</span>
              <span className="font-medium text-[#E2E8F0]">
                {formatPaymentProviderLabel(reservation.paymentProvider)}
              </span>
            </div>
            {reservation.contactInfo && (
              <div className="flex items-center justify-between gap-2">
                <span className="text-[#94A3B8]">Liên hệ</span>
                <span className="font-medium text-[#E2E8F0] truncate max-w-[180px]">
                  {reservation.contactInfo}
                </span>
              </div>
            )}
            <div className="pt-2 border-t border-slate-400/15 flex items-baseline justify-between">
              <span className="text-[#94A3B8] font-medium">Đã thanh toán</span>
              <span className="font-mono tabular-nums text-base font-bold text-[#F8FAFC]">
                {formatVnd(reservation.totalAmount)}
              </span>
            </div>
          </div>

          <div className="space-y-2.5">
            {canDownloadTicket && (
              <button
                type="button"
                onClick={onDownloadTicket}
                disabled={isLoadingTicket}
                className="w-full h-11 px-4 rounded-xl bg-gradient-to-b from-[#2563EB] to-[#1D4ED8] hover:from-[#3B82F6] hover:to-[#1E40AF] text-white text-sm font-semibold shadow-[0_8px_22px_-6px_rgba(37,99,235,0.60)] ring-1 ring-inset ring-white/20 transition-all inline-flex items-center justify-center gap-2 disabled:opacity-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#60A5FA] focus-visible:ring-offset-2 focus-visible:ring-offset-[#0B1324]"
              >
                {isLoadingTicket ? (
                  <Loader2 className="w-4 h-4 animate-spin" />
                ) : (
                  <Ticket className="w-4 h-4" />
                )}
                <span>{downloadTicketLink?.title || 'Xem vé điện tử'}</span>
              </button>
            )}

            <button
              type="button"
              onClick={onStartNewBooking}
              className="w-full h-10 px-4 rounded-xl border border-slate-400/20 bg-[#0D172D] hover:bg-[#162544] text-[#CBD5E1] hover:text-white text-xs font-semibold transition-colors"
            >
              Đặt thêm vé khác
            </button>
          </div>
        </>
      )}
    </div>
  );

  const mobileBarTotal = reservation ? reservation.totalAmount : selectedTotal;
  const mobileBarCount = reservation ? reservation.seats.length : selectedSeatIds.length;

  return (
    <>
      {/* Desktop Sticky Checkout Panel */}
      <aside
        aria-label="Tóm tắt đặt vé và thanh toán"
        className="hidden lg:block sticky top-22 galaxy-card rounded-2xl p-5"
      >
        {panelBody}
      </aside>

      {/* Mobile Compact Fixed Bottom Bar */}
      <div className="lg:hidden fixed bottom-0 left-0 right-0 z-30 bg-[#081022]/95 backdrop-blur-md border-t border-slate-400/15 shadow-[0_-8px_24px_rgba(2,6,23,0.65)]">
        <div className="h-16 px-4 flex items-center justify-between gap-3">
          <button
            type="button"
            onClick={() => onSetMobileSheetOpen(true)}
            aria-label="Mở chi tiết thanh toán"
            className="min-w-0 flex-1 text-left flex items-center gap-2.5"
          >
            <div className="min-w-0">
              <div className="flex items-center gap-1.5 text-[11px] text-[#94A3B8]">
                {isLocked ? (
                  <span
                    className={`font-mono tabular-nums font-bold ${
                      isUrgentCountdown ? 'text-rose-300' : 'text-amber-300'
                    }`}
                  >
                    Giữ ghế · {formatCountdown(remainingSeconds)}
                  </span>
                ) : isConfirmed ? (
                  <span className="text-emerald-400 font-semibold">Đã thanh toán</span>
                ) : (
                  <span>
                    {mobileBarCount > 0 ? `${mobileBarCount} ghế đã chọn` : 'Chưa chọn ghế'}
                  </span>
                )}
                <ChevronUp className="w-3.5 h-3.5 shrink-0 text-[#64748B]" />
              </div>
              <p className="font-mono tabular-nums text-base font-bold text-[#F8FAFC] leading-tight">
                {formatVnd(mobileBarTotal)}
              </p>
            </div>
          </button>

          {isConfirmed && canDownloadTicket ? (
            <button
              type="button"
              onClick={onDownloadTicket}
              disabled={isLoadingTicket}
              className="h-10 px-4 rounded-xl bg-gradient-to-b from-[#2563EB] to-[#1D4ED8] text-white text-xs font-semibold whitespace-nowrap shrink-0 inline-flex items-center gap-1.5"
            >
              <Ticket className="w-3.5 h-3.5" />
              <span>Xem vé điện tử</span>
            </button>
          ) : isLocked ? (
            <button
              type="button"
              onClick={() => onSetMobileSheetOpen(true)}
              className="h-10 px-4 rounded-xl bg-gradient-to-b from-[#2563EB] to-[#1D4ED8] text-white text-xs font-semibold whitespace-nowrap shrink-0"
            >
              Thanh toán ngay
            </button>
          ) : (
            <button
              type="button"
              onClick={() => {
                if (selectedSeatIds.length > 0) {
                  onSetMobileSheetOpen(true);
                }
              }}
              disabled={selectedSeatIds.length === 0}
              className="h-10 px-4 rounded-xl bg-gradient-to-b from-[#2563EB] to-[#1D4ED8] text-white text-xs font-semibold whitespace-nowrap shrink-0 disabled:opacity-40"
            >
              Tiếp tục
            </button>
          )}
        </div>
      </div>

      {/* Mobile Bottom Sheet */}
      {mobileSheetOpen && (
        <div
          className="lg:hidden fixed inset-0 z-40 flex items-end bg-[#020617]/75 backdrop-blur-xs"
          role="dialog"
          aria-modal="true"
          aria-label="Chi tiết đặt vé và thanh toán"
        >
          <div
            aria-hidden="true"
            onClick={() => onSetMobileSheetOpen(false)}
            className="absolute inset-0 w-full h-full"
          />
          <div className="relative z-10 w-full max-h-[86vh] overflow-y-auto bg-[#0B1326] rounded-t-3xl border-t border-slate-400/20 p-5 pb-7 animate-sheet-up shadow-[0_-16px_40px_rgba(2,6,23,0.85)]">
            <div className="flex items-center justify-between mb-3">
              <div className="w-10 h-1 rounded-full bg-slate-600 mx-auto" aria-hidden="true" />
              <button
                type="button"
                onClick={() => onSetMobileSheetOpen(false)}
                aria-label="Đóng"
                className="absolute right-4 top-3.5 w-8 h-8 rounded-lg inline-flex items-center justify-center text-[#94A3B8] hover:text-white hover:bg-white/10"
              >
                <X className="w-4 h-4" />
              </button>
            </div>
            {panelBody}
          </div>
        </div>
      )}
    </>
  );
}
