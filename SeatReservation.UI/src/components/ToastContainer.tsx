import {AlertCircle, AlertTriangle, CheckCircle2, Info, X} from 'lucide-react';
import type {ToastItem} from '../types/cinema';

interface ToastContainerProps {
  toasts: ToastItem[];
  onDismiss: (id: string) => void;
}

export function ToastContainer({toasts, onDismiss}: ToastContainerProps) {
  if (toasts.length === 0) return null;

  return (
    <div
      aria-live="assertive"
      className="fixed top-[72px] right-4 z-[60] flex flex-col gap-2 w-[calc(100vw-2rem)] max-w-sm pointer-events-none"
    >
      {toasts.map((toast) => {
        const tone =
          toast.variant === 'error'
            ? 'bg-[#0F1B33] border-rose-500/40 text-[#F8FAFC]'
            : toast.variant === 'warning'
              ? 'bg-[#0F1B33] border-amber-500/40 text-[#F8FAFC]'
              : toast.variant === 'success'
                ? 'bg-[#0F1B33] border-emerald-500/40 text-[#F8FAFC]'
                : 'bg-[#0F1B33] border-[#38BDF8]/35 text-[#F8FAFC]';

        const iconColor =
          toast.variant === 'error'
            ? 'text-rose-400'
            : toast.variant === 'warning'
              ? 'text-amber-400'
              : toast.variant === 'success'
                ? 'text-emerald-400'
                : 'text-[#38BDF8]';

        const Icon =
          toast.variant === 'error'
            ? AlertCircle
            : toast.variant === 'warning'
              ? AlertTriangle
              : toast.variant === 'success'
                ? CheckCircle2
                : Info;

        return (
          <div
            key={toast.id}
            role="alert"
            className={`pointer-events-auto rounded-xl border p-3.5 shadow-[0_14px_36px_rgba(2,6,23,0.75)] flex items-start gap-2.5 animate-modal-in ${tone}`}
          >
            <Icon className={`w-4 h-4 shrink-0 mt-0.5 ${iconColor}`} />
            <div className="min-w-0 flex-1">
              <div className="flex items-center gap-2">
                <p className="text-xs font-semibold text-[#F8FAFC] leading-snug">{toast.title}</p>
                {typeof toast.status === 'number' && toast.status > 0 && (
                  <span className="font-mono text-[10px] font-semibold text-[#94A3B8]">
                    HTTP {toast.status}
                  </span>
                )}
              </div>
              {toast.detail && (
                <p className="text-[11px] text-[#CBD5E1] mt-0.5 leading-relaxed">{toast.detail}</p>
              )}
            </div>
            <button
              type="button"
              onClick={() => onDismiss(toast.id)}
              aria-label="Đóng thông báo"
              className="w-6 h-6 rounded-md inline-flex items-center justify-center text-[#94A3B8] hover:text-white hover:bg-white/10 shrink-0"
            >
              <X className="w-3.5 h-3.5" />
            </button>
          </div>
        );
      })}
    </div>
  );
}
