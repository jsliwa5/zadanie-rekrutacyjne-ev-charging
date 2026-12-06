export interface GeoLocation {
  lat: number;
  lng: number;
}

export interface Charger {
  id: string;
  name: string;
  district: string;
  address: string;
  latitude: number;
  longitude: number;
  distanceKm: number | null;
}

export type RecommendedSlotStatus = 'Available' | 'NoForecastWindows' | 'NoAvailableSlots';

export interface RecommendedWindow {
  startUtc: string;
  endUtc: string;
  averageCleanEnergyPercent: number;
  suggestedCharger: Charger;
  otherAvailableChargers: Charger[];
}

export interface RecommendedSlotResponse {
  status: RecommendedSlotStatus;
  durationHours: number;
  recommendation: RecommendedWindow | null;
  isForecastStale: boolean;
  forecastLastSyncedAtUtc: string | null;
}

export type ReservationStatus = 'Active' | 'Cancelled';

export interface Reservation {
  id: string;
  chargerId: string;
  chargerName: string;
  chargerDistrict: string;
  startUtc: string;
  endUtc: string;
  durationHours: number;
  status: ReservationStatus;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
}

export interface CreateReservationPayload {
  chargerId: string;
  startUtc: string;
  durationHours: number;
}

export interface GetReservationsParams {
  chargerId?: string;
  status?: ReservationStatus;
  fromUtc?: string;
  toUtc?: string;
}

export interface ReservationFormDraft {
  chargerId?: string;
  startUtc?: string;
  durationHours?: number;
}
