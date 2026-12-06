import { ListChecks, X } from 'lucide-react';
import { useState } from 'react';
import { ErrorAlert } from '../../components/ui/ErrorAlert';
import { LoadingBlock } from '../../components/ui/LoadingBlock';
import { formatDateTimeRange } from '../../lib/dateTime';
import { useCancelReservation, useChargers, useReservations } from './hooks';
import type { GeoLocation, Reservation } from './types';

interface ReservationsListProps {
  userLocation: GeoLocation | null;
}

function getReservationState(reservation: Reservation, nowMs: number) {
  if (reservation.status === 'Cancelled') {
    return {
      label: 'Anulowana',
      canCancel: false,
      badgeClass: 'border-slate-200 bg-slate-100 text-slate-500 line-through',
    };
  }

  const startMs = new Date(reservation.startUtc).getTime();
  const endMs = new Date(reservation.endUtc).getTime();

  if (endMs <= nowMs) {
    return {
      label: 'Zakończona',
      canCancel: false,
      badgeClass: 'border-slate-200 bg-slate-100 text-slate-600',
    };
  }

  if (startMs <= nowMs) {
    return {
      label: 'W trakcie',
      canCancel: false,
      badgeClass: 'border-sky-300 bg-sky-50 text-sky-900',
    };
  }

  return {
    label: 'Aktywna',
    canCancel: true,
    badgeClass: 'border-blue-300 bg-blue-50 text-blue-800',
  };
}

export function ReservationsList({ userLocation }: ReservationsListProps) {
  const [showCancelled, setShowCancelled] = useState(false);
  const [chargerFilter, setChargerFilter] = useState('');
  const [cancellingId, setCancellingId] = useState<string | null>(null);

  const chargersQuery = useChargers(userLocation);
  const reservationsQuery = useReservations({
    status: showCancelled ? undefined : 'Active',
    chargerId: chargerFilter || undefined,
  });
  const cancelMutation = useCancelReservation();

  const handleCancel = (id: string) => {
    setCancellingId(id);
    cancelMutation.mutate(id, {
      onSettled: () => setCancellingId(null),
    });
  };

  const nowMs = Date.now();
  const reservations = reservationsQuery.data ?? [];

  return (
    <div className="border border-slate-300 bg-white">
      {/* Toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-300 bg-slate-50 px-3.5 py-2.5">
        <div className="flex items-center gap-2">
          <ListChecks className="h-4 w-4 text-blue-700" />
          <h3 className="text-sm font-bold tracking-wide text-slate-900 uppercase">
            Lista rezerwacji ({reservations.length})
          </h3>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <div className="inline-flex divide-x divide-slate-300 border border-slate-300 bg-white">
            <button
              type="button"
              onClick={() => setShowCancelled(false)}
              className={`cursor-pointer px-2.5 py-1 text-xs font-medium transition-colors ${
                !showCancelled
                  ? 'bg-blue-700 text-white'
                  : 'bg-white text-slate-700 hover:bg-blue-50 hover:text-blue-800'
              }`}
            >
              Tylko aktywne
            </button>
            <button
              type="button"
              onClick={() => setShowCancelled(true)}
              className={`cursor-pointer px-2.5 py-1 text-xs font-medium transition-colors ${
                showCancelled
                  ? 'bg-blue-700 text-white'
                  : 'bg-white text-slate-700 hover:bg-blue-50 hover:text-blue-800'
              }`}
            >
              Wszystkie (z anulowanymi)
            </button>
          </div>

          <select
            aria-label="Filtruj rezerwacje po ładowarce"
            value={chargerFilter}
            onChange={(e) => setChargerFilter(e.target.value)}
            className="border border-slate-300 bg-white px-2.5 py-1 text-xs text-slate-800 focus:border-blue-700 focus:outline-none"
          >
            <option value="">Wszystkie ładowarki</option>
            {chargersQuery.data?.map((charger) => (
              <option key={charger.id} value={charger.id}>
                {charger.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      {cancelMutation.isError && (
        <div className="border-b border-slate-200 p-3.5">
          <ErrorAlert error={cancelMutation.error} title="Nie udało się anulować rezerwacji" />
        </div>
      )}

      {reservationsQuery.isPending && (
        <div className="px-4">
          <LoadingBlock label="Pobieranie listy rezerwacji..." />
        </div>
      )}

      {reservationsQuery.isError && (
        <div className="p-4">
          <ErrorAlert error={reservationsQuery.error} title="Nie udało się pobrać listy rezerwacji" />
        </div>
      )}

      {reservationsQuery.data && reservations.length === 0 && (
        <div className="px-4 py-8 text-center text-sm text-slate-500">
          Brak rezerwacji dla wybranych filtrów.
        </div>
      )}

      {reservations.length > 0 && (
        <div className="overflow-x-auto">
          <table className="w-full min-w-[640px] border-collapse text-left text-sm">
            <thead>
              <tr className="border-b border-slate-300 bg-slate-50/70 text-xs font-semibold tracking-wider text-slate-500 uppercase">
                <th className="px-4 py-2.5">Ładowarka</th>
                <th className="px-4 py-2.5">Termin</th>
                <th className="px-4 py-2.5">Czas</th>
                <th className="px-4 py-2.5">Status</th>
                <th className="px-4 py-2.5 text-right">Akcja</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {reservations.map((reservation) => {
                const state = getReservationState(reservation, nowMs);
                const isCancelling = cancellingId === reservation.id;

                return (
                  <tr
                    key={reservation.id}
                    className={
                      reservation.status === 'Cancelled'
                        ? 'bg-slate-50/60 text-slate-500'
                        : 'bg-white hover:bg-slate-50/50'
                    }
                  >
                    <td className="px-4 py-3">
                      <p className="font-semibold text-slate-950">{reservation.chargerName}</p>
                      <p className="text-xs text-slate-500">{reservation.chargerDistrict}</p>
                    </td>
                    <td className="px-4 py-3 font-medium text-slate-900 tabular-nums">
                      {formatDateTimeRange(reservation.startUtc, reservation.endUtc)}
                    </td>
                    <td className="px-4 py-3 text-slate-700 tabular-nums">
                      {reservation.durationHours} h
                    </td>
                    <td className="px-4 py-3">
                      <span
                        className={`inline-block border px-2 py-0.5 text-xs font-semibold ${state.badgeClass}`}
                      >
                        {state.label}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-right">
                      {state.canCancel ? (
                        <button
                          type="button"
                          disabled={isCancelling}
                          onClick={() => handleCancel(reservation.id)}
                          className="inline-flex cursor-pointer items-center gap-1 border border-red-300 bg-white px-2.5 py-1 text-xs font-semibold text-red-700 transition-colors hover:bg-red-600 hover:text-white disabled:cursor-not-allowed disabled:opacity-50"
                        >
                          <X className="h-3.5 w-3.5" />
                          {isCancelling ? 'Anulowanie...' : 'Anuluj'}
                        </button>
                      ) : (
                        <span className="text-xs text-slate-400">—</span>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
