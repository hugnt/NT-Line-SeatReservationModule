import {useCallback, useEffect, useMemo, useRef, useState} from 'react';
import {CheckoutPanel} from './components/CheckoutPanel';
import {DevLabDrawer} from './components/DevLabDrawer';
import {Header} from './components/Header';
import {SeatMap} from './components/SeatMap';
import {TicketModal} from './components/TicketModal';
import {ToastContainer} from './components/ToastContainer';
import {
  ApiProblemError,
  confirmPaymentByLink,
  fetchReservation,
  fetchSeatMap,
  fetchTicketByLink,
  generateUuid,
  getOrCreateGuestId,
  getSavedApiVersion,
  holdSeats,
  loadPersistedReservation,
  releaseReservationByLink,
  rotateGuestId,
  saveApiVersion,
  savePersistedReservation,
  subscribeApiLogs,
} from './services/api';
import type {
  ApiRequestLog,
  ApiVersion,
  ApiVersionInfo,
  ETicketResponse,
  NormalizedReservation,
  PaymentProvider,
  Seat,
  SeatLinks,
  SeatType,
  ToastItem,
} from './types/cinema';
import {
  computeRemainingSeconds,
  getHateoasLink,
  removeSeatFromSelection,
  toggleSeatSelection,
} from './utils/cinemaRules';

