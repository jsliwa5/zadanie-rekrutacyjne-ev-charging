import { AlertTriangle, Clock } from 'lucide-react';
import { useState } from 'react';
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { Card } from '../../components/ui/Card';
import { ErrorAlert } from '../../components/ui/ErrorAlert';
import { LoadingBlock } from '../../components/ui/LoadingBlock';
import { formatIsoDateOnly, formatTimeOnly } from '../../lib/dateTime';
import { useEnergyMixForecast } from './hooks';
import type { DailyEnergyMix, EnergyMixBreakdown } from './types';

interface FuelMetadata {
  key: keyof EnergyMixBreakdown;
  label: string;
  isClean: boolean;
}

const FUEL_SOURCES: readonly FuelMetadata[] = [
  { key: 'wind', label: 'Wiatr', isClean: true },
  { key: 'solar', label: 'Słońce', isClean: true },
  { key: 'nuclear', label: 'Energia jądrowa', isClean: true },
  { key: 'hydro', label: 'Woda (hydro)', isClean: true },
  { key: 'biomass', label: 'Biomasa', isClean: true },
  { key: 'gas', label: 'Gaz', isClean: false },
  { key: 'imports', label: 'Import', isClean: false },
  { key: 'coal', label: 'Węgiel', isClean: false },
  { key: 'other', label: 'Inne', isClean: false },
];

const DAY_LABELS = ['Dziś', 'Jutro', 'Pojutrze'] as const;

function getCleanestDate(days: DailyEnergyMix[]): string | null {
  let best: DailyEnergyMix | null = null;
  for (const day of days) {
    if (day.cleanEnergyPercent === null) continue;
    if (best === null || day.cleanEnergyPercent > (best.cleanEnergyPercent ?? -1)) {
      best = day;
    }
  }
  return best?.date ?? null;
}

