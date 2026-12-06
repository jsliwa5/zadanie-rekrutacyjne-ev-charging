import { ArrowRight, Sparkles } from 'lucide-react';
import { ErrorAlert } from '../../components/ui/ErrorAlert';
import { LoadingBlock } from '../../components/ui/LoadingBlock';
import { formatDateTimeRange } from '../../lib/dateTime';
import { useOptimalWindow } from './hooks';

interface OptimalWindowCardProps {
  durationHours: number;
  onApplyWindow: (startUtc: string, durationHours: number) => void;
}

export function OptimalWindowCard({ durationHours, onApplyWindow }: OptimalWindowCardProps) {
  const optimalQuery = useOptimalWindow(durationHours);

  return (
    <div className="flex flex-col justify-between border border-slate-300 bg-white p-4">
      <div>
        <div className="flex items-center justify-between gap-2 border-b border-slate-200 pb-2">
          <span className="inline-flex items-center gap-1.5 text-xs font-bold tracking-wider text-slate-600 uppercase">
            <Sparkles className="h-3.5 w-3.5 text-blue-700" />
            Najczystsze okno prognozy (48h)
          </span>
          <span className="border border-slate-200 bg-slate-50 px-2 py-0.5 text-xs font-medium text-slate-700">
            Bez sprawdzania zajętości
          </span>
        </div>

        {optimalQuery.isPending && <LoadingBlock label="Wyszukiwanie najczystszego okna..." />}

        {optimalQuery.isError && (
          <div className="mt-3">
            <ErrorAlert error={optimalQuery.error} />
          </div>
        )}

        {optimalQuery.data && (
          <div className="mt-4 space-y-3">
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <p className="text-lg font-bold text-slate-950">
                {formatDateTimeRange(optimalQuery.data.startUtc, optimalQuery.data.endUtc)}
              </p>
              <span className="text-2xl font-bold text-blue-700 tabular-nums">
                {optimalQuery.data.averageCleanEnergyPercent.toFixed(2)}%
              </span>
            </div>

            <p className="text-xs text-slate-500">
              Średni udział czystej energii w ciągłym oknie {optimalQuery.data.durationHours} h (może
              przechodzić przez północ).
            </p>
          </div>
        )}
      </div>

      {optimalQuery.data && (
        <div className="mt-4 border-t border-slate-200 pt-3">
          <button
            type="button"
            onClick={() =>
              onApplyWindow(optimalQuery.data.startUtc, optimalQuery.data.durationHours)
            }
            className="inline-flex cursor-pointer items-center gap-1.5 border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-800 transition-colors hover:border-blue-700 hover:bg-blue-50 hover:text-blue-800"
          >
            Przenieś termin do formularza
            <ArrowRight className="h-3.5 w-3.5" />
          </button>
        </div>
      )}
    </div>
  );
}
