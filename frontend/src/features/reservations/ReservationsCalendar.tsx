import { CalendarDays, ChevronLeft, ChevronRight } from 'lucide-react';
import { ErrorAlert } from '../../components/ui/ErrorAlert';
import { LoadingBlock } from '../../components/ui/LoadingBlock';
import {
  formatDateTimeRange,
  formatIsoDateOnly,
  formatTimeOnly,
  localDateTimeToUtcIso,
  toLocalDateInputValue,
} from '../../lib/dateTime';
import { useChargers, useReservations } from './hooks';
import type { GeoLocation, Reservation } from './types';

const HOURS = Array.from({ length: 24 }, (_, hour) => hour);

function addDaysToDateInput(dateStr: string, offsetDays: number): string {
  const [year, month, day] = dateStr.split('-').map(Number);
  const next = new Date(year, month - 1, day + offsetDays);
  return toLocalDateInputValue(next);
}

function getLocalDayBounds(dateStr: string): { start: Date; end: Date } {
  const [year, month, day] = dateStr.split('-').map(Number);
  return {
    start: new Date(year, month - 1, day, 0, 0, 0, 0),
    end: new Date(year, month - 1, day + 1, 0, 0, 0, 0),
  };
}

interface ReservationsCalendarProps {
  selectedDate: string;
  onSelectedDateChange: (date: string) => void;
  userLocation: GeoLocation | null;
  selectedChargerId: string | null;
  onQuickSelectSlot: (chargerId: string, startUtc: string) => void;
}

