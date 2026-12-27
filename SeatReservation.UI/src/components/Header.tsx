import {RefreshCw, SlidersHorizontal} from 'lucide-react';
import type {ApiVersion, ApiVersionInfo} from '../types/cinema';
import {isVersionDeprecated} from '../utils/cinemaRules';

interface HeaderProps {
  apiVersion: ApiVersion;
  versionInfo: ApiVersionInfo | null;
  isRefreshing: boolean;
  onRefresh: () => void;
  onOpenDevLab: () => void;
}

export function Header({
  apiVersion,
  versionInfo,
  isRefreshing,
  onRefresh,
  onOpenDevLab,
}: HeaderProps) {
  const isDeprecated = isVersionDeprecated(apiVersion, versionInfo);
  return (
    <header className="sticky top-0 z-30 bg-[#070D1D]/90 backdrop-blur-md border-b border-slate-400/15">
      <div className="max-w-6xl mx-auto px-4 lg:px-6 h-14 sm:h-16 flex items-center justify-between gap-3">
        <div className="min-w-0 flex-1">
          <div className="flex items-center gap-2 min-w-0">
            <h1 className="text-sm sm:text-base font-bold text-[#F8FAFC] tracking-[-0.01em] truncate">
              Lật Mặt 8: Vòng Tay Nắng
            </h1>
            <span className="shrink-0 inline-flex items-center px-1.5 py-0.5 rounded-[4px] bg-[#0EA5E9]/20 border border-[#38BDF8]/45 text-[#7DD3FC] font-mono text-[10px] sm:text-[11px] font-bold leading-none tracking-wide">
              T13
            </span>
            <span className="hidden sm:inline shrink-0 text-xs font-medium text-[#94A3B8] whitespace-nowrap">
              · 2D Phụ Đề
            </span>
          </div>
          <p className="text-[11px] sm:text-xs text-[#94A3B8] truncate mt-0.5">
            Beta Thanh Xuân · Phòng 04 · 20:00 Hôm nay
          </p>
        </div>

        <div className="flex items-center gap-2 shrink-0">
          <button
            type="button"
            onClick={onRefresh}
            disabled={isRefreshing}
            aria-label="Làm mới sơ đồ ghế"
            title="Làm mới sơ đồ ghế"
            className="h-9 w-9 sm:h-10 sm:w-10 inline-flex items-center justify-center rounded-lg border border-slate-400/20 bg-[#0F1B33] text-[#CBD5E1] hover:bg-[#162647] hover:border-[#38BDF8]/45 hover:text-white transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#38BDF8]/50 disabled:opacity-55"
          >
            <RefreshCw className={`w-4 h-4 ${isRefreshing ? 'animate-spin text-[#38BDF8]' : ''}`} />
          </button>

          <button
            type="button"
            onClick={onOpenDevLab}
            aria-label="Mở Dev Lab"
            className="h-9 sm:h-10 px-3 inline-flex items-center gap-1.5 rounded-lg border border-slate-400/20 bg-[#0F1B33] text-xs font-medium text-[#E2E8F0] hover:bg-[#162647] hover:border-[#38BDF8]/45 hover:text-white transition-colors whitespace-nowrap shrink-0 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#38BDF8]/50"
          >
            <SlidersHorizontal className="w-3.5 h-3.5 text-[#38BDF8]" />
            <span>Dev Lab</span>
            {isDeprecated && (
              <span className="font-mono text-[10px] font-semibold text-amber-300 ml-0.5">
                {apiVersion}
              </span>
            )}
          </button>
        </div>
      </div>
    </header>
  );
}
