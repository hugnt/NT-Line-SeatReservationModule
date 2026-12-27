import {
  Activity,
  Database,
  Flame,
  Loader2,
  RefreshCw,
  Repeat,
  ShieldAlert,
  UserRoundPlus,
  X,
} from 'lucide-react';
import {useEffect, useState} from 'react';
import {
  type CacheTestOutcome,
  type ConflictTestOutcome,
  type IdempotencyTestOutcome,
  type RateLimitTestOutcome,
  runConcurrentConflictTest,
  runIdempotencyReplayTest,
  runRateLimitBurstTest,
  runRedisCacheTest,
} from '../services/api';
import type {
  ApiRequestLog,
  ApiVersion,
  ApiVersionInfo,
  NormalizedReservation,
  PaymentProvider,
  Seat,
  SeatLinks,
} from '../types/cinema';
import {getHateoasLink, isVersionDeprecated} from '../utils/cinemaRules';

interface DevLabDrawerProps {
  isOpen: boolean;
  onClose: () => void;
  apiVersion: ApiVersion;
  versionInfo: ApiVersionInfo | null;
  guestId: string;
  seats: Seat[];
  seatLinks: SeatLinks;
  reservation: NormalizedReservation | null;
  paymentProvider: PaymentProvider;
  contactInfo: string;
  requestLogs: ApiRequestLog[];
  onSwitchVersion: (version: ApiVersion) => void;
  onRotateGuestId: () => void;
  onAfterChaosMutation: (updatedReservation?: NormalizedReservation | null) => Promise<void>;
  onNotify: (variant: 'error' | 'warning' | 'success' | 'info', title: string, detail?: string) => void;
}