export function ReservationsCalendar({
  selectedDate,
  onSelectedDateChange,
  userLocation,
  selectedChargerId,
  onQuickSelectSlot,
}: ReservationsCalendarProps) {
  const todayStr = toLocalDateInputValue(new Date());
  const quickDates = [
    { label: 'Dziś', date: todayStr },
    { label: 'Jutro', date: addDaysToDateInput(todayStr, 1) },
    { label: 'Pojutrze', date: addDaysToDateInput(todayStr, 2) },
  ];

  const { start: dayStart, end: dayEnd } = getLocalDayBounds(selectedDate);
  const dayStartMs = dayStart.getTime();
  const dayEndMs = dayEnd.getTime();
  const dayDurationMs = dayEndMs - dayStartMs;

  const chargersQuery = useChargers(userLocation);
  const reservationsQuery = useReservations({
    status: 'Active',
    fromUtc: dayStart.toISOString(),
    toUtc: dayEnd.toISOString(),
  });

  const reservationsByCharger = new Map<string, Reservation[]>();
  for (const reservation of reservationsQuery.data ?? []) {
    const list = reservationsByCharger.get(reservation.chargerId) ?? [];
    list.push(reservation);
    reservationsByCharger.set(reservation.chargerId, list);
  }

  const nowMs = Date.now();
  const showNowMarker = nowMs >= dayStartMs && nowMs <= dayEndMs;
  const nowMarkerPercent = showNowMarker ? ((nowMs - dayStartMs) / dayDurationMs) * 100 : 0;

  return (
    <div className="flex h-full flex-col border border-slate-300 bg-white">
      {/* Calendar toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-300 bg-slate-50 px-3.5 py-2.5">
        <div className="flex items-center gap-2">
          <CalendarDays className="h-4 w-4 text-blue-700" />
          <h3 className="text-sm font-bold tracking-wide text-slate-900 uppercase">
            Kalendarz zajętości · {formatIsoDateOnly(selectedDate)}
          </h3>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <div className="inline-flex divide-x divide-slate-300 border border-slate-300 bg-white">
            {quickDates.map((item) => {
              const isActive = selectedDate === item.date;
              return (
                <button
                  key={item.label}
                  type="button"
                  onClick={() => onSelectedDateChange(item.date)}
                  className={`cursor-pointer px-2.5 py-1 text-xs font-medium transition-colors ${
                    isActive
                      ? 'bg-blue-700 text-white'
                      : 'bg-white text-slate-700 hover:bg-blue-50 hover:text-blue-800'
                  }`}
                >
                  {item.label}
                </button>
              );
            })}
          </div>

          <div className="inline-flex items-center border border-slate-300 bg-white">
            <button
              type="button"
              aria-label="Poprzedni dzień"
              onClick={() => onSelectedDateChange(addDaysToDateInput(selectedDate, -1))}
              className="cursor-pointer border-r border-slate-300 p-1.5 text-slate-700 hover:bg-blue-50 hover:text-blue-800"
            >
              <ChevronLeft className="h-3.5 w-3.5" />
            </button>
            <input
              type="date"
              aria-label="Wybierz datę w kalendarzu"
              value={selectedDate}
              onChange={(e) => {
                if (e.target.value) {
                  onSelectedDateChange(e.target.value);
                }
              }}
              className="px-2 py-1 text-xs font-medium text-slate-900 focus:outline-none"
            />
            <button
              type="button"
              aria-label="Następny dzień"
              onClick={() => onSelectedDateChange(addDaysToDateInput(selectedDate, 1))}
              className="cursor-pointer border-l border-slate-300 p-1.5 text-slate-700 hover:bg-blue-50 hover:text-blue-800"
            >
              <ChevronRight className="h-3.5 w-3.5" />
            </button>
          </div>
        </div>
      </div>

      {/* Legend */}
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 px-3.5 py-2 text-xs text-slate-600">
        <div className="flex flex-wrap items-center gap-4">
          <span className="inline-flex items-center gap-1.5">
            <span className="h-3 w-3 bg-blue-700" />
            Zarezerwowany termin
          </span>
          <span className="inline-flex items-center gap-1.5">
            <span className="h-3 w-3 border border-slate-300 bg-white" />
            Wolny (kliknij godzinę, aby wybrać w formularzu)
          </span>
        </div>
        <span className="tabular-nums text-slate-500">
          Aktywne rezerwacje tego dnia: <strong className="text-slate-900">{reservationsQuery.data?.length ?? 0}</strong>
        </span>
      </div>

      {(chargersQuery.isPending || reservationsQuery.isPending) && (
        <div className="px-4">
          <LoadingBlock label="Ładowanie kalendarza zajętości..." />
        </div>
      )}

      {(chargersQuery.isError || reservationsQuery.isError) && (
        <div className="p-4">
          <ErrorAlert
            error={chargersQuery.error ?? reservationsQuery.error}
            title="Nie udało się pobrać danych kalendarza"
          />
        </div>
      )}

      {chargersQuery.data && !reservationsQuery.isPending && (
        <div className="overflow-x-auto">
          <div className="min-w-[820px]">
            {/* Hours ruler */}
            <div className="flex border-b border-slate-300 bg-slate-50 text-[11px] font-semibold text-slate-500">
              <div className="w-52 shrink-0 border-r border-slate-300 px-3 py-2 uppercase">
                Ładowarka
              </div>
              <div className="grid flex-1 grid-cols-12 divide-x divide-slate-200">
                {Array.from({ length: 12 }, (_, idx) => {
                  const hour = idx * 2;
                  return (
                    <div key={hour} className="px-1.5 py-2 text-left tabular-nums">
                      {String(hour).padStart(2, '0')}:00
                    </div>
                  );
                })}
              </div>
            </div>

            {/* Charger timeline rows */}
            <div className="divide-y divide-slate-200">
              {chargersQuery.data.map((charger) => {
                const chargerReservations = reservationsByCharger.get(charger.id) ?? [];
                const isSelected = charger.id === selectedChargerId;

                return (
                  <div
                    key={charger.id}
                    className={`flex items-stretch ${isSelected ? 'bg-blue-50/40' : 'bg-white'}`}
                  >
                    <div className="w-52 shrink-0 border-r border-slate-300 px-3 py-2.5">
                      <p className="truncate text-xs font-semibold text-slate-950">
                        {charger.name}
                      </p>
                      <p className="truncate text-[11px] text-slate-500">{charger.district}</p>
                    </div>

                    <div className="relative flex-1">
                      {/* 24 clickable 1-hour background slots */}
                      <div className="grid h-full min-h-[48px] grid-cols-24 divide-x divide-slate-100">
                        {HOURS.map((hour) => {
                          const timeStr = `${String(hour).padStart(2, '0')}:00`;
                          const slotUtc = localDateTimeToUtcIso(selectedDate, timeStr);
                          const isPast = new Date(slotUtc).getTime() < nowMs;

                          return (
                            <button
                              key={hour}
                              type="button"
                              disabled={isPast}
                              title={
                                isPast
                                  ? `${timeStr} (miniony termin)`
                                  : `Wybierz ${charger.name} od ${timeStr}`
                              }
                              onClick={() => onQuickSelectSlot(charger.id, slotUtc)}
                              className={`h-full w-full transition-colors ${
                                isPast
                                  ? 'cursor-default bg-slate-50/80'
                                  : 'cursor-pointer hover:bg-blue-100/70'
                              }`}
                            />
                          );
                        })}
                      </div>

                      {/* Current time vertical marker */}
                      {showNowMarker && (
                        <div
                          aria-hidden="true"
                          className="pointer-events-none absolute top-0 bottom-0 z-10 w-0.5 bg-sky-500"
                          style={{ left: `${nowMarkerPercent}%` }}
                        />
                      )}

                      {/* Active reservation blocks */}
                      {chargerReservations.map((res) => {
                        const resStartMs = new Date(res.startUtc).getTime();
                        const resEndMs = new Date(res.endUtc).getTime();
                        const clampedStart = Math.max(resStartMs, dayStartMs);
                        const clampedEnd = Math.min(resEndMs, dayEndMs);
                        if (clampedEnd <= clampedStart) return null;

                        const leftPercent = ((clampedStart - dayStartMs) / dayDurationMs) * 100;
                        const widthPercent = ((clampedEnd - clampedStart) / dayDurationMs) * 100;

                        return (
                          <div
                            key={res.id}
                            title={`${charger.name}: ${formatDateTimeRange(res.startUtc, res.endUtc)} (${res.durationHours} h)`}
                            style={{
                              left: `${leftPercent}%`,
                              width: `${widthPercent}%`,
                            }}
                            className="absolute top-1.5 bottom-1.5 z-10 flex items-center overflow-hidden border border-blue-900 bg-blue-700 px-1.5 text-[11px] font-semibold text-white"
                          >
                            <span className="truncate tabular-nums">
                              {formatTimeOnly(res.startUtc)}–{formatTimeOnly(res.endUtc)}
                            </span>
                          </div>
                        );
                      })}
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
