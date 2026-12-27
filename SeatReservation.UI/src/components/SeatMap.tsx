import {Lock, Minus, Plus, RotateCcw, X} from 'lucide-react';
import {useMemo, useState} from 'react';
import type {ApiVersion, Seat, SeatType} from '../types/cinema';
import {buildPriceMap, buildSeatTypeLabelMap, COLS, formatVnd, ROWS} from '../utils/cinemaRules';

interface SeatMapProps {
  seats: Seat[];
  seatTypes: SeatType[];
  selectedSeatIds: string[];
  myLockedSeatIds: string[];
  apiVersion: ApiVersion;
  isLoading: boolean;
  isInteractionLocked: boolean;
  onSeatClick: (seat: Seat) => void;
}

const SWEETBOX_PAIRS: Array<[string, string]> = [
  ['I1', 'I2'],
  ['I3', 'I4'],
  ['I5', 'I6'],
  ['I7', 'I8'],
];

export function SeatMap({
  seats,
  seatTypes,
  selectedSeatIds,
  myLockedSeatIds,
  apiVersion,
  isLoading,
  isInteractionLocked,
  onSeatClick,
}: SeatMapProps) {
  const [zoom, setZoom] = useState(1);

  const seatById = useMemo(() => new Map(seats.map((s) => [s.id, s])), [seats]);
  const priceMap = useMemo(() => buildPriceMap(seatTypes), [seatTypes]);
  const seatTypeLabels = useMemo(() => buildSeatTypeLabelMap(seatTypes), [seatTypes]);
  const selectedSet = useMemo(() => new Set(selectedSeatIds), [selectedSeatIds]);
  const myLockedSet = useMemo(() => new Set(myLockedSeatIds), [myLockedSeatIds]);

  const handleZoomOut = () => setZoom((z) => Math.max(0.85, Number((z - 0.15).toFixed(2))));
  const handleZoomIn = () => setZoom((z) => Math.min(1.3, Number((z + 0.15).toFixed(2))));
  const handleZoomReset = () => setZoom(1);

  const renderSingleSeat = (seatId: string) => {
    const seat = seatById.get(seatId);
    if (!seat) {
      return (
        <div
          key={seatId}
          className="w-7 h-8 sm:w-10 sm:h-10 rounded-md bg-slate-800/70 animate-pulse"
        />
      );
    }

    const isSelected = selectedSet.has(seat.id);
    const isConfirmed = seat.status === 'Confirmed';
    const isLocked = seat.status === 'Locked';
    const isLockedByMe = isLocked && myLockedSet.has(seat.id);
    const isDisabled = isConfirmed || isLocked || isInteractionLocked;

    let styleClasses = '';
    if (isSelected) {
      styleClasses =
        'bg-gradient-to-b from-[#2563EB] via-[#1D4ED8] to-[#1E40AF] border-[#60A5FA] border-b-[#1E3A8A] text-white shadow-[0_0_16px_rgba(37,99,235,0.52),inset_0_1px_0_rgba(191,219,254,0.45)] animate-seat-pop';
    } else if (isConfirmed) {
      styleClasses =
        'bg-[#0A1120] border-[#172236] border-b-[#172236] text-[#334155] cursor-not-allowed';
    } else if (isLocked) {
      styleClasses = isLockedByMe
        ? 'bg-[#241709] border-[#F59E0B] border-b-[#B45309] text-[#FDE68A] shadow-[0_0_10px_rgba(245,158,11,0.20)] cursor-not-allowed'
        : 'bg-[#1D140A] border-dashed border-[#D97706]/80 border-b-[#D97706]/80 text-[#FBBF24]/90 cursor-not-allowed';
    } else if (seat.tier === 'Vip') {
      styleClasses =
        'bg-gradient-to-b from-[#1E1B16] to-[#141317] border-[#D4A24C]/60 border-b-[#9A6F26] text-[#F3D08B] hover:border-[#F3D08B] hover:from-[#292318] hover:to-[#1B1814] hover:-translate-y-[1px]';
    } else {
      styleClasses =
        'bg-gradient-to-b from-[#15233E] to-[#0E182D] border-[#29406B] border-b-[#36548A] text-[#CBD5E1] hover:border-[#38BDF8]/70 hover:from-[#1B2F54] hover:to-[#132240] hover:text-white hover:-translate-y-[1px]';
    }

    const statusText = isSelected
      ? 'Đang chọn'
      : isConfirmed
        ? 'Đã bán'
        : isLockedByMe
          ? 'Bạn đang giữ'
          : isLocked
            ? 'Đang giữ chỗ'
            : 'Trống';

    const tierLabel = seat.tier === 'Vip' ? 'Ghế VIP' : 'Ghế Thường';

    return (
      <button
        key={seat.id}
        type="button"
        disabled={isDisabled}
        aria-pressed={isSelected}
        aria-label={`${tierLabel} ${seat.id} — ${statusText} — ${formatVnd(priceMap[seat.tier])}`}
        onClick={() => onSeatClick(seat)}
        className={`relative w-7 h-8 sm:w-10 sm:h-10 rounded-t-[6px] sm:rounded-t-[7px] rounded-b-[3px] sm:rounded-b-[4px] border border-b-[2.5px] flex flex-col items-center justify-center transition-all duration-150 active:scale-95 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#60A5FA] focus-visible:ring-offset-1 focus-visible:ring-offset-[#070E1F] select-none ${styleClasses} ${
          isInteractionLocked && seat.status === 'Available' ? 'opacity-50 cursor-not-allowed' : ''
        }`}
      >
        {/* Single-shot expanding sapphire pulse ring on selection */}
        {isSelected && (
          <span
            aria-hidden="true"
            className="pointer-events-none absolute -inset-[2px] rounded-t-[8px] rounded-b-[5px] border border-[#60A5FA]/85 animate-seat-ring"
          />
        )}
        {/* Architectural headrest edge highlight */}
        <span
          aria-hidden="true"
          className={`absolute top-[2px] left-1.5 right-1.5 h-[1.5px] rounded-full ${
            isSelected
              ? 'bg-white/50'
              : isConfirmed
                ? 'bg-slate-800/80'
                : seat.tier === 'Vip' && !isLocked
                  ? 'bg-[#F3D08B]/35'
                  : isLocked
                    ? 'bg-amber-400/35'
                    : 'bg-sky-300/20'
          }`}
        />

        {isConfirmed ? (
          <X className="w-3.5 h-3.5 stroke-[1.75]" aria-hidden="true" />
        ) : isLocked ? (
          <span className="flex flex-col items-center leading-none gap-0.5">
            <Lock className="w-2.5 h-2.5 stroke-[2.2]" aria-hidden="true" />
            <span className="font-mono tabular-nums text-[9px] font-semibold">{seat.id}</span>
          </span>
        ) : (
          <span className="font-mono tabular-nums text-[10px] sm:text-[11px] font-semibold leading-none mt-0.5">
            {seat.id}
          </span>
        )}
      </button>
    );
  };

  const renderSweetboxPair = (pair: [string, string]) => {
    const [leftId, rightId] = pair;
    const leftSeat = seatById.get(leftId);
    const rightSeat = seatById.get(rightId);

    if (!leftSeat || !rightSeat) {
      return (
        <div
          key={leftId}
          className="w-[60px] sm:w-[86px] h-8 sm:h-10 rounded-md bg-slate-800/70 animate-pulse"
        />
      );
    }

    const isSelected = selectedSet.has(leftId) || selectedSet.has(rightId);
    const isConfirmed = leftSeat.status === 'Confirmed' || rightSeat.status === 'Confirmed';
    const isLocked = !isConfirmed && (leftSeat.status === 'Locked' || rightSeat.status === 'Locked');
    const isLockedByMe = isLocked && (myLockedSet.has(leftId) || myLockedSet.has(rightId));
    const isDisabled = isConfirmed || isLocked || isInteractionLocked;

    let styleClasses = '';
    if (isSelected) {
      styleClasses =
        'bg-gradient-to-b from-[#2563EB] via-[#1D4ED8] to-[#1E40AF] border-[#60A5FA] border-b-[#1E3A8A] text-white shadow-[0_0_18px_rgba(37,99,235,0.52),inset_0_1px_0_rgba(191,219,254,0.45)] animate-seat-pop';
    } else if (isConfirmed) {
      styleClasses =
        'bg-[#0A1120] border-[#172236] border-b-[#172236] text-[#334155] cursor-not-allowed';
    } else if (isLocked) {
      styleClasses = isLockedByMe
        ? 'bg-[#241709] border-[#F59E0B] border-b-[#B45309] text-[#FDE68A] shadow-[0_0_10px_rgba(245,158,11,0.20)] cursor-not-allowed'
        : 'bg-[#1D140A] border-dashed border-[#D97706]/80 border-b-[#D97706]/80 text-[#FBBF24]/90 cursor-not-allowed';
    } else {
      styleClasses =
        'bg-gradient-to-b from-[#231640] to-[#160E2B] border-[#A855F7]/55 border-b-[#7E22CE] text-[#E9D5FF] hover:border-[#C084FC] hover:from-[#2D1C52] hover:to-[#1D1238] hover:text-white hover:-translate-y-[1px]';
    }

    const statusText = isSelected
      ? 'Đang chọn'
      : isConfirmed
        ? 'Đã bán'
        : isLockedByMe
          ? 'Bạn đang giữ'
          : isLocked
            ? 'Đang giữ chỗ'
            : apiVersion === 'v1'
              ? 'Không hỗ trợ trên v1'
              : 'Trống';

    return (
      <button
        key={`${leftId}-${rightId}`}
        type="button"
        disabled={isDisabled}
        aria-pressed={isSelected}
        aria-label={`Ghế Đôi Sweetbox ${leftId}-${rightId} — ${statusText} — ${formatVnd(priceMap.Sweetbox * 2)}`}
        onClick={() => onSeatClick(leftSeat)}
        className={`relative w-[60px] sm:w-[86px] h-8 sm:h-10 rounded-t-[8px] sm:rounded-t-[9px] rounded-b-[4px] sm:rounded-b-[5px] border border-b-[2.5px] flex items-center justify-center transition-all duration-150 active:scale-95 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#60A5FA] focus-visible:ring-offset-1 focus-visible:ring-offset-[#070E1F] select-none ${styleClasses} ${
          isInteractionLocked && leftSeat.status === 'Available' ? 'opacity-50 cursor-not-allowed' : ''
        } ${apiVersion === 'v1' && leftSeat.status === 'Available' ? 'opacity-45' : ''}`}
      >
        {/* Single-shot expanding sapphire pulse ring on selection */}
        {isSelected && (
          <span
            aria-hidden="true"
            className="pointer-events-none absolute -inset-[2px] rounded-t-[10px] rounded-b-[6px] border border-[#60A5FA]/85 animate-seat-ring"
          />
        )}
        {/* Subtle loveseat center cushion stitch */}
        <span
          aria-hidden="true"
          className={`absolute top-1.5 bottom-1.5 left-1/2 -translate-x-1/2 w-[1px] ${
            isSelected
              ? 'bg-white/30'
              : isConfirmed
                ? 'bg-slate-800'
                : isLocked
                  ? 'bg-amber-400/35'
                  : 'bg-[#C084FC]/30'
          }`}
        />

        {isConfirmed ? (
          <span className="flex items-center gap-3.5" aria-hidden="true">
            <X className="w-3.5 h-3.5 stroke-[1.75]" />
            <X className="w-3.5 h-3.5 stroke-[1.75]" />
          </span>
        ) : isLocked ? (
          <span className="flex items-center gap-1 leading-none">
            <Lock className="w-2.5 h-2.5 stroke-[2.2]" aria-hidden="true" />
            <span className="font-mono tabular-nums text-[9px] sm:text-[10px] font-semibold">
              {leftId}·{rightId}
            </span>
          </span>
        ) : (
          <span className="w-full grid grid-cols-2 items-center text-center font-mono tabular-nums text-[10px] sm:text-[11px] font-semibold leading-none mt-0.5">
            <span>{leftId}</span>
            <span>{rightId}</span>
          </span>
        )}
      </button>
    );
  };

  return (
    <section
      aria-label="Sơ đồ phòng chiếu"
      className="galaxy-card rounded-2xl p-4 sm:p-6"
    >
      {/* Top strip: auditorium label + mobile zoom controls */}
      <div className="flex items-center justify-between gap-3 mb-4">
        <div>
          <h2 className="text-sm sm:text-base font-semibold text-[#F8FAFC] tracking-[-0.01em]">
            Sơ đồ phòng chiếu 04
          </h2>
          <p className="text-xs text-[#94A3B8] mt-0.5">
            {apiVersion === 'v1'
              ? 'Chế độ API v1: chọn tối đa 1 ghế đơn (hàng A–H)'
              : 'Chọn tối đa 8 ghế · Hàng I là cặp ghế đôi Sweetbox'}
          </p>
        </div>

        {/* Zoom controls for touch/mobile viewports */}
        <div
          className="flex lg:hidden items-center gap-1 bg-[#081022] border border-slate-400/20 rounded-lg p-0.5"
          aria-label="Phóng to thu nhỏ sơ đồ ghế"
        >
          <button
            type="button"
            onClick={handleZoomOut}
            disabled={zoom <= 0.85}
            aria-label="Thu nhỏ sơ đồ"
            className="w-8 h-8 inline-flex items-center justify-center rounded-md text-[#CBD5E1] hover:bg-[#132242] disabled:opacity-35"
          >
            <Minus className="w-3.5 h-3.5" />
          </button>
          <button
            type="button"
            onClick={handleZoomReset}
            aria-label="Đặt lại tỉ lệ 100%"
            className="px-1.5 h-8 inline-flex items-center gap-1 text-[11px] font-mono tabular-nums text-[#94A3B8]"
          >
            {Math.round(zoom * 100)}%
            {zoom !== 1 && <RotateCcw className="w-2.5 h-2.5" />}
          </button>
          <button
            type="button"
            onClick={handleZoomIn}
            disabled={zoom >= 1.3}
            aria-label="Phóng to sơ đồ"
            className="w-8 h-8 inline-flex items-center justify-center rounded-md text-[#CBD5E1] hover:bg-[#132242] disabled:opacity-35"
          >
            <Plus className="w-3.5 h-3.5" />
          </button>
        </div>
      </div>

      {/* Auditorium Stage Frame */}
      <div className="auditorium-stage rounded-xl px-2 py-5 sm:px-6 sm:py-7 overflow-x-auto">
        <div
          className="min-w-[296px] sm:min-w-[440px] mx-auto flex flex-col items-center origin-top transition-transform duration-150"
          style={zoom !== 1 ? {transform: `scale(${zoom})`, marginBottom: `${(zoom - 1) * 320}px`} : undefined}
        >
          {/* Architectural Curved Projection Screen */}
          <div className="w-full max-w-[468px] mb-6 sm:mb-8 flex flex-col items-center">
            <svg
              viewBox="0 0 468 54"
              className="w-full h-11 sm:h-13 overflow-visible"
              aria-hidden="true"
            >
              <defs>
                <linearGradient id="screenBeam" x1="0%" y1="0%" x2="0%" y2="100%">
                  <stop offset="0%" stopColor="#38BDF8" stopOpacity="0.22" />
                  <stop offset="55%" stopColor="#1D4ED8" stopOpacity="0.06" />
                  <stop offset="100%" stopColor="#020617" stopOpacity="0" />
                </linearGradient>
                <linearGradient id="screenBar" x1="0%" y1="0%" x2="100%" y2="0%">
                  <stop offset="0%" stopColor="#38BDF8" stopOpacity="0.35" />
                  <stop offset="28%" stopColor="#7DD3FC" stopOpacity="0.9" />
                  <stop offset="50%" stopColor="#F0F9FF" stopOpacity="1" />
                  <stop offset="72%" stopColor="#7DD3FC" stopOpacity="0.9" />
                  <stop offset="100%" stopColor="#38BDF8" stopOpacity="0.35" />
                </linearGradient>
              </defs>
              <path
                d="M 24 22 Q 234 2 444 22 L 424 54 Q 234 36 44 54 Z"
                fill="url(#screenBeam)"
              />
              <path
                d="M 22 22 Q 234 2 446 22"
                fill="none"
                stroke="url(#screenBar)"
                strokeWidth="3"
                strokeLinecap="round"
              />
            </svg>
            <span className="text-[10px] sm:text-[11px] font-semibold text-[#7DA2C8] tracking-[0.38em] -mt-3 select-none">
              MÀN HÌNH
            </span>
          </div>

          {/* Seat Rows A - I */}
          {isLoading && seats.length === 0 ? (
            <div className="space-y-2.5 w-full max-w-[440px] py-4" role="status" aria-label="Đang tải sơ đồ ghế">
              {ROWS.map((row) => (
                <div key={row} className="flex items-center justify-center gap-2">
                  <span className="w-4 font-mono text-xs text-[#64748B]">{row}</span>
                  <div className="flex gap-1.5">
                    {[1, 2, 3, 4].map((c) => (
                      <div key={c} className="w-7 h-8 sm:w-10 sm:h-10 rounded-md bg-slate-800/60 animate-pulse" />
                    ))}
                  </div>
                  <div className="w-3 sm:w-7" />
                  <div className="flex gap-1.5">
                    {[5, 6, 7, 8].map((c) => (
                      <div key={c} className="w-7 h-8 sm:w-10 sm:h-10 rounded-md bg-slate-800/60 animate-pulse" />
                    ))}
                  </div>
                  <span className="w-4 font-mono text-xs text-[#64748B]">{row}</span>
                </div>
              ))}
            </div>
          ) : (
            <div className="space-y-2 sm:space-y-2.5" data-testid="seat-grid">
              {ROWS.map((row) => {
                const isSweetboxRow = row === 'I';
                const isVipStart = row === 'D';

                return (
                  <div
                    key={row}
                    className={`flex items-center justify-center gap-1.5 sm:gap-2.5 ${
                      isVipStart || isSweetboxRow ? 'pt-2.5' : ''
                    }`}
                  >
                    <span
                      aria-hidden="true"
                      className="w-4 text-center font-mono text-[11px] font-semibold text-[#64748B] select-none"
                    >
                      {row}
                    </span>

                    {isSweetboxRow ? (
                      <>
                        <div className="flex items-center gap-1 sm:gap-2">
                          {renderSweetboxPair(SWEETBOX_PAIRS[0])}
                          {renderSweetboxPair(SWEETBOX_PAIRS[1])}
                        </div>
                        <div className="w-3 sm:w-7 shrink-0" aria-hidden="true" />
                        <div className="flex items-center gap-1 sm:gap-2">
                          {renderSweetboxPair(SWEETBOX_PAIRS[2])}
                          {renderSweetboxPair(SWEETBOX_PAIRS[3])}
                        </div>
                      </>
                    ) : (
                      <>
                        <div className="flex items-center gap-1 sm:gap-1.5">
                          {COLS.slice(0, 4).map((col) => renderSingleSeat(`${row}${col}`))}
                        </div>
                        <div className="w-3 sm:w-7 shrink-0" aria-hidden="true" />
                        <div className="flex items-center gap-1 sm:gap-1.5">
                          {COLS.slice(4, 8).map((col) => renderSingleSeat(`${row}${col}`))}
                        </div>
                      </>
                    )}

                    <span
                      aria-hidden="true"
                      className="w-4 text-center font-mono text-[11px] font-semibold text-[#64748B] select-none"
                    >
                      {row}
                    </span>
                  </div>
                );
              })}
            </div>
          )}

          {/* Column guide numbers */}
          <div className="mt-4 flex items-center justify-center gap-1.5 sm:gap-2.5" aria-hidden="true">
            <span className="w-4" />
            <div className="flex items-center gap-1 sm:gap-1.5">
              {COLS.slice(0, 4).map((col) => (
                <span
                  key={col}
                  className="w-7 sm:w-10 text-center font-mono text-[10px] text-[#475569]"
                >
                  {col}
                </span>
              ))}
            </div>
            <div className="w-3 sm:w-7 shrink-0 text-center text-[9px] text-[#475569] font-medium whitespace-nowrap">
              <span className="hidden sm:inline">Lối đi</span>
            </div>
            <div className="flex items-center gap-1 sm:gap-1.5">
              {COLS.slice(4, 8).map((col) => (
                <span
                  key={col}
                  className="w-7 sm:w-10 text-center font-mono text-[10px] text-[#475569]"
                >
                  {col}
                </span>
              ))}
            </div>
            <span className="w-4" />
          </div>
        </div>
      </div>

      {/* Seat Legend with Live Prices from seatTypes */}
      <div className="mt-4 pt-4 border-t border-slate-400/15 grid grid-cols-2 sm:grid-cols-3 gap-x-4 gap-y-3 text-xs">
        <div className="flex items-center gap-2.5">
          <span
            aria-hidden="true"
            className="w-5 h-5 shrink-0 rounded-t-[5px] rounded-b-[3px] bg-gradient-to-b from-[#15233E] to-[#0E182D] border border-[#29406B] border-b-[2px] border-b-[#36548A]"
          />
          <div className="min-w-0 leading-tight">
            <span className="text-[#E2E8F0] font-medium block truncate">{seatTypeLabels.Standard}</span>
            <span className="font-mono tabular-nums text-[11px] text-[#94A3B8]">
              {formatVnd(priceMap.Standard)}
            </span>
          </div>
        </div>

        <div className="flex items-center gap-2.5">
          <span
            aria-hidden="true"
            className="w-5 h-5 shrink-0 rounded-t-[5px] rounded-b-[3px] bg-gradient-to-b from-[#1E1B16] to-[#141317] border border-[#D4A24C]/65 border-b-[2px] border-b-[#9A6F26]"
          />
          <div className="min-w-0 leading-tight">
            <span className="text-[#E2E8F0] font-medium block truncate">{seatTypeLabels.Vip}</span>
            <span className="font-mono tabular-nums text-[11px] text-[#F3D08B]/85">
              {formatVnd(priceMap.Vip)}
            </span>
          </div>
        </div>

        <div className="flex items-center gap-2.5">
          <span
            aria-hidden="true"
            className="w-7 h-5 shrink-0 rounded-t-[6px] rounded-b-[3px] bg-gradient-to-b from-[#231640] to-[#160E2B] border border-[#A855F7]/60 border-b-[2px] border-b-[#7E22CE]"
          />
          <div className="min-w-0 leading-tight">
            <span className="text-[#E2E8F0] font-medium block truncate">{seatTypeLabels.Sweetbox}</span>
            <span className="font-mono tabular-nums text-[11px] text-[#E9D5FF]/85">
              {formatVnd(priceMap.Sweetbox)}/ghế
            </span>
          </div>
        </div>

        <div className="flex items-center gap-2.5">
          <span
            aria-hidden="true"
            className="w-5 h-5 shrink-0 rounded-t-[5px] rounded-b-[3px] bg-gradient-to-b from-[#2563EB] to-[#1E40AF] border border-[#60A5FA] border-b-[2px] border-b-[#1E3A8A]"
          />
          <span className="text-[#E2E8F0] font-medium">Đang chọn</span>
        </div>

        <div className="flex items-center gap-2.5">
          <span
            aria-hidden="true"
            className="w-5 h-5 shrink-0 rounded-t-[5px] rounded-b-[3px] bg-[#1D140A] border border-dashed border-[#D97706] inline-flex items-center justify-center text-[#FBBF24]"
          >
            <Lock className="w-2.5 h-2.5" />
          </span>
          <span className="text-[#E2E8F0] font-medium">Đang giữ chỗ</span>
        </div>

        <div className="flex items-center gap-2.5">
          <span
            aria-hidden="true"
            className="w-5 h-5 shrink-0 rounded-t-[5px] rounded-b-[3px] bg-[#0A1120] border border-[#172236] inline-flex items-center justify-center text-[#475569]"
          >
            <X className="w-3 h-3 stroke-[1.75]" />
          </span>
          <span className="text-[#94A3B8] font-medium">Đã bán</span>
        </div>
      </div>
    </section>
  );
}
