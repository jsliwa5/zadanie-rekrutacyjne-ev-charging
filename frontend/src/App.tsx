import { useQuery } from '@tanstack/react-query';
import { Zap } from 'lucide-react';
import { useCallback, useState } from 'react';
import { httpClient } from './api/httpClient';
import { Card } from './components/ui/Card';
import { DurationSelector } from './components/ui/DurationSelector';
import { EnergyMixSection } from './features/energy-mix/EnergyMixSection';
import { OptimalWindowCard } from './features/energy-mix/OptimalWindowCard';
import { ChargersMap } from './features/reservations/ChargersMap';
import { CreateReservationForm } from './features/reservations/CreateReservationForm';
import { useRecommendedSlot } from './features/reservations/hooks';
import { RecommendedSlotCard } from './features/reservations/RecommendedSlotCard';
import { ReservationsCalendar } from './features/reservations/ReservationsCalendar';
import { ReservationsList } from './features/reservations/ReservationsList';
import type { GeoLocation, Reservation, ReservationFormDraft } from './features/reservations/types';
import {
  getLocalTimeZoneLabel,
  toLocalDateInputValue,
  utcIsoToLocalDateAndTime,
} from './lib/dateTime';

interface HealthResponse {
  status: string;
}

export function App() {
  const [durationHours, setDurationHours] = useState(2);
  const [userLocation, setUserLocation] = useState<GeoLocation | null>(null);
  const [selectedChargerId, setSelectedChargerId] = useState<string | null>(null);
  const [calendarDate, setCalendarDate] = useState(() => toLocalDateInputValue(new Date()));
  const [reservationDraft, setReservationDraft] = useState<ReservationFormDraft | null>(null);
  const [draftVersion, setDraftVersion] = useState(0);

  const healthQuery = useQuery({
    queryKey: ['health'],
    queryFn: async () => {
      const { data } = await httpClient.get<HealthResponse>('/health');
      return data;
    },
    staleTime: 60_000,
    retry: false,
  });

  // Shares query cache with RecommendedSlotCard to highlight the recommended charger on the map.
  const recommendedQuery = useRecommendedSlot(durationHours, userLocation);
  const recommendedChargerId = recommendedQuery.data?.recommendation?.suggestedCharger.id ?? null;

  const isApiOnline = healthQuery.data?.status === 'Healthy';

  const scrollToReservations = () => {
    document.getElementById('reservations')?.scrollIntoView({ behavior: 'smooth' });
  };

  const applyDraft = (nextDraft: ReservationFormDraft, shouldScroll = false) => {
    if (nextDraft.chargerId) {
      setSelectedChargerId(nextDraft.chargerId);
    }
    if (nextDraft.startUtc) {
      setCalendarDate(utcIsoToLocalDateAndTime(nextDraft.startUtc).date);
    }
    setReservationDraft(nextDraft);
    setDraftVersion((v) => v + 1);
    if (shouldScroll) {
      scrollToReservations();
    }
  };

  const handleSelectChargerFromMap = (chargerId: string) => {
    applyDraft({ chargerId });
  };

  const handleApplyOptimalWindow = (startUtc: string, hours: number) => {
    applyDraft({ startUtc, durationHours: hours }, true);
  };

  const handleApplyRecommendation = (draft: ReservationFormDraft) => {
    applyDraft(draft, true);
  };

  const handleQuickSelectCalendarSlot = (chargerId: string, startUtc: string) => {
    applyDraft({ chargerId, startUtc });
  };

  const handleFormChargerChange = useCallback((chargerId: string) => {
    setSelectedChargerId(chargerId);
  }, []);

  const handleReservationCreated = (reservation: Reservation) => {
    setCalendarDate(utcIsoToLocalDateAndTime(reservation.startUtc).date);
  };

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

          <nav className="flex flex-wrap items-center gap-4 text-sm font-medium text-slate-600 sm:gap-5">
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

        {/* Section 01: 3-day Energy Mix */}
        <div id="energy-mix" className="scroll-mt-20">
          <EnergyMixSection />
        </div>

        {/* Section 02: Optimal Window + Available Recommendation + OSM Map */}
        <div id="charging-planner" className="scroll-mt-20">
          <Card
            title="02 / Najlepsze okno ładowania, rekomendacja i mapa ładowarek"
            subtitle="Wybierz długość ładowania (1–6 h) oraz opcjonalnie wskaż swoją lokalizację na mapie Londynu"
            headerRight={
              <DurationSelector
                value={durationHours}
                onChange={setDurationHours}
                label="Czas ładowania"
              />
            }
          >
            <div className="space-y-5">
              <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
                <OptimalWindowCard
                  durationHours={durationHours}
                  onApplyWindow={handleApplyOptimalWindow}
                />
                <RecommendedSlotCard
                  durationHours={durationHours}
                  userLocation={userLocation}
                  onApplyRecommendation={handleApplyRecommendation}
                />
              </div>

              <ChargersMap
                userLocation={userLocation}
                onUserLocationChange={setUserLocation}
                selectedChargerId={selectedChargerId}
                recommendedChargerId={recommendedChargerId}
                onSelectCharger={handleSelectChargerFromMap}
              />
            </div>
          </Card>
        </div>

        {/* Section 03: Reservations & Calendar */}
        <div id="reservations" className="scroll-mt-20">
          <Card
            title="03 / Rezerwacje i kalendarz"
            subtitle="Utwórz rezerwację na wybrany termin, sprawdź zajętość na osi czasu i zarządzaj rezerwacjami"
          >
            <div className="space-y-6">
              <div className="grid grid-cols-1 gap-6 xl:grid-cols-12">
                <div className="xl:col-span-4">
                  <CreateReservationForm
                    userLocation={userLocation}
                    draft={reservationDraft}
                    draftVersion={draftVersion}
                    onChargerChange={handleFormChargerChange}
                    onCreated={handleReservationCreated}
                  />
                </div>
                <div className="xl:col-span-8">
                  <ReservationsCalendar
                    selectedDate={calendarDate}
                    onSelectedDateChange={setCalendarDate}
                    userLocation={userLocation}
                    selectedChargerId={selectedChargerId}
                    onQuickSelectSlot={handleQuickSelectCalendarSlot}
                  />
                </div>
              </div>

              <ReservationsList userLocation={userLocation} />
            </div>
          </Card>
        </div>
      </main>
    </div>
  );
}
