import { ArrowRight, CheckCircle2, MapPin } from 'lucide-react';
import { ErrorAlert } from '../../components/ui/ErrorAlert';
import { LoadingBlock } from '../../components/ui/LoadingBlock';
import { formatDateTimeRange } from '../../lib/dateTime';
import { useRecommendedSlot } from './hooks';
import type { GeoLocation, ReservationFormDraft } from './types';

interface RecommendedSlotCardProps {
  durationHours: number;
  userLocation: GeoLocation | null;
  onApplyRecommendation: (draft: ReservationFormDraft) => void;
}

export function RecommendedSlotCard({
  durationHours,
  userLocation,
  onApplyRecommendation,
}: RecommendedSlotCardProps) {
  const recommendedQuery = useRecommendedSlot(durationHours, userLocation);
  const rec = recommendedQuery.data?.recommendation;

  return (
    <div className="flex flex-col justify-between border-2 border-blue-700 bg-blue-50/30 p-4">
      <div>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-blue-200 pb-2">
          <span className="inline-flex items-center gap-1.5 text-xs font-bold tracking-wider text-blue-800 uppercase">
            <CheckCircle2 className="h-3.5 w-3.5 text-blue-700" />
            Rekomendacja wolnego slotu
          </span>
          <span className="bg-blue-700 px-2 py-0.5 text-[11px] font-semibold text-white">
            {userLocation ? 'Czystość + najbliższa ładowarka' : 'Najczystsze wolne okno'}
          </span>
        </div>

        {recommendedQuery.isPending && (
          <LoadingBlock label="Sprawdzanie dostępności ładowarek w oknie 48h..." />
        )}

        {recommendedQuery.isError && (
          <div className="mt-3">
            <ErrorAlert error={recommendedQuery.error} />
          </div>
        )}

        {recommendedQuery.data && recommendedQuery.data.status === 'NoAvailableSlots' && (
          <p className="mt-4 border border-slate-300 bg-white p-3 text-sm text-slate-700">
            Wszystkie ładowarki są już zajęte w dostępnym oknie 48h dla wybranej długości ładowania (
            {durationHours} h). Spróbuj krótszego czasu ładowania.
          </p>
        )}

        {recommendedQuery.data && recommendedQuery.data.status === 'NoForecastWindows' && (
          <p className="mt-4 border border-slate-300 bg-white p-3 text-sm text-slate-700">
            Brak ciągłego okna prognozy o długości {durationHours} h w najbliższych 48 godzinach.
          </p>
        )}

        {rec && (
          <div className="mt-4 space-y-3">
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <p className="text-lg font-bold text-slate-950">
                {formatDateTimeRange(rec.startUtc, rec.endUtc)}
              </p>
              <span className="text-2xl font-bold text-blue-700 tabular-nums">
                {rec.averageCleanEnergyPercent.toFixed(2)}%
              </span>
            </div>

            <div className="border border-blue-200 bg-white p-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex items-center gap-1.5">
                  <MapPin className="h-4 w-4 shrink-0 text-blue-700" />
                  <span className="text-sm font-semibold text-slate-950">
                    {rec.suggestedCharger.name}
                  </span>
                </div>
                {rec.suggestedCharger.distanceKm !== null && (
                  <span className="border border-blue-200 bg-blue-50 px-2 py-0.5 text-xs font-semibold text-blue-800 tabular-nums">
                    {rec.suggestedCharger.distanceKm.toFixed(2)} km
                  </span>
                )}
              </div>
              <p className="mt-1 text-xs text-slate-600">
                {rec.suggestedCharger.district} · {rec.suggestedCharger.address}
              </p>
            </div>

            {rec.otherAvailableChargers.length > 0 && (
              <div>
                <p className="mb-1.5 text-xs font-medium text-slate-600">
                  Inne wolne ładowarki w tym samym oknie:
                </p>
                <div className="flex flex-wrap gap-1.5">
                  {rec.otherAvailableChargers.map((charger) => (
                    <button
                      key={charger.id}
                      type="button"
                      onClick={() =>
                        onApplyRecommendation({
                          chargerId: charger.id,
                          startUtc: rec.startUtc,
                          durationHours,
                        })
                      }
                      className="cursor-pointer border border-slate-300 bg-white px-2 py-1 text-xs text-slate-700 hover:border-blue-700 hover:bg-blue-50 hover:text-blue-800"
                    >
                      {charger.name}
                      {charger.distanceKm !== null ? ` (${charger.distanceKm.toFixed(1)} km)` : ''}
                    </button>
                  ))}
                </div>
              </div>
            )}
          </div>
        )}
      </div>

      {rec && (
        <div className="mt-4 border-t border-blue-200 pt-3">
          <button
            type="button"
            onClick={() =>
              onApplyRecommendation({
                chargerId: rec.suggestedCharger.id,
                startUtc: rec.startUtc,
                durationHours,
              })
            }
            className="inline-flex cursor-pointer items-center gap-1.5 bg-blue-700 px-3.5 py-2 text-xs font-semibold text-white transition-colors hover:bg-blue-800"
          >
            Zarezerwuj ten termin
            <ArrowRight className="h-3.5 w-3.5" />
          </button>
        </div>
      )}
    </div>
  );
}
