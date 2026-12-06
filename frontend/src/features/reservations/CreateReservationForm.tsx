import { CalendarPlus, CheckCircle2 } from 'lucide-react';
import { useEffect, useState, type FormEvent } from 'react';
import { DurationSelector } from '../../components/ui/DurationSelector';
import { ErrorAlert } from '../../components/ui/ErrorAlert';
import {
  formatDateTimeRange,
  getMaxReservationDateInputValue,
  getNextHalfHourSlot,
  HALF_HOUR_SLOTS,
  localDateTimeToUtcIso,
  MAX_RESERVATION_ADVANCE_DAYS,
  toLocalDateInputValue,
  utcIsoToLocalDateAndTime,
} from '../../lib/dateTime';
import { useChargers, useCreateReservation } from './hooks';
import type { GeoLocation, Reservation, ReservationFormDraft } from './types';

interface CreateReservationFormProps {
  userLocation: GeoLocation | null;
  draft: ReservationFormDraft | null;
  draftVersion: number;
  onChargerChange: (chargerId: string) => void;
  onCreated?: (reservation: Reservation) => void;
}

export function CreateReservationForm({
  userLocation,
  draft,
  draftVersion,
  onChargerChange,
  onCreated,
}: CreateReservationFormProps) {
  const chargersQuery = useChargers(userLocation);
  const createMutation = useCreateReservation();

  const initialSlot = getNextHalfHourSlot();
  const [chargerId, setChargerId] = useState(draft?.chargerId ?? '');
  const [date, setDate] = useState(initialSlot.date);
  const [time, setTime] = useState(initialSlot.time);
  const [durationHours, setDurationHours] = useState(draft?.durationHours ?? 2);
  const [clientError, setClientError] = useState<string | null>(null);
  const [createdReservation, setCreatedReservation] = useState<Reservation | null>(null);

  // Sync default charger once chargers load.
  useEffect(() => {
    if (!chargerId && chargersQuery.data && chargersQuery.data.length > 0) {
      const firstId = chargersQuery.data[0].id;
      setChargerId(firstId);
      onChargerChange(firstId);
    }
  }, [chargerId, chargersQuery.data, onChargerChange]);

  // Apply external draft updates (from map, optimal window, recommendation, or calendar click).
  useEffect(() => {
    if (!draft || draftVersion === 0) return;

    if (draft.chargerId) {
      setChargerId(draft.chargerId);
    }
    if (draft.startUtc) {
      const local = utcIsoToLocalDateAndTime(draft.startUtc);
      setDate(local.date);
      setTime(local.time);
    }
    if (draft.durationHours) {
      setDurationHours(draft.durationHours);
    }
    setClientError(null);
    setCreatedReservation(null);
    createMutation.reset();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [draftVersion]);

  const now = new Date();
  const minDate = toLocalDateInputValue(now);
  const maxDate = getMaxReservationDateInputValue(now);

  const isSlotInPast = (dateStr: string, slotTime: string): boolean => {
    if (dateStr !== minDate) return false;
    return new Date(localDateTimeToUtcIso(dateStr, slotTime)).getTime() < now.getTime();
  };

  const previewStartUtc = date && time ? localDateTimeToUtcIso(date, time) : null;
  const previewEndUtc = previewStartUtc
    ? new Date(new Date(previewStartUtc).getTime() + durationHours * 3_600_000).toISOString()
    : null;

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault();
    setClientError(null);
    setCreatedReservation(null);

    if (!chargerId) {
      setClientError('Wybierz ładowarkę z listy.');
      return;
    }

    if (!date || !time) {
      setClientError('Wybierz datę i godzinę rozpoczęcia.');
      return;
    }

    const startUtc = localDateTimeToUtcIso(date, time);
    const startMs = new Date(startUtc).getTime();
    const nowMs = Date.now();

    if (startMs < nowMs) {
      setClientError('Rezerwacja nie może zaczynać się w przeszłości.');
      return;
    }

    if (startMs > nowMs + MAX_RESERVATION_ADVANCE_DAYS * 24 * 3_600_000) {
      setClientError(
        `Rezerwacja może być utworzona maksymalnie na ${MAX_RESERVATION_ADVANCE_DAYS} dni do przodu.`,
      );
      return;
    }

    createMutation.mutate(
      { chargerId, startUtc, durationHours },
      {
        onSuccess: (created) => {
          setCreatedReservation(created);
          onCreated?.(created);
        },
      },
    );
  };

  return (
    <form
      onSubmit={handleSubmit}
      className="flex h-full flex-col justify-between border border-slate-300 bg-white p-4"
      noValidate
    >
      <div className="space-y-4">
        <div className="flex items-center gap-2 border-b border-slate-200 pb-2">
          <CalendarPlus className="h-4 w-4 text-blue-700" />
          <h3 className="text-sm font-bold tracking-wide text-slate-900 uppercase">
            Nowa rezerwacja
          </h3>
        </div>

        {/* Charger select */}
        <div>
          <label
            htmlFor="reservation-charger"
            className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-600 uppercase"
          >
            Ładowarka
          </label>
          <select
            id="reservation-charger"
            value={chargerId}
            onChange={(e) => {
              setChargerId(e.target.value);
              onChargerChange(e.target.value);
              setCreatedReservation(null);
              createMutation.reset();
            }}
            disabled={chargersQuery.isPending}
            className="w-full border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-700 focus:outline-none disabled:bg-slate-100"
          >
            {chargersQuery.isPending && <option value="">Ładowanie ładowarek...</option>}
            {chargersQuery.data?.map((charger) => (
              <option key={charger.id} value={charger.id}>
                {charger.name} ({charger.district}
                {charger.distanceKm !== null ? `, ${charger.distanceKm.toFixed(1)} km` : ''})
              </option>
            ))}
          </select>
        </div>

        {/* Date & 30-min time slot */}
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <div>
            <label
              htmlFor="reservation-date"
              className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-600 uppercase"
            >
              Data rozpoczęcia
            </label>
            <input
              id="reservation-date"
              type="date"
              value={date}
              min={minDate}
              max={maxDate}
              onChange={(e) => {
                const nextDate = e.target.value;
                setDate(nextDate);
                if (nextDate === minDate && isSlotInPast(nextDate, time)) {
                  setTime(getNextHalfHourSlot().time);
                }
                setClientError(null);
                setCreatedReservation(null);
                createMutation.reset();
              }}
              className="w-full border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-700 focus:outline-none"
            />
          </div>

          <div>
            <label
              htmlFor="reservation-time"
              className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-600 uppercase"
            >
              Godzina startu (:00 / :30)
            </label>
            <select
              id="reservation-time"
              value={time}
              onChange={(e) => {
                setTime(e.target.value);
                setClientError(null);
                setCreatedReservation(null);
                createMutation.reset();
              }}
              className="w-full border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 tabular-nums focus:border-blue-700 focus:outline-none"
            >
              {HALF_HOUR_SLOTS.map((slot) => (
                <option key={slot} value={slot} disabled={isSlotInPast(date, slot)}>
                  {slot}
                </option>
              ))}
            </select>
          </div>
        </div>

        {/* Duration 1..6h */}
        <DurationSelector
          value={durationHours}
          onChange={(hours) => {
            setDurationHours(hours);
            setCreatedReservation(null);
            createMutation.reset();
          }}
          label="Czas trwania (1–6 pełnych godzin)"
        />

        {/* Selected range preview */}
        {previewStartUtc && previewEndUtc && (
          <div className="border border-slate-200 bg-slate-50 px-3 py-2 text-xs text-slate-700">
            <span className="text-slate-500">Wybrany przedział: </span>
            <strong className="font-semibold text-slate-950">
              {formatDateTimeRange(previewStartUtc, previewEndUtc)}
            </strong>{' '}
            ({durationHours} h)
          </div>
        )}

        {/* Validation / API Errors */}
        {clientError && (
          <div
            role="alert"
            className="border border-red-200 border-l-4 border-l-red-600 bg-red-50/80 p-3 text-sm text-red-900"
          >
            {clientError}
          </div>
        )}

        {createMutation.isError && (
          <ErrorAlert error={createMutation.error} title="Nie udało się utworzyć rezerwacji" />
        )}

        {/* Success banner */}
        {createdReservation && (
          <div
            role="status"
            className="flex items-start gap-2.5 border border-blue-200 border-l-4 border-l-blue-700 bg-blue-50/70 p-3 text-sm text-blue-950"
          >
            <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-blue-700" />
            <div>
              <p className="font-semibold">Rezerwacja utworzona</p>
              <p className="text-xs text-blue-900">
                {createdReservation.chargerName} ·{' '}
                {formatDateTimeRange(createdReservation.startUtc, createdReservation.endUtc)}
              </p>
            </div>
          </div>
        )}
      </div>

      <div className="mt-5 border-t border-slate-200 pt-4">
        <button
          type="submit"
          disabled={createMutation.isPending || chargersQuery.isPending}
          className="w-full cursor-pointer bg-blue-700 px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-50"
        >
          {createMutation.isPending ? 'Zapisywanie rezerwacji...' : 'Zarezerwuj ładowarkę'}
        </button>
        <p className="mt-2 text-[11px] text-slate-500">
          Rezerwacje możliwe do {MAX_RESERVATION_ADVANCE_DAYS} dni naprzód, bez nakładania terminów
          na tej samej ładowarce.
        </p>
      </div>
    </form>
  );
}
