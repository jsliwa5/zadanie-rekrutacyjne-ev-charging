import L from 'leaflet';
import { Crosshair, MapPin, RotateCcw } from 'lucide-react';
import { useState } from 'react';
import { MapContainer, Marker, Popup, TileLayer, useMapEvents } from 'react-leaflet';
import { ErrorAlert } from '../../components/ui/ErrorAlert';
import { LoadingBlock } from '../../components/ui/LoadingBlock';
import { useChargers } from './hooks';
import type { GeoLocation } from './types';

const LONDON_CENTER: [number, number] = [51.512, -0.095];

const defaultChargerIcon = L.divIcon({
  className: 'ev-map-marker',
  iconSize: [26, 26],
  iconAnchor: [13, 13],
  popupAnchor: [0, -14],
  html: `<div style="width:26px;height:26px;background:#0f172a;border:2px solid #ffffff;box-shadow:0 0 0 1px #0f172a;display:flex;align-items:center;justify-content:center;color:#ffffff;font-weight:700;font-size:13px;">⚡</div>`,
});

const highlightedChargerIcon = L.divIcon({
  className: 'ev-map-marker',
  iconSize: [32, 32],
  iconAnchor: [16, 16],
  popupAnchor: [0, -16],
  html: `<div style="width:32px;height:32px;background:#1d4ed8;border:2px solid #ffffff;box-shadow:0 0 0 2px #1d4ed8;display:flex;align-items:center;justify-content:center;color:#ffffff;font-weight:700;font-size:15px;">⚡</div>`,
});

const userLocationIcon = L.divIcon({
  className: 'ev-map-marker',
  iconSize: [24, 24],
  iconAnchor: [12, 12],
  popupAnchor: [0, -12],
  html: `<div style="width:24px;height:24px;background:#0284c7;border:2px solid #ffffff;box-shadow:0 0 0 2px #0284c7;transform:rotate(45deg);display:flex;align-items:center;justify-content:center;"><div style="width:6px;height:6px;background:#ffffff;"></div></div>`,
});

interface MapClickHandlerProps {
  onPickLocation: (location: GeoLocation) => void;
}

function MapClickHandler({ onPickLocation }: MapClickHandlerProps) {
  useMapEvents({
    click(event) {
      onPickLocation({
        lat: Number(event.latlng.lat.toFixed(5)),
        lng: Number(event.latlng.lng.toFixed(5)),
      });
    },
  });
  return null;
}

interface ChargersMapProps {
  userLocation: GeoLocation | null;
  onUserLocationChange: (location: GeoLocation | null) => void;
  selectedChargerId: string | null;
  recommendedChargerId: string | null;
  onSelectCharger: (chargerId: string) => void;
}