export function DevLabDrawer({
  isOpen,
  onClose,
  apiVersion,
  versionInfo,
  guestId,
  seats,
  seatLinks,
  reservation,
  paymentProvider,
  contactInfo,
  requestLogs,
  onSwitchVersion,
  onRotateGuestId,
  onAfterChaosMutation,
  onNotify,
}: DevLabDrawerProps) {
  const [runningScenario, setRunningScenario] = useState<string | null>(null);
  const [conflictOutcome, setConflictOutcome] = useState<ConflictTestOutcome | null>(null);
  const [idempotencyOutcome, setIdempotencyOutcome] = useState<IdempotencyTestOutcome | null>(null);
  const [rateLimitOutcome, setRateLimitOutcome] = useState<RateLimitTestOutcome | null>(null);
  const [cacheOutcome, setCacheOutcome] = useState<CacheTestOutcome | null>(null);

  useEffect(() => {
    if (!isOpen) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [isOpen, onClose]);

  if (!isOpen) return null;

  const holdLink = getHateoasLink(seatLinks, 'hold-seats');
  const availableVersions = versionInfo?.supportedVersions ?? (['v1', 'v2'] as ApiVersion[]);
  const currentVersionDeprecated = isVersionDeprecated(apiVersion, versionInfo);
  const sunsetHeader = versionInfo?.sunset ?? null;
  const activeHateoasLinks = reservation?._links ?? (Object.keys(seatLinks).length > 0 ? seatLinks : null);

  const findAvailableSingleSeat = (): string | null => {
    const candidate = seats.find((s) => s.status === 'Available' && s.tier !== 'Sweetbox');
    return candidate?.id ?? null;
  };

  const handleRunConflictTest = async () => {
    const targetSeat = findAvailableSingleSeat();
    if (!targetSeat) {
      onNotify('warning', 'Không còn ghế trống A–H', 'Tất cả ghế đơn hiện đã được giữ hoặc bán.');
      return;
    }
    setRunningScenario('conflict');
    setConflictOutcome(null);
    try {
      const outcome = await runConcurrentConflictTest(apiVersion, targetSeat, holdLink);
      setConflictOutcome(outcome);
      await onAfterChaosMutation();
    } finally {
      setRunningScenario(null);
    }
  };

  const handleRunIdempotencyTest = async () => {
    const confirmLink = getHateoasLink(reservation?._links, 'confirm-payment');
    if (!reservation || reservation.status !== 'Locked' || !confirmLink) {
      onNotify(
        'warning',
        'Cần có đơn đang giữ chỗ (Locked)',
        'Hãy chọn ghế và bấm "Giữ ghế & Thanh toán" trước khi chạy test Idempotency.',
      );
      return;
    }
    setRunningScenario('idempotency');
    setIdempotencyOutcome(null);
    try {
      const outcome = await runIdempotencyReplayTest(
        confirmLink,
        reservation.version,
        guestId,
        paymentProvider,
        contactInfo,
      );
      setIdempotencyOutcome(outcome);
      await onAfterChaosMutation(outcome.finalReservation);
    } catch (err) {
      onNotify('error', 'Test Idempotency thất bại', err instanceof Error ? err.message : undefined);
    } finally {
      setRunningScenario(null);
    }
  };

  const handleRunRateLimitTest = async () => {
    const seatId = findAvailableSingleSeat() ?? 'A1';
    setRunningScenario('ratelimit');
    setRateLimitOutcome(null);
    try {
      const outcome = await runRateLimitBurstTest(apiVersion, seatId, holdLink);
      setRateLimitOutcome(outcome);
      await onAfterChaosMutation();
    } finally {
      setRunningScenario(null);
    }
  };

  const handleRunCacheTest = async () => {
    setRunningScenario('cache');
    setCacheOutcome(null);
    try {
      const outcome = await runRedisCacheTest(apiVersion, guestId);
      setCacheOutcome(outcome);
    } finally {
      setRunningScenario(null);
    }
  };

  const statusColor = (status: number) => {
    if (status >= 200 && status < 300) {
      return 'text-emerald-300 bg-emerald-950/60 border-emerald-500/35';
    }
    if (status === 409) {
      return 'text-amber-300 bg-amber-950/60 border-amber-500/35';
    }
    if (status === 429) {
      return 'text-rose-300 bg-rose-950/60 border-rose-500/35';
    }
    return 'text-slate-300 bg-slate-900 border-slate-700';
  };

  return (
    <div
      className="fixed inset-0 z-50 flex justify-end bg-[#020617]/70 backdrop-blur-xs"
      role="dialog"
      aria-modal="true"
      aria-labelledby="dev-lab-title"
    >
      <div
        aria-hidden="true"
        onClick={onClose}
        className="flex-1"
      />

      <div className="relative w-full max-w-md bg-[#0A1224] border-l border-slate-400/15 shadow-[-16px_0_48px_rgba(2,6,23,0.85)] flex flex-col h-full animate-drawer-right">
        {/* Drawer Header */}
        <div className="px-5 py-4 border-b border-slate-400/15 flex items-center justify-between gap-3 shrink-0 bg-[#080F20]">
          <div>
            <h2 id="dev-lab-title" className="text-sm font-bold text-[#F8FAFC]">
              Dev / Aspire Lab
            </h2>
            <p className="text-[11px] text-[#94A3B8] mt-0.5">
              Kiểm thử phiên bản API, tranh chấp đồng thời & HATEOAS
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Đóng ngăn kéo Dev Lab"
            className="w-8 h-8 rounded-lg inline-flex items-center justify-center text-[#94A3B8] hover:text-white hover:bg-white/10 transition-colors"
          >
            <X className="w-4 h-4" />
          </button>
        </div>

        {/* Scrollable Content */}
        <div className="flex-1 overflow-y-auto p-5 space-y-6">
          {/* 1. Test Configuration */}
          <section className="space-y-3.5">
            <h3 className="text-xs font-bold text-[#F1F5F9]">1. Cấu hình Test</h3>

            {/* API Version Switch */}
            <div className="rounded-xl bg-[#070E1F] border border-slate-400/15 p-3.5 space-y-2.5">
              <div className="flex items-center justify-between gap-2">
                <span className="text-xs font-medium text-[#CBD5E1]">API Version</span>
                {currentVersionDeprecated && (
                  <span className="font-mono text-[10px] font-semibold px-1.5 py-0.5 rounded bg-amber-950/70 text-amber-300 border border-amber-500/35">
                    Deprecated
                  </span>
                )}
              </div>

              <div className="grid grid-cols-2 gap-1.5 p-1 rounded-lg bg-[#0D1830] border border-slate-400/10">
                {availableVersions.map((ver) => {
                  const verDeprecated = isVersionDeprecated(ver, versionInfo);
                  const isActive = apiVersion === ver;
                  return (
                    <button
                      key={ver}
                      type="button"
                      onClick={() => onSwitchVersion(ver)}
                      className={`h-8 rounded-md text-xs font-semibold transition-colors ${
                        isActive
                          ? verDeprecated
                            ? 'bg-[#172B52] text-white border border-[#38BDF8]/35'
                            : 'bg-[#0EA5E9] text-white'
                          : 'text-[#94A3B8] hover:text-white'
                      }`}
                    >
                      {ver} ({verDeprecated ? 'Deprecated' : 'Current'})
                    </button>
                  );
                })}
              </div>

              {currentVersionDeprecated && (
                <div className="text-[11px] text-amber-200 bg-amber-950/45 border border-amber-500/30 rounded-lg px-2.5 py-2 space-y-0.5">
                  <p className="font-medium">Đang sử dụng API {apiVersion} (chỉ 1 ghế A–H, thanh toán Cash)</p>
                  {sunsetHeader && (
                    <p className="font-mono text-[10px] text-amber-300/90">
                      Sunset: {sunsetHeader}
                    </p>
                  )}
                </div>
              )}
            </div>

            {/* Guest Session (X-Guest-Id) */}
            <div className="rounded-xl bg-[#070E1F] border border-slate-400/15 p-3.5 space-y-2.5">
              <div className="flex items-center justify-between gap-2">
                <span className="text-xs font-medium text-[#CBD5E1]">
                  Guest Session (<code className="font-mono text-[11px] text-[#7DD3FC]">X-Guest-Id</code>)
                </span>
                <button
                  type="button"
                  onClick={onRotateGuestId}
                  className="h-7 px-2.5 rounded-md bg-[#11203F] border border-slate-400/20 hover:border-[#38BDF8]/45 text-[11px] font-semibold text-[#E2E8F0] inline-flex items-center gap-1.5 transition-colors whitespace-nowrap"
                >
                  <UserRoundPlus className="w-3 h-3 text-[#38BDF8]" />
                  <span>Đổi khách mới</span>
                </button>
              </div>
              <p
                className="font-mono text-[11px] text-[#E2E8F0] bg-[#0B152B] border border-slate-400/15 rounded-lg px-2.5 py-1.5 break-all select-all"
                data-testid="guest-id-value"
              >
                {guestId}
              </p>
            </div>
          </section>

          {/* 2. Automated Chaos & Load Modes */}
          <section className="space-y-3">
            <h3 className="text-xs font-bold text-[#F1F5F9]">
              2. Kịch bản Test tự động (Chaos & Load)
            </h3>

            {/* Scenario A: 409 Conflict Race */}
            <div className="rounded-xl border border-slate-400/15 bg-[#0D172E] p-3.5 space-y-2.5">
              <div>
                <p className="text-xs font-semibold text-[#F8FAFC] flex items-center gap-1.5">
                  <ShieldAlert className="w-3.5 h-3.5 text-amber-400" />
                  <span>Tranh ghế đồng thời (Test 409 Conflict)</span>
                </p>
                <p className="text-[11px] text-[#94A3B8] mt-0.5">
                  Bắn đồng thời 2 POST giữ cùng 1 ghế trống bằng 2 X-Guest-Id khác nhau.
                </p>
              </div>
              <button
                type="button"
                onClick={handleRunConflictTest}
                disabled={runningScenario !== null}
                className="w-full h-9 px-3 rounded-lg bg-[#16284D] hover:bg-[#1E3668] border border-sky-400/25 text-[#F1F5F9] text-xs font-medium inline-flex items-center justify-center gap-1.5 disabled:opacity-50 transition-colors"
              >
                {runningScenario === 'conflict' && <Loader2 className="w-3.5 h-3.5 animate-spin text-[#38BDF8]" />}
                <span>Chạy Test 409 Conflict</span>
              </button>

              {conflictOutcome && (
                <div
                  className="rounded-lg bg-[#070E1F] border border-slate-400/15 p-2.5 space-y-1.5 text-[11px]"
                  data-testid="conflict-test-result"
                >
                  <p className="font-medium text-[#CBD5E1]">
                    Ghế mục tiêu:{' '}
                    <span className="font-mono font-bold text-[#7DD3FC]">
                      {conflictOutcome.targetSeatId}
                    </span>
                  </p>
                  {conflictOutcome.results.map((r) => (
                    <div
                      key={r.guestId}
                      className="flex items-center justify-between gap-2 bg-[#0C162C] border border-slate-400/10 rounded-md px-2 py-1.5"
                    >
                      <div className="min-w-0">
                        <span className="font-semibold text-[#F1F5F9]">{r.guestLabel}</span>
                        <p className="text-[10px] text-[#94A3B8] truncate">{r.message}</p>
                      </div>
                      <span
                        className={`shrink-0 font-mono tabular-nums text-[10px] font-bold px-1.5 py-0.5 rounded border ${statusColor(r.status)}`}
                      >
                        {r.status} · {r.latencyMs}ms
                      </span>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Scenario B: Idempotency Replay */}
            <div className="rounded-xl border border-slate-400/15 bg-[#0D172E] p-3.5 space-y-2.5">
              <div>
                <p className="text-xs font-semibold text-[#F8FAFC] flex items-center gap-1.5">
                  <Repeat className="w-3.5 h-3.5 text-emerald-400" />
                  <span>Gửi đúp thanh toán (Test Idempotency)</span>
                </p>
                <p className="text-[11px] text-[#94A3B8] mt-0.5">
                  Bắn 3 lần POST /confirm cùng 1 Idempotency-Key khi có đơn Locked.
                </p>
              </div>
              <button
                type="button"
                onClick={handleRunIdempotencyTest}
                disabled={runningScenario !== null}
                className="w-full h-9 px-3 rounded-lg bg-[#16284D] hover:bg-[#1E3668] border border-sky-400/25 text-[#F1F5F9] text-xs font-medium inline-flex items-center justify-center gap-1.5 disabled:opacity-50 transition-colors"
              >
                {runningScenario === 'idempotency' && (
                  <Loader2 className="w-3.5 h-3.5 animate-spin text-[#38BDF8]" />
                )}
                <span>Chạy Test Idempotency (3x)</span>
              </button>

              {idempotencyOutcome && (
                <div
                  className="rounded-lg bg-[#070E1F] border border-slate-400/15 p-2.5 space-y-1.5 text-[11px]"
                  data-testid="idempotency-test-result"
                >
                  <p className="font-mono text-[10px] text-[#94A3B8] truncate">
                    Key: {idempotencyOutcome.idempotencyKey}
                  </p>
                  {idempotencyOutcome.attempts.map((a) => (
                    <div
                      key={a.attempt}
                      className="flex items-center justify-between gap-2 bg-[#0C162C] border border-slate-400/10 rounded-md px-2 py-1.5"
                    >
                      <div className="min-w-0">
                        <span className="font-mono font-semibold text-[#F1F5F9]">
                          #{a.attempt} · {a.invoiceNumber}
                        </span>
                        {a.replayed && (
                          <span className="ml-1.5 font-mono text-[10px] font-semibold px-1.5 py-0.5 rounded bg-sky-950/75 text-[#7DD3FC] border border-sky-400/35">
                            X-Idempotency-Replay: true
                          </span>
                        )}
                      </div>
                      <span
                        className={`shrink-0 font-mono tabular-nums text-[10px] font-bold px-1.5 py-0.5 rounded border ${statusColor(a.status)}`}
                      >
                        {a.status} OK
                      </span>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Scenario C: Rate Limit 429 */}
            <div className="rounded-xl border border-slate-400/15 bg-[#0D172E] p-3.5 space-y-2.5">
              <div>
                <p className="text-xs font-semibold text-[#F8FAFC] flex items-center gap-1.5">
                  <Flame className="w-3.5 h-3.5 text-rose-400" />
                  <span>Spam giữ ghế (Test Rate Limit 429)</span>
                </p>
                <p className="text-[11px] text-[#94A3B8] mt-0.5">
                  Bắn 8 request POST /reservations liên tiếp để kiểm tra giới hạn tốc độ.
                </p>
              </div>
              <button
                type="button"
                onClick={handleRunRateLimitTest}
                disabled={runningScenario !== null}
                className="w-full h-9 px-3 rounded-lg bg-[#16284D] hover:bg-[#1E3668] border border-sky-400/25 text-[#F1F5F9] text-xs font-medium inline-flex items-center justify-center gap-1.5 disabled:opacity-50 transition-colors"
              >
                {runningScenario === 'ratelimit' && <Loader2 className="w-3.5 h-3.5 animate-spin text-[#38BDF8]" />}
                <span>Chạy Test Rate Limit (8x)</span>
              </button>

              {rateLimitOutcome && (
                <div
                  className="rounded-lg bg-[#070E1F] border border-slate-400/15 p-2.5 space-y-2 text-[11px]"
                  data-testid="ratelimit-test-result"
                >
                  <div className="grid grid-cols-4 gap-1.5">
                    {rateLimitOutcome.attempts.map((a) => (
                      <div
                        key={a.attempt}
                        className={`rounded-md border px-1.5 py-1 text-center font-mono tabular-nums ${statusColor(a.status)}`}
                      >
                        <div className="text-[10px] opacity-75">#{a.attempt}</div>
                        <div className="text-[11px] font-bold">{a.status}</div>
                      </div>
                    ))}
                  </div>
                  <p className="text-[10px] text-[#94A3B8]">
                    Số request bị chặn 429:{' '}
                    <span className="font-mono font-bold text-rose-300">
                      {rateLimitOutcome.attempts.filter((a) => a.status === 429).length}/8
                    </span>
                  </p>
                </div>
              )}
            </div>

            {/* Scenario D: Redis Cache Test */}
            <div className="rounded-xl border border-slate-400/15 bg-[#0D172E] p-3.5 space-y-2.5">
              <div>
                <p className="text-xs font-semibold text-[#F8FAFC] flex items-center gap-1.5">
                  <Database className="w-3.5 h-3.5 text-[#38BDF8]" />
                  <span>Test Redis Cache (GET /seats)</span>
                </p>
                <p className="text-[11px] text-[#94A3B8] mt-0.5">
                  Gọi 2 lần liên tiếp và so sánh độ trễ phản hồi (ms).
                </p>
              </div>
              <button
                type="button"
                onClick={handleRunCacheTest}
                disabled={runningScenario !== null}
                className="w-full h-9 px-3 rounded-lg bg-[#16284D] hover:bg-[#1E3668] border border-sky-400/25 text-[#F1F5F9] text-xs font-medium inline-flex items-center justify-center gap-1.5 disabled:opacity-50 transition-colors"
              >
                {runningScenario === 'cache' ? (
                  <Loader2 className="w-3.5 h-3.5 animate-spin text-[#38BDF8]" />
                ) : (
                  <RefreshCw className="w-3.5 h-3.5 text-[#38BDF8]" />
                )}
                <span>Đo thời gian phản hồi Cache</span>
              </button>

              {cacheOutcome && (
                <div
                  className="grid grid-cols-2 gap-2 text-[11px]"
                  data-testid="cache-test-result"
                >
                  <div className="rounded-lg bg-[#070E1F] border border-slate-400/15 p-2.5">
                    <span className="text-[#94A3B8] block">Lần 1 ({cacheOutcome.firstCall.cacheHeader})</span>
                    <span className="font-mono tabular-nums text-sm font-bold text-[#F8FAFC]">
                      {cacheOutcome.firstCall.latencyMs} ms
                    </span>
                  </div>
                  <div className="rounded-lg bg-[#070E1F] border border-slate-400/15 p-2.5">
                    <span className="text-[#94A3B8] block">Lần 2 ({cacheOutcome.secondCall.cacheHeader})</span>
                    <span className="font-mono tabular-nums text-sm font-bold text-emerald-400">
                      {cacheOutcome.secondCall.latencyMs} ms
                    </span>
                  </div>
                </div>
              )}
            </div>
          </section>

          {/* 3. Live API & HATEOAS Inspector */}
          <section className="space-y-3">
            <h3 className="text-xs font-bold text-[#F1F5F9] flex items-center gap-1.5">
              <Activity className="w-3.5 h-3.5 text-[#38BDF8]" />
              <span>3. Live API & HATEOAS Inspector</span>
            </h3>

            {/* Last 5 Requests */}
            <div className="space-y-1.5">
              <p className="text-[11px] font-medium text-[#94A3B8]">5 request gần nhất</p>
              {requestLogs.length === 0 ? (
                <p className="text-[11px] text-[#64748B] italic">Chưa có request nào.</p>
              ) : (
                <div className="space-y-1.5" data-testid="api-log-list">
                  {requestLogs.map((log) => {
                    const specialHeaderPairs = Object.entries(log.headers);
                    return (
                      <div
                        key={log.id}
                        className="rounded-lg bg-[#070E1F] border border-slate-400/15 p-2.5 text-[11px] space-y-1"
                      >
                        <div className="flex items-center justify-between gap-2">
                          <div className="min-w-0 flex items-center gap-1.5">
                            <span className="font-mono font-bold text-[#7DD3FC] shrink-0">
                              {log.method}
                            </span>
                            <span className="font-mono text-[#CBD5E1] truncate">{log.url}</span>
                          </div>
                          <span
                            className={`shrink-0 font-mono tabular-nums text-[10px] font-bold px-1.5 py-0.5 rounded border ${statusColor(log.status)}`}
                          >
                            {log.status} · {log.latencyMs}ms
                          </span>
                        </div>
                        {specialHeaderPairs.length > 0 && (
                          <div className="flex flex-wrap gap-1 pt-0.5">
                            {specialHeaderPairs.map(([k, v]) => (
                              <span
                                key={k}
                                className="font-mono text-[10px] text-[#94A3B8] bg-[#0D172E] border border-slate-400/15 rounded px-1.5 py-0.5"
                              >
                                {k}: {v}
                              </span>
                            ))}
                          </div>
                        )}
                      </div>
                    );
                  })}
                </div>
              )}
            </div>

            {/* HATEOAS _links JSON Viewer */}
            <div className="space-y-1.5">
              <p className="text-[11px] font-medium text-[#94A3B8]">
                HATEOAS <code className="font-mono text-[#7DD3FC]">_links</code> hiện tại
              </p>
              <pre
                className="rounded-xl bg-[#050A15] border border-slate-400/15 text-[#BAE6FD] p-3 font-mono text-[11px] leading-relaxed overflow-x-auto"
                data-testid="hateoas-links-json"
              >
                {activeHateoasLinks
                  ? JSON.stringify(activeHateoasLinks, null, 2)
                  : '// Chưa có dữ liệu _links'}
              </pre>
            </div>
          </section>
        </div>
      </div>
    </div>
  );
}
