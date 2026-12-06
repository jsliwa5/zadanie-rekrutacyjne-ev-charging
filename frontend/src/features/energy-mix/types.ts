export interface EnergyMixBreakdown {
  biomass: number;
  coal: number;
  imports: number;
  gas: number;
  nuclear: number;
  other: number;
  hydro: number;
  solar: number;
  wind: number;
}

export interface DailyEnergyMix {
  date: string;
  averageMix: EnergyMixBreakdown | null;
  cleanEnergyPercent: number | null;
  slotsCount: number;
  expectedSlotsCount: number;
  isComplete: boolean;
}

export interface EnergyMixForecastResponse {
  days: DailyEnergyMix[];
  isStale: boolean;
  lastSyncedAtUtc: string | null;
}

export interface OptimalWindowResponse {
  startUtc: string;
  endUtc: string;
  durationHours: number;
  averageCleanEnergyPercent: number;
  isStale: boolean;
  lastSyncedAtUtc: string | null;
}
