import { useQuery } from '@tanstack/react-query';
import { fetchEnergyMixForecast, fetchOptimalWindow } from './api';

export const energyMixKeys = {
  all: ['energy-mix'] as const,
  forecast: () => [...energyMixKeys.all, 'forecast'] as const,
  optimalWindow: (durationHours: number) =>
    [...energyMixKeys.all, 'optimal-window', durationHours] as const,
};

export function useEnergyMixForecast() {
  return useQuery({
    queryKey: energyMixKeys.forecast(),
    queryFn: fetchEnergyMixForecast,
    staleTime: 5 * 60_000,
  });
}

export function useOptimalWindow(durationHours: number) {
  return useQuery({
    queryKey: energyMixKeys.optimalWindow(durationHours),
    queryFn: () => fetchOptimalWindow(durationHours),
    staleTime: 5 * 60_000,
  });
}
