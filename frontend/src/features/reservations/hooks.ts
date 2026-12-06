import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  cancelReservation,
  createReservation,
  fetchChargers,
  fetchRecommendedSlot,
  fetchReservations,
} from './api';
import type { CreateReservationPayload, GeoLocation, GetReservationsParams } from './types';

export const reservationKeys = {
  chargers: (location: GeoLocation | null) =>
    ['chargers', location?.lat ?? null, location?.lng ?? null] as const,
  recommendedAll: ['recommended-slot'] as const,
  recommendedSlot: (durationHours: number, location: GeoLocation | null) =>
    ['recommended-slot', durationHours, location?.lat ?? null, location?.lng ?? null] as const,
  reservationsAll: ['reservations'] as const,
  reservations: (params?: GetReservationsParams) => ['reservations', params ?? {}] as const,
};

export function useChargers(location: GeoLocation | null) {
  return useQuery({
    queryKey: reservationKeys.chargers(location),
    queryFn: () => fetchChargers(location),
    staleTime: 60_000,
  });
}

export function useRecommendedSlot(durationHours: number, location: GeoLocation | null) {
  return useQuery({
    queryKey: reservationKeys.recommendedSlot(durationHours, location),
    queryFn: () => fetchRecommendedSlot(durationHours, location),
    staleTime: 60_000,
  });
}

export function useReservations(params?: GetReservationsParams) {
  return useQuery({
    queryKey: reservationKeys.reservations(params),
    queryFn: () => fetchReservations(params),
    staleTime: 30_000,
  });
}

export function useCreateReservation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateReservationPayload) => createReservation(payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: reservationKeys.reservationsAll });
      void queryClient.invalidateQueries({ queryKey: reservationKeys.recommendedAll });
    },
  });
}

export function useCancelReservation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => cancelReservation(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: reservationKeys.reservationsAll });
      void queryClient.invalidateQueries({ queryKey: reservationKeys.recommendedAll });
    },
  });
}
