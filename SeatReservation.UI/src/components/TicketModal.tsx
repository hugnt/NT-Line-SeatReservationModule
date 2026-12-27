import {Calendar, Check, Copy, MapPin, X} from 'lucide-react';
import {useEffect, useMemo, useState} from 'react';
import type {ETicketResponse} from '../types/cinema';
import {
  formatPaymentProviderLabel,
  formatVnd,
  generateQrMatrix,
} from '../utils/cinemaRules';

interface TicketModalProps {
  ticket: ETicketResponse | null;
  onClose: () => void;
}

export function TicketModal({ticket, onClose}: TicketModalProps) {
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    if (!ticket) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [ticket, onClose]);

  const qrMatrix = useMemo(
    () => (ticket ? generateQrMatrix(ticket.ticketCode) : []),
    [ticket],
  );

  if (!ticket) return null;

  const seatLabels = ticket.seats.map((s) => s.id);
  const paidTimeFormatted = ticket.paidAt
    ? new Date(ticket.paidAt).toLocaleString('vi-VN', {
        hour: '2-digit',
        minute: '2-digit',
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
      })
    : '';

  const handleCopyCode = async () => {
    try {
      await navigator.clipboard.writeText(ticket.ticketCode);
      setCopied(true);
      setTimeout(() => setCopied(false), 1800);
    } catch {
      // Clipboard API unavailable
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[#020617]/80 backdrop-blur-xs"
      role="dialog"
      aria-modal="true"
      aria-labelledby="eticket-modal-title"
    >
      <div
        aria-hidden="true"
        onClick={onClose}
        className="absolute inset-0 w-full h-full"
      />

      <div className="relative z-10 w-full max-w-[392px] animate-modal-in">
        {/* Authentic Deep Navy Galaxy E-Ticket Stub */}
        <div className="rounded-2xl overflow-hidden border border-sky-400/25 shadow-[0_28px_64px_rgba(2,6,23,0.85)] bg-[#0C162B]">
          {/* Upper Metallic Navy-Galaxy Band */}
          <div className="bg-gradient-to-br from-[#13264D] via-[#0D1A36] to-[#081024] text-white px-5 pt-5 pb-4 border-b border-sky-400/15 relative">
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="text-[11px] font-medium text-[#7DD3FC] tracking-wide">
                  Vé điện tử · Beta Cinemas
                </p>
                <h2
                  id="eticket-modal-title"
                  className="text-base font-bold text-white mt-1 leading-snug"
                >
                  Lật Mặt 8: Vòng Tay Nắng
                </h2>
                <div className="flex items-center gap-2 mt-1.5 text-xs text-slate-300">
                  <span className="px-1.5 py-0.5 rounded bg-[#0EA5E9]/25 border border-[#38BDF8]/45 text-[#7DD3FC] font-mono text-[10px] font-bold leading-none">
                    T13
                  </span>
                  <span>2D Phụ Đề</span>
                </div>
              </div>
              <button
                type="button"
                onClick={onClose}
                aria-label="Đóng vé điện tử"
                className="w-8 h-8 rounded-lg inline-flex items-center justify-center text-slate-400 hover:text-white hover:bg-white/10 transition-colors"
              >
                <X className="w-4 h-4" />
              </button>
            </div>
          </div>

          {/* Middle Ticket Details */}
          <div className="px-5 pt-4 pb-5 bg-[#0C162B] space-y-4">
            <div className="grid grid-cols-2 gap-3 text-xs">
              <div>
                <span className="text-[#94A3B8] block">Rạp chiếu</span>
                <span className="font-semibold text-[#F1F5F9] mt-0.5 inline-flex items-center gap-1">
                  <MapPin className="w-3.5 h-3.5 text-[#38BDF8] shrink-0" />
                  Beta Thanh Xuân
                </span>
              </div>
              <div>
                <span className="text-[#94A3B8] block">Suất chiếu</span>
                <span className="font-semibold text-[#F1F5F9] mt-0.5 inline-flex items-center gap-1">
                  <Calendar className="w-3.5 h-3.5 text-[#38BDF8] shrink-0" />
                  20:00 · Phòng 04
                </span>
              </div>
            </div>

            <div className="rounded-xl bg-[#070E1F] border border-slate-400/15 p-3.5 grid grid-cols-2 gap-y-2.5 gap-x-3 text-xs">
              <div>
                <span className="text-[#94A3B8] block text-[11px]">Ghế</span>
                <span
                  className="font-mono tabular-nums font-bold text-sm text-[#38BDF8]"
                  data-testid="ticket-seats"
                >
                  {seatLabels.join(', ')}
                </span>
              </div>
              <div className="text-right">
                <span className="text-[#94A3B8] block text-[11px]">Tổng thanh toán</span>
                <span className="font-mono tabular-nums font-bold text-sm text-[#F8FAFC]">
                  {formatVnd(ticket.totalAmount)}
                </span>
              </div>
              <div>
                <span className="text-[#94A3B8] block text-[11px]">Mã hóa đơn</span>
                <span className="font-mono tabular-nums font-semibold text-[#CBD5E1]">
                  {ticket.invoiceNumber}
                </span>
              </div>
              <div className="text-right">
                <span className="text-[#94A3B8] block text-[11px]">Thanh toán</span>
                <span className="font-medium text-[#E2E8F0]">
                  {formatPaymentProviderLabel(ticket.paymentProvider)}
                </span>
              </div>
              {ticket.contactInfo && (
                <div className="col-span-2 pt-1.5 border-t border-slate-400/15 flex items-center justify-between gap-2">
                  <span className="text-[#94A3B8] text-[11px]">Liên hệ nhận vé</span>
                  <span className="font-medium text-[#E2E8F0] truncate">{ticket.contactInfo}</span>
                </div>
              )}
              {paidTimeFormatted && (
                <div className="col-span-2 pt-1.5 border-t border-slate-400/15 flex items-center justify-between gap-2">
                  <span className="text-[#94A3B8] text-[11px]">Thời gian thanh toán</span>
                  <span className="font-mono tabular-nums text-[11px] text-[#CBD5E1]">
                    {paidTimeFormatted}
                  </span>
                </div>
              )}
            </div>
          </div>

          {/* Perforated Tear Line with Circular Side Notches */}
          <div className="relative flex items-center bg-[#0C162B] h-6" aria-hidden="true">
            <span className="w-6 h-6 rounded-full bg-[#020617] border border-sky-400/20 -ml-3 shrink-0" />
            <div className="flex-1 border-t-2 border-dashed border-slate-600/70 mx-1.5" />
            <span className="w-6 h-6 rounded-full bg-[#020617] border border-sky-400/20 -mr-3 shrink-0" />
          </div>

          {/* Lower QR Stub (Pure white QR pad for high scanner contrast) */}
          <div className="px-5 pt-3 pb-5 bg-[#0C162B] flex flex-col items-center text-center">
            <div className="p-3 rounded-xl bg-white shadow-[0_8px_24px_rgba(2,6,23,0.55)]">
              <svg
                viewBox={`0 0 ${qrMatrix.length} ${qrMatrix.length}`}
                className="w-36 h-36"
                role="img"
                aria-label={`Mã QR vé ${ticket.ticketCode}`}
              >
                <rect width={qrMatrix.length} height={qrMatrix.length} fill="#FFFFFF" />
                {qrMatrix.map((row, rIdx) =>
                  row.map((filled, cIdx) =>
                    filled ? (
                      <rect
                        key={`${rIdx}-${cIdx}`}
                        x={cIdx}
                        y={rIdx}
                        width={1}
                        height={1}
                        fill="#060B18"
                      />
                    ) : null,
                  ),
                )}
              </svg>
            </div>

            <div className="mt-3.5 flex items-center gap-2">
              <span
                className="font-mono tabular-nums text-sm font-bold tracking-wider text-[#F8FAFC]"
                data-testid="ticket-code"
              >
                {ticket.ticketCode}
              </span>
              <button
                type="button"
                onClick={handleCopyCode}
                aria-label="Sao chép mã vé"
                className="w-7 h-7 rounded-md border border-slate-400/25 bg-[#0F1E3A] inline-flex items-center justify-center text-[#94A3B8] hover:text-white hover:border-[#38BDF8]/50 transition-colors"
              >
                {copied ? <Check className="w-3.5 h-3.5 text-emerald-400" /> : <Copy className="w-3.5 h-3.5" />}
              </button>
            </div>

            <p className="text-[11px] text-[#94A3B8] mt-2 max-w-[260px] leading-relaxed">
              Xuất trình mã QR này tại cổng soát vé trước giờ chiếu 15 phút.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
