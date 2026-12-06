import { httpClient } from '../../api/httpClient';
import type {
  Charger,
  CreateReservationPayload,
  GeoLocation,
  GetReservationsParams,
  RecommendedSlotResponse,
  Reservation,
} from './types';

export async function fetchChargers(location: GeoLocation | null): Promise<Charger[]> {
  const params = location ? { userLat: location.lat, userLng: location.lng } : undefined;
  const { data } = await httpClient.get<Charger[]>('/api/chargers', { params });
  return data;
}

export async function fetchRecommendedSlot(
  durationHours: number,
  location: GeoLocation | null,
): Promise<RecommendedSlotResponse> {
  const params: Record<string, number> = { durationHours };
  if (location) {
    params.userLat = location.lat;
    params.userLng = location.lng;
  }

  const { data } = await httpClient.get<RecommendedSlotResponse>(
    '/api/reservations/recommended-slot',
    { params },
  );
  return data;
}

export async function fetchReservations(params?: GetReservationsParams): Promise<Reservation[]> {
  const { data } = await httpClient.get<Reservation[]>('/api/reservations', { params });
  return data;
}

export async function createReservation(payload: CreateReservationPayload): Promise<Reservation> {
  const { data } = await httpClient.post<Reservation>('/api/reservations', payload);
  return data;
}

export async function cancelReservation(id: string): Promise<Reservation> {
  const { data } = await httpClient.delete<Reservation>(`/api/reservations/${id}`);
  return data;
}
