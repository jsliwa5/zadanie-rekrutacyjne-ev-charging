import { useQuery } from '@tanstack/react-query';
import { Zap } from 'lucide-react';
import { httpClient } from './api/httpClient';
import { Card } from './components/ui/Card';
import { getLocalTimeZoneLabel } from './lib/dateTime';

interface HealthResponse {
  status: string;
}

export function App() {
  const healthQuery = useQuery({
    queryKey: ['health'],
    queryFn: async () => {
      const { data } = await httpClient.get<HealthResponse>('/health');
      return data;
    },
    staleTime: 60_000,
    retry: false,
  });

  const isApiOnline = healthQuery.data?.status === 'Healthy';

  return (
    <div className="min-h-screen bg-white text-slate-950">
      <header className="sticky top-0 z-20 border-b border-slate-200 bg-white">
        <div className="flex w-full flex-wrap items-center justify-between gap-3 px-4 py-3 sm:px-6 lg:px-10">
          <div className="flex items-center gap-3">
            <span className="flex h-8 w-8 items-center justify-center bg-blue-700 text-white">
              <Zap className="h-4 w-4" />
            </span>
            <div>
              <h1 className="text-sm font-bold tracking-tight text-slate-950 uppercase">
                Green Energy Chargers
              </h1>
              <p className="text-xs text-slate-500">
                Miks energetyczny UK i rezerwacje ładowarek EV
              </p>
            </div>
          </div>

          <nav className="flex items-center gap-5 text-sm font-medium text-slate-600">
            <a href="#energy-mix" className="hover:text-blue-700">
              Miks energetyczny
            </a>
            <a href="#charging-planner" className="hover:text-blue-700">
              Okno i mapa
            </a>
            <a href="#reservations" className="hover:text-blue-700">
              Rezerwacje
            </a>
            <span
              className={`inline-flex items-center gap-1.5 border px-2 py-0.5 text-xs font-medium ${
                healthQuery.isPending
                  ? 'border-slate-200 bg-slate-50 text-slate-600'
                  : isApiOnline
                    ? 'border-blue-200 bg-blue-50 text-blue-800'
                    : 'border-red-200 bg-red-50 text-red-800'
              }`}
            >
              <span
                className={`h-1.5 w-1.5 ${
                  healthQuery.isPending
                    ? 'bg-slate-400'
                    : isApiOnline
                      ? 'bg-blue-600'
                      : 'bg-red-600'
                }`}
              />
              {healthQuery.isPending ? 'API...' : isApiOnline ? 'API online' : 'API offline'}
            </span>
          </nav>
        </div>
      </header>

      <main className="w-full space-y-10 px-4 py-6 sm:px-6 lg:px-10">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 pb-3 text-xs text-slate-500">
          <span>Dane prognozy z UK Carbon Intensity API (interwały 30-minutowe).</span>
          <span>Strefa czasowa: {getLocalTimeZoneLabel()}</span>
        </div>

        <div id="energy-mix" className="scroll-mt-20">
          <Card title="01 / Miks energetyczny UK (3 dni)" subtitle="Etap 2 w przygotowaniu">
            <p className="text-sm text-slate-500">
              Tutaj pojawi się 3-dniowa prognoza miksu energetycznego z wyróżnieniem najczystszego
              dnia i wykresem źródeł energii.
            </p>
          </Card>
        </div>

        <div id="charging-planner" className="scroll-mt-20">
          <Card
            title="02 / Optymalne okno ładowania i mapa ładowarek"
            subtitle="Etapy 2 i 3 w przygotowaniu"
          >
            <p className="text-sm text-slate-500">
              Tutaj pojawi się wyszukiwarka najczystszego okna (1–6 h), rekomendacja najlepszego
              wolnego slotu oraz mapa OSM z ładowarkami.
            </p>
          </Card>
        </div>

        <div id="reservations" className="scroll-mt-20">
          <Card title="03 / Rezerwacje i kalendarz" subtitle="Etap 4 w przygotowaniu">
            <p className="text-sm text-slate-500">
              Tutaj pojawi się formularz rezerwacji, widok kalendarza zajętości oraz lista
              rezerwacji z możliwością anulowania.
            </p>
          </Card>
        </div>
      </main>
    </div>
  );
}

