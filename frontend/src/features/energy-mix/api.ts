import { httpClient } from '../../api/httpClient';
import type { EnergyMixForecastResponse, OptimalWindowResponse } from './types';

export async function fetchEnergyMixForecast(): Promise<EnergyMixForecastResponse> {
  const { data } = await httpClient.get<EnergyMixForecastResponse>('/api/energy-mix/forecast');
  return data;
}

export async function fetchOptimalWindow(durationHours: number): Promise<OptimalWindowResponse> {
  const { data } = await httpClient.get<OptimalWindowResponse>('/api/energy-mix/optimal-window', {
    params: { durationHours },
  });
  return data;
}