export default function App() {
  const [apiVersion, setApiVersion] = useState<ApiVersion>(() => getSavedApiVersion());
  const [guestId, setGuestId] = useState<string>(() => getOrCreateGuestId());
  const [versionInfo, setVersionInfo] = useState<ApiVersionInfo | null>(null);

  const [seatTypes, setSeatTypes] = useState<SeatType[]>([]);
  const [seats, setSeats] = useState<Seat[]>([]);
  const [seatLinks, setSeatLinks] = useState<SeatLinks>({});
  const [selectedSeatIds, setSelectedSeatIds] = useState<string[]>([]);
  const [reservation, setReservation] = useState<NormalizedReservation | null>(null);
  const [remainingSeconds, setRemainingSeconds] = useState<number>(0);

  const [paymentProvider, setPaymentProvider] = useState<PaymentProvider>('Momo');
  const [contactInfo, setContactInfo] = useState<string>('');
  const [ticket, setTicket] = useState<ETicketResponse | null>(null);

  const [isLoadingSeats, setIsLoadingSeats] = useState<boolean>(true);
  const [isHolding, setIsHolding] = useState<boolean>(false);
  const [isConfirming, setIsConfirming] = useState<boolean>(false);
  const [isReleasing, setIsReleasing] = useState<boolean>(false);
  const [isLoadingTicket, setIsLoadingTicket] = useState<boolean>(false);

  const [devLabOpen, setDevLabOpen] = useState<boolean>(false);
  const [mobileSheetOpen, setMobileSheetOpen] = useState<boolean>(false);
  const [requestLogs, setRequestLogs] = useState<ApiRequestLog[]>([]);
  const [toasts, setToasts] = useState<ToastItem[]>([]);

  const restoredOnceRef = useRef(false);

  const seatLookup = useMemo(() => new Map(seats.map((s) => [s.id, s])), [seats]);
  const myLockedSeatIds = useMemo(
    () => (reservation?.status === 'Locked' ? reservation.seats.map((s) => s.id) : []),
    [reservation],
  );

  const dismissToast = useCallback((id: string) => {
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  const pushToast = useCallback(
    (
      variant: ToastItem['variant'],
      title: string,
      detail?: string,
      status?: number,
    ) => {
      const id = generateUuid();
      setToasts((prev) => [{id, variant, title, detail, status}, ...prev].slice(0, 4));
      window.setTimeout(() => {
        setToasts((prev) => prev.filter((t) => t.id !== id));
      }, 4500);
    },
    [],
  );

  const handleApiError = useCallback(
    (err: unknown) => {
      if (err instanceof ApiProblemError) {
        const variant =
          err.problem.status === 429 || err.problem.status === 409 ? 'warning' : 'error';
        pushToast(
          variant,
          err.problem.title || 'Yêu cầu thất bại',
          err.problem.detail,
          err.problem.status,
        );
      } else {
        pushToast(
          'error',
          'Có lỗi xảy ra',
          err instanceof Error ? err.message : 'Vui lòng thử lại sau.',
        );
      }
    },
    [pushToast],
  );

  useEffect(() => {
    return subscribeApiLogs(setRequestLogs);
  }, []);

  const loadSeatMap = useCallback(
    async (versionOverride?: ApiVersion, guestOverride?: string) => {
      const ver = versionOverride ?? apiVersion;
      const gId = guestOverride ?? guestId;
      setIsLoadingSeats(true);
      try {
        const res = await fetchSeatMap(ver, gId);
        setSeatTypes(res.data.seatTypes);
        setSeats(res.data.seats);
        setSeatLinks(res.data.links);
        setVersionInfo(res.versionInfo);

        const availableSet = new Set(
          res.data.seats.filter((s) => s.status === 'Available').map((s) => s.id),
        );
        setSelectedSeatIds((prev) => prev.filter((id) => availableSet.has(id)));
        return res.data;
      } catch (err) {
        handleApiError(err);
        return null;
      } finally {
        setIsLoadingSeats(false);
      }
    },
    [apiVersion, guestId, handleApiError],
  );

  // Initial load + F5 reservation restoration via GET /api/{version}/reservations/{id}
  useEffect(() => {
    let cancelled = false;

    const bootstrap = async () => {
      const mapData = await loadSeatMap(apiVersion, guestId);
      if (cancelled || restoredOnceRef.current) return;
      restoredOnceRef.current = true;

      const persisted = loadPersistedReservation();
      if (!persisted) return;

      try {
        const mapLookup = mapData ? new Map(mapData.seats.map((s) => [s.id, s])) : undefined;
        const res = await fetchReservation(
          persisted.version,
          guestId,
          persisted.reservationId,
          mapLookup,
          mapData?.seatTypes,
        );
        if (cancelled) return;
        if (res.data.status === 'Locked' || res.data.status === 'Confirmed') {
          setReservation(res.data);
          setSelectedSeatIds([]);
          if (res.data.status === 'Locked') {
            setRemainingSeconds(computeRemainingSeconds(res.data.expiresAt));
          }
        } else {
          savePersistedReservation(null);
        }
      } catch {
        savePersistedReservation(null);
      }
    };

    bootstrap();
    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // Live 1-second countdown while reservation is Locked; auto-close and refresh on 00:00
  useEffect(() => {
    if (!reservation || reservation.status !== 'Locked') {
      setRemainingSeconds(0);
      return;
    }

    const syncTick = () => {
      const secs = computeRemainingSeconds(reservation.expiresAt);
      setRemainingSeconds(secs);
      if (secs <= 0) {
        setReservation(null);
        savePersistedReservation(null);
        setMobileSheetOpen(false);
        pushToast(
          'warning',
          'Hết thời gian giữ ghế',
          'Phiên giữ chỗ 5 phút đã hết hạn. Sơ đồ ghế đã được làm mới.',
        );
        void loadSeatMap();
      }
    };

    syncTick();
    const timer = window.setInterval(syncTick, 1000);
    return () => window.clearInterval(timer);
  }, [reservation, loadSeatMap, pushToast]);

  const handleSeatClick = useCallback(
    (seat: Seat) => {
      if (reservation) return;
      const result = toggleSeatSelection(selectedSeatIds, seat, seats, apiVersion);
      setSelectedSeatIds(result.nextSelected);
      if (result.warning) {
        pushToast('warning', result.warning.title, result.warning.detail);
      }
    },
    [reservation, selectedSeatIds, seats, apiVersion, pushToast],
  );

  const handleRemoveSeat = useCallback((seatId: string) => {
    setSelectedSeatIds((prev) => removeSeatFromSelection(prev, seatId));
  }, []);

  const handleHoldSeats = useCallback(async () => {
    if (selectedSeatIds.length === 0) return;
    setIsHolding(true);
    try {
      const holdLink = getHateoasLink(seatLinks, 'hold-seats');
      const res = await holdSeats({
        version: apiVersion,
        guestId,
        seatIds: selectedSeatIds,
        holdLink,
        seatLookup,
        seatTypes,
      });
      setReservation(res.data);
      setRemainingSeconds(computeRemainingSeconds(res.data.expiresAt));
      setSelectedSeatIds([]);
      savePersistedReservation({
        reservationId: res.data.reservationId,
        version: apiVersion,
      });
      setVersionInfo(res.versionInfo);
      await loadSeatMap();
    } catch (err) {
      handleApiError(err);
      await loadSeatMap();
    } finally {
      setIsHolding(false);
    }
  }, [
    selectedSeatIds,
    seatLinks,
    apiVersion,
    guestId,
    seatLookup,
    seatTypes,
    loadSeatMap,
    handleApiError,
  ]);

  const handleConfirmPayment = useCallback(async () => {
    const confirmLink = getHateoasLink(reservation?._links, 'confirm-payment');
    if (!reservation || !confirmLink) return;

    setIsConfirming(true);
    try {
      const res = await confirmPaymentByLink({
        link: confirmLink,
        version: reservation.version,
        guestId,
        payload:
          reservation.version === 'v2'
            ? {paymentProvider, contactInfo: contactInfo.trim() || undefined}
            : undefined,
        seatLookup,
        seatTypes,
      });
      setReservation(res.data);
      savePersistedReservation({
        reservationId: res.data.reservationId,
        version: reservation.version,
      });
      pushToast(
        'success',
        'Thanh toán thành công',
        `Hóa đơn ${res.data.invoiceNumber} đã được xác nhận.`,
      );
      await loadSeatMap();
    } catch (err) {
      handleApiError(err);
      if (
        err instanceof ApiProblemError &&
        (err.problem.status === 404 || err.problem.status === 409)
      ) {
        await loadSeatMap();
      }
    } finally {
      setIsConfirming(false);
    }
  }, [
    reservation,
    guestId,
    paymentProvider,
    contactInfo,
    seatLookup,
    seatTypes,
    pushToast,
    loadSeatMap,
    handleApiError,
  ]);

  const handleReleaseReservation = useCallback(async () => {
    const releaseLink = getHateoasLink(reservation?._links, 'release-seat');
    if (!reservation || !releaseLink) return;

    setIsReleasing(true);
    try {
      await releaseReservationByLink(releaseLink, guestId);
      setReservation(null);
      savePersistedReservation(null);
      setMobileSheetOpen(false);
      pushToast('info', 'Đã hủy giữ ghế', 'Các ghế đã được trả lại trạng thái trống.');
      await loadSeatMap();
    } catch (err) {
      handleApiError(err);
      await loadSeatMap();
    } finally {
      setIsReleasing(false);
    }
  }, [reservation, guestId, pushToast, loadSeatMap, handleApiError]);

  const handleDownloadTicket = useCallback(async () => {
    const ticketLink = getHateoasLink(reservation?._links, 'download-eticket');
    if (!reservation || !ticketLink) return;

    setIsLoadingTicket(true);
    try {
      const res = await fetchTicketByLink(ticketLink, guestId);
      setTicket(res.data);
    } catch (err) {
      handleApiError(err);
    } finally {
      setIsLoadingTicket(false);
    }
  }, [reservation, guestId, handleApiError]);

  const handleStartNewBooking = useCallback(() => {
    setReservation(null);
    setSelectedSeatIds([]);
    setContactInfo('');
    setTicket(null);
    setMobileSheetOpen(false);
    savePersistedReservation(null);
  }, []);

  const handleSwitchVersion = useCallback(
    async (nextVersion: ApiVersion) => {
      if (nextVersion === apiVersion) return;
      setApiVersion(nextVersion);
      saveApiVersion(nextVersion);
      setSelectedSeatIds([]);
      pushToast(
        'info',
        `Đã chuyển sang API ${nextVersion}`,
        nextVersion === 'v1'
          ? 'v1 (Deprecated): chỉ chọn 1 ghế đơn A–H, thanh toán Tiền mặt.'
          : 'v2 (Current): chọn tối đa 8 ghế, hỗ trợ Sweetbox & đa kênh thanh toán.',
      );
      await loadSeatMap(nextVersion, guestId);
    },
    [apiVersion, guestId, loadSeatMap, pushToast],
  );

  const handleRotateGuestId = useCallback(async () => {
    const nextGuest = rotateGuestId();
    setGuestId(nextGuest);
    setReservation(null);
    setSelectedSeatIds([]);
    setTicket(null);
    savePersistedReservation(null);
    pushToast(
      'info',
      'Đã đổi phiên khách mới',
      `X-Guest-Id mới: ${nextGuest.slice(0, 12)}…`,
    );
    await loadSeatMap(apiVersion, nextGuest);
  }, [apiVersion, loadSeatMap, pushToast]);

  const handleAfterChaosMutation = useCallback(
    async (updatedReservation?: NormalizedReservation | null) => {
      if (updatedReservation) {
        setReservation(updatedReservation);
        savePersistedReservation({
          reservationId: updatedReservation.reservationId,
          version: updatedReservation.version,
        });
      }
      await loadSeatMap();
    },
    [loadSeatMap],
  );

  return (
    <div className="min-h-screen galaxy-backdrop text-[#F1F5F9] flex flex-col">
      <Header
        apiVersion={apiVersion}
        versionInfo={versionInfo}
        isRefreshing={isLoadingSeats}
        onRefresh={() => void loadSeatMap()}
        onOpenDevLab={() => setDevLabOpen(true)}
      />

      <main className="flex-1 w-full max-w-6xl mx-auto px-4 lg:px-6 pt-5 pb-24 lg:pb-10">
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 lg:gap-6 items-start">
          {/* Left 66% (8/12): Auditorium Seat Map & Legend */}
          <div className="lg:col-span-8">
            <SeatMap
              seats={seats}
              seatTypes={seatTypes}
              selectedSeatIds={selectedSeatIds}
              myLockedSeatIds={myLockedSeatIds}
              apiVersion={apiVersion}
              isLoading={isLoadingSeats}
              isInteractionLocked={Boolean(reservation)}
              onSeatClick={handleSeatClick}
            />
          </div>

          {/* Right 34% (4/12): Sticky Checkout & Payment Panel (Desktop) + Mobile Bottom Bar/Sheet */}
          <div className="lg:col-span-4">
            <CheckoutPanel
              apiVersion={apiVersion}
              seats={seats}
              seatTypes={seatTypes}
              seatLinks={seatLinks}
              selectedSeatIds={selectedSeatIds}
              reservation={reservation}
              remainingSeconds={remainingSeconds}
              paymentProvider={paymentProvider}
              contactInfo={contactInfo}
              isHolding={isHolding}
              isConfirming={isConfirming}
              isReleasing={isReleasing}
              isLoadingTicket={isLoadingTicket}
              mobileSheetOpen={mobileSheetOpen}
              onSetMobileSheetOpen={setMobileSheetOpen}
              onRemoveSeat={handleRemoveSeat}
              onPaymentProviderChange={setPaymentProvider}
              onContactInfoChange={setContactInfo}
              onHoldSeats={() => void handleHoldSeats()}
              onConfirmPayment={() => void handleConfirmPayment()}
              onReleaseReservation={() => void handleReleaseReservation()}
              onDownloadTicket={() => void handleDownloadTicket()}
              onStartNewBooking={handleStartNewBooking}
            />
          </div>
        </div>
      </main>

      <TicketModal ticket={ticket} onClose={() => setTicket(null)} />

      <DevLabDrawer
        isOpen={devLabOpen}
        onClose={() => setDevLabOpen(false)}
        apiVersion={apiVersion}
        versionInfo={versionInfo}
        guestId={guestId}
        seats={seats}
        seatLinks={seatLinks}
        reservation={reservation}
        paymentProvider={paymentProvider}
        contactInfo={contactInfo}
        requestLogs={requestLogs}
        onSwitchVersion={(ver) => void handleSwitchVersion(ver)}
        onRotateGuestId={() => void handleRotateGuestId()}
        onAfterChaosMutation={handleAfterChaosMutation}
        onNotify={(variant, title, detail) => pushToast(variant, title, detail)}
      />

      <ToastContainer toasts={toasts} onDismiss={dismissToast} />
    </div>
  );
}