export function EnergyMixSection() {
  const forecastQuery = useEnergyMixForecast();
  const [selectedIndex, setSelectedIndex] = useState(0);

  const days = forecastQuery.data?.days ?? [];
  const cleanestDate = getCleanestDate(days);
  const safeIndex = selectedIndex < days.length ? selectedIndex : 0;
  const selectedDay = days[safeIndex];

  const chartData = selectedDay?.averageMix
    ? FUEL_SOURCES.map((source) => ({
        name: source.label,
        percent: selectedDay.averageMix![source.key],
        isClean: source.isClean,
      })).sort((a, b) => b.percent - a.percent)
    : [];

  const headerRight = forecastQuery.data?.lastSyncedAtUtc ? (
    <span className="inline-flex items-center gap-1.5 border border-slate-200 bg-slate-50 px-2.5 py-1 text-xs text-slate-600">
      <Clock className="h-3.5 w-3.5 text-slate-400" />
      Synchronizacja: {formatTimeOnly(forecastQuery.data.lastSyncedAtUtc)}
    </span>
  ) : null;

  return (
    <Card
      title="01 / Miks energetyczny Wielkiej Brytanii (3 dni)"
      subtitle="Średni udział źródeł energii i łączny udział czystej energii (wiatr, słońce, atom, woda, biomasa)"
      headerRight={headerRight}
    >
      {forecastQuery.isPending && <LoadingBlock label="Pobieranie prognozy miksu energetycznego..." />}

      {forecastQuery.isError && (
        <ErrorAlert
          error={forecastQuery.error}
          title="Nie udało się pobrać prognozy miksu energetycznego"
        />
      )}

      {forecastQuery.data && (
        <div className="space-y-5">
          {forecastQuery.data.isStale && (
            <div className="flex items-start gap-2.5 border border-amber-300 border-l-4 border-l-amber-600 bg-amber-50 px-3.5 py-2.5 text-sm text-amber-900">
              <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0 text-amber-600" />
              <span>
                Zewnętrzne API było chwilowo niedostępne — wyświetlane są ostatnie zapisane dane z
                cache&apos;u.
              </span>
            </div>
          )}

          {/* 3-day flat architectural summary strip */}
          <div className="grid grid-cols-1 divide-y divide-slate-300 border border-slate-300 md:grid-cols-3 md:divide-x md:divide-y-0">
            {days.map((day, index) => {
              const isCleanest = day.date === cleanestDate;
              const isSelected = index === safeIndex;
              const dayTitle = DAY_LABELS[index] ?? `Dzień ${index + 1}`;

              return (
                <button
                  key={day.date}
                  type="button"
                  onClick={() => setSelectedIndex(index)}
                  aria-pressed={isSelected}
                  className={`flex cursor-pointer flex-col justify-between p-4 text-left transition-colors ${
                    isSelected
                      ? 'bg-blue-50/70 ring-2 ring-blue-700 ring-inset'
                      : 'bg-white hover:bg-slate-50'
                  }`}
                >
                  <div>
                    <div className="flex items-center justify-between gap-2">
                      <div>
                        <span className="text-xs font-bold tracking-wider text-slate-500 uppercase">
                          {dayTitle}
                        </span>
                        <p className="text-sm font-semibold text-slate-900">
                          {formatIsoDateOnly(day.date)}
                        </p>
                      </div>
                      {isCleanest && (
                        <span className="bg-blue-700 px-2 py-0.5 text-[11px] font-semibold tracking-wide text-white uppercase">
                          Najczystszy
                        </span>
                      )}
                    </div>

                    <div className="mt-4">
                      {day.cleanEnergyPercent !== null ? (
                        <>
                          <div className="flex items-baseline justify-between">
                            <span className="text-3xl font-bold tracking-tight text-slate-950 tabular-nums">
                              {day.cleanEnergyPercent.toFixed(1)}%
                            </span>
                            <span className="text-xs text-slate-500">czystej energii</span>
                          </div>
                          <div className="mt-2 h-1.5 w-full bg-slate-200">
                            <div
                              className="h-full bg-blue-700"
                              style={{ width: `${Math.min(100, Math.max(0, day.cleanEnergyPercent))}%` }}
                            />
                          </div>
                        </>
                      ) : (
                        <p className="py-2 text-sm font-medium text-slate-400">
                          Brak danych prognozy
                        </p>
                      )}
                    </div>
                  </div>

                  <div className="mt-3 flex items-center justify-between border-t border-slate-200 pt-2 text-xs text-slate-500">
                    <span>
                      Sloty: <strong className="text-slate-700 tabular-nums">{day.slotsCount}</strong> /{' '}
                      {day.expectedSlotsCount}
                    </span>
                    {!day.isComplete && (
                      <span className="font-medium text-amber-700">
                        {day.slotsCount === 0 ? 'Brak slotów' : 'Niepełny dzień'}
                      </span>
                    )}
                  </div>
                </button>
              );
            })}
          </div>

          {/* Selected day fuel breakdown: chart + exact numeric table */}
          {selectedDay && (
            <div className="grid grid-cols-1 border border-slate-300 lg:grid-cols-12">
              <div className="p-4 lg:col-span-8">
                <div className="mb-3 flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 pb-2">
                  <h3 className="text-sm font-semibold text-slate-900">
                    Struktura źródeł: {DAY_LABELS[safeIndex] ?? ''} ({formatIsoDateOnly(selectedDay.date)})
                  </h3>
                  <div className="flex items-center gap-4 text-xs text-slate-600">
                    <span className="inline-flex items-center gap-1.5">
                      <span className="h-2.5 w-2.5 bg-blue-700" />
                      Czysta energia
                    </span>
                    <span className="inline-flex items-center gap-1.5">
                      <span className="h-2.5 w-2.5 bg-slate-400" />
                      Pozostałe źródła
                    </span>
                  </div>
                </div>

                {selectedDay.averageMix ? (
                  <div className="h-72 w-full">
                    <ResponsiveContainer width="100%" height="100%">
                      <BarChart
                        data={chartData}
                        layout="vertical"
                        margin={{ top: 4, right: 24, left: 16, bottom: 4 }}
                      >
                        <CartesianGrid strokeDasharray="2 2" stroke="#e2e8f0" horizontal={false} />
                        <XAxis
                          type="number"
                          domain={[0, 100]}
                          tickFormatter={(v) => `${v}%`}
                          tick={{ fontSize: 12, fill: '#475569' }}
                        />
                        <YAxis
                          type="category"
                          dataKey="name"
                          width={118}
                          tick={{ fontSize: 12, fill: '#0f172a' }}
                        />
                        <Tooltip
                          formatter={(value) => [`${Number(value).toFixed(2)}%`, 'Średni udział']}
                          contentStyle={{
                            borderRadius: 0,
                            border: '1px solid #cbd5e1',
                            fontSize: '12px',
                          }}
                        />
                        <Bar dataKey="percent" barSize={16}>
                          {chartData.map((entry) => (
                            <Cell
                              key={entry.name}
                              fill={entry.isClean ? '#1d4ed8' : '#94a3b8'}
                            />
                          ))}
                        </Bar>
                      </BarChart>
                    </ResponsiveContainer>
                  </div>
                ) : (
                  <div className="flex h-56 items-center justify-center border border-dashed border-slate-300 bg-slate-50 text-sm text-slate-500">
                    API nie zwróciło jeszcze slotów prognozy dla dnia {formatIsoDateOnly(selectedDay.date)}.
                  </div>
                )}
              </div>

              <div className="border-t border-slate-300 bg-slate-50/50 p-4 lg:col-span-4 lg:border-t-0 lg:border-l">
                <h4 className="mb-3 border-b border-slate-200 pb-2 text-xs font-semibold tracking-wider text-slate-600 uppercase">
                  Dokładne wartości (%)
                </h4>

                {selectedDay.averageMix ? (
                  <table className="w-full text-sm">
                    <tbody className="divide-y divide-slate-200">
                      {chartData.map((entry) => (
                        <tr key={entry.name}>
                          <td className="py-1.5 text-slate-800">
                            <span className="inline-flex items-center gap-2">
                              <span
                                className={`h-2 w-2 ${
                                  entry.isClean ? 'bg-blue-700' : 'bg-slate-400'
                                }`}
                              />
                              {entry.name}
                            </span>
                          </td>
                          <td className="py-1.5 text-right font-medium text-slate-950 tabular-nums">
                            {entry.percent.toFixed(2)}%
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                ) : (
                  <p className="text-sm text-slate-500">Brak danych do wyświetlenia.</p>
                )}
              </div>
            </div>
          )}
        </div>
      )}
    </Card>
  );
}