export function ChargersMap({
  userLocation,
  onUserLocationChange,
  selectedChargerId,
  recommendedChargerId,
  onSelectCharger,
}: ChargersMapProps) {
  const chargersQuery = useChargers(userLocation);
  const [geoError, setGeoError] = useState<string | null>(null);
  const [isLocating, setIsLocating] = useState(false);

  const handleUseGps = () => {
    setGeoError(null);
    if (!navigator.geolocation) {
      setGeoError('Twoja przeglądarka nie obsługuje geolokalizacji.');
      return;
    }

    setIsLocating(true);
    navigator.geolocation.getCurrentPosition(
      (position) => {
        setIsLocating(false);
        onUserLocationChange({
          lat: Number(position.coords.latitude.toFixed(5)),
          lng: Number(position.coords.longitude.toFixed(5)),
        });
      },
      () => {
        setIsLocating(false);
        setGeoError('Nie udało się pobrać lokalizacji GPS — kliknij dowolny punkt na mapie.');
      },
      { timeout: 8000 },
    );
  };

  return (
    <div className="border border-slate-300 bg-white">
      {/* Map controls bar */}
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-300 bg-slate-50 px-3.5 py-2.5">
        <div className="flex items-center gap-2 text-xs text-slate-700">
          <MapPin className="h-4 w-4 shrink-0 text-blue-700" />
          {userLocation ? (
            <span>
              Twoja lokalizacja:{' '}
              <strong className="font-semibold text-slate-950 tabular-nums">
                {userLocation.lat.toFixed(4)}, {userLocation.lng.toFixed(4)}
              </strong>{' '}
              <span className="text-slate-500">(kliknij inne miejsce na mapie, aby zmienić)</span>
            </span>
          ) : (
            <span>
              Kliknij dowolny punkt na mapie Londynu, aby ustawić swoją lokalizację do sortowania
              ładowarek i rozstrzygania remisów.
            </span>
          )}
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={handleUseGps}
            disabled={isLocating}
            className="inline-flex cursor-pointer items-center gap-1.5 border border-slate-300 bg-white px-2.5 py-1 text-xs font-medium text-slate-800 hover:border-blue-700 hover:bg-blue-50 hover:text-blue-800 disabled:opacity-50"
          >
            <Crosshair className="h-3.5 w-3.5" />
            {isLocating ? 'Pobieranie GPS...' : 'Użyj GPS'}
          </button>

          {userLocation && (
            <button
              type="button"
              onClick={() => {
                setGeoError(null);
                onUserLocationChange(null);
              }}
              className="inline-flex cursor-pointer items-center gap-1.5 border border-slate-300 bg-white px-2.5 py-1 text-xs font-medium text-slate-700 hover:border-slate-500 hover:bg-slate-100"
            >
              <RotateCcw className="h-3.5 w-3.5" />
              Wyczyść lokalizację
            </button>
          )}
        </div>
      </div>

      {geoError && (
        <div className="border-b border-amber-200 bg-amber-50 px-3.5 py-2 text-xs text-amber-900">
          {geoError}
        </div>
      )}

      {chargersQuery.isError && (
        <div className="p-4">
          <ErrorAlert error={chargersQuery.error} title="Nie udało się pobrać listy ładowarek" />
        </div>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-12">
        {/* OSM Map */}
        <div className="relative h-[360px] w-full sm:h-[430px] lg:col-span-8">
          <MapContainer
            center={LONDON_CENTER}
            zoom={11}
            scrollWheelZoom
            className="h-full w-full"
          >
            <TileLayer
              attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
              url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
            />
            <MapClickHandler
              onPickLocation={(loc) => {
                setGeoError(null);
                onUserLocationChange(loc);
              }}
            />

            {chargersQuery.data?.map((charger) => {
              const isHighlighted =
                charger.id === selectedChargerId || charger.id === recommendedChargerId;

              return (
                <Marker
                  key={charger.id}
                  position={[charger.latitude, charger.longitude]}
                  icon={isHighlighted ? highlightedChargerIcon : defaultChargerIcon}
                >
                  <Popup>
                    <div className="min-w-[190px] space-y-1.5 text-xs">
                      <p className="font-bold text-slate-950">{charger.name}</p>
                      <p className="text-slate-600">
                        {charger.district} — {charger.address}
                      </p>
                      {charger.distanceKm !== null && (
                        <p className="font-semibold text-blue-700">
                          Odległość: {charger.distanceKm.toFixed(2)} km
                        </p>
                      )}
                      <button
                        type="button"
                        onClick={() => onSelectCharger(charger.id)}
                        className="mt-1 w-full cursor-pointer bg-blue-700 px-2.5 py-1 font-semibold text-white hover:bg-blue-800"
                      >
                        Wybierz do rezerwacji
                      </button>
                    </div>
                  </Popup>
                </Marker>
              );
            })}

            {userLocation && (
              <Marker
                position={[userLocation.lat, userLocation.lng]}
                icon={userLocationIcon}
              >
                <Popup>
                  <div className="text-xs">
                    <p className="font-bold text-slate-950">Twoja lokalizacja</p>
                    <p className="text-slate-600 tabular-nums">
                      {userLocation.lat.toFixed(4)}, {userLocation.lng.toFixed(4)}
                    </p>
                  </div>
                </Popup>
              </Marker>
            )}
          </MapContainer>
        </div>

        {/* Side charger directory */}
        <div className="flex flex-col border-t border-slate-300 bg-white lg:col-span-4 lg:h-[430px] lg:border-t-0 lg:border-l">
          <div className="flex items-center justify-between border-b border-slate-200 bg-slate-50 px-3.5 py-2 text-xs font-semibold tracking-wider text-slate-600 uppercase">
            <span>Ładowarki ({chargersQuery.data?.length ?? 0})</span>
            {userLocation && <span className="text-blue-700">wg odległości</span>}
          </div>

          {chargersQuery.isPending && (
            <div className="px-3.5">
              <LoadingBlock label="Ładowanie punktów..." />
            </div>
          )}

          {chargersQuery.data && (
            <div className="divide-y divide-slate-200 overflow-y-auto">
              {chargersQuery.data.map((charger) => {
                const isSelected = charger.id === selectedChargerId;
                const isRecommended = charger.id === recommendedChargerId;

                return (
                  <button
                    key={charger.id}
                    type="button"
                    onClick={() => onSelectCharger(charger.id)}
                    className={`flex w-full cursor-pointer items-start justify-between gap-2 px-3.5 py-3 text-left transition-colors ${
                      isSelected
                        ? 'bg-blue-50 ring-2 ring-blue-700 ring-inset'
                        : 'bg-white hover:bg-slate-50'
                    }`}
                  >
                    <div className="min-w-0">
                      <div className="flex flex-wrap items-center gap-1.5">
                        <span className="text-sm font-semibold text-slate-950">{charger.name}</span>
                        {isRecommended && (
                          <span className="bg-blue-700 px-1.5 py-0.5 text-[10px] font-semibold text-white uppercase">
                            Polecana
                          </span>
                        )}
                      </div>
                      <p className="mt-0.5 text-xs text-slate-500">
                        {charger.district} · {charger.address}
                      </p>
                    </div>
                    {charger.distanceKm !== null && (
                      <span className="shrink-0 border border-blue-200 bg-blue-50 px-1.5 py-0.5 text-xs font-semibold text-blue-800 tabular-nums">
                        {charger.distanceKm.toFixed(1)} km
                      </span>
                    )}
                  </button>
                );
              })}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
