import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AxiosError, AxiosHeaders } from 'axios';
import type { ReactNode } from 'react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { ProblemDetails } from '../../api/apiError';
import { renderWithQueryClient } from '../../test/testUtils';
import * as energyMixApi from './api';
import { EnergyMixSection } from './EnergyMixSection';
import type { EnergyMixForecastResponse } from './types';

vi.mock('./api');

vi.mock('recharts', async (importOriginal) => {
  const actual = await importOriginal<typeof import('recharts')>();
  return {
    ...actual,
    ResponsiveContainer: ({ children }: { children: ReactNode }) => (
      <div data-testid="chart-container">{children}</div>
    ),
  };
});

const fullMix = {
  biomass: 5,
  coal: 0,
  imports: 5,
  gas: 30,
  nuclear: 15,
  other: 0,
  hydro: 5,
  solar: 10,
  wind: 30,
};

describe('EnergyMixSection', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('highlights the cleanest day and switches fuel breakdown on day click', async () => {
    const forecast: EnergyMixForecastResponse = {
      isStale: false,
      lastSyncedAtUtc: '2026-12-06T12:00:00Z',
      days: [
        {
          date: '2026-12-06',
          averageMix: { ...fullMix, wind: 20, gas: 40 },
          cleanEnergyPercent: 55.0,
          slotsCount: 48,
          expectedSlotsCount: 48,
          isComplete: true,
        },
        {
          date: '2026-12-07',
          averageMix: { ...fullMix, wind: 45, gas: 15 },
          cleanEnergyPercent: 80.0,
          slotsCount: 48,
          expectedSlotsCount: 48,
          isComplete: true,
        },
        {
          date: '2026-12-08',
          averageMix: fullMix,
          cleanEnergyPercent: 65.0,
          slotsCount: 48,
          expectedSlotsCount: 48,
          isComplete: true,
        },
      ],
    };

    vi.mocked(energyMixApi.fetchEnergyMixForecast).mockResolvedValueOnce(forecast);
    const user = userEvent.setup();

    renderWithQueryClient(<EnergyMixSection />);

    const dayButtons = await screen.findAllByRole('button', { pressed: undefined });
    const tomorrowButton = dayButtons.find((btn) => within(btn).queryByText('Jutro'));
    expect(tomorrowButton).toBeDefined();
    expect(within(tomorrowButton!).getByText('Najczystszy')).toBeInTheDocument();

    // Initially Today (wind 20.00%) is selected; clicking Tomorrow switches table to wind 45.00%.
    expect(screen.getByText('20.00%')).toBeInTheDocument();
    await user.click(tomorrowButton!);
    expect(screen.getByText('45.00%')).toBeInTheDocument();
  });

  it('handles partial day and missing day data gracefully without misleading zeros', async () => {
    const forecast: EnergyMixForecastResponse = {
      isStale: false,
      lastSyncedAtUtc: '2026-12-06T12:00:00Z',
      days: [
        {
          date: '2026-12-06',
          averageMix: fullMix,
          cleanEnergyPercent: 65.0,
          slotsCount: 48,
          expectedSlotsCount: 48,
          isComplete: true,
        },
        {
          date: '2026-12-07',
          averageMix: fullMix,
          cleanEnergyPercent: 65.0,
          slotsCount: 32,
          expectedSlotsCount: 48,
          isComplete: false,
        },
        {
          date: '2026-12-08',
          averageMix: null,
          cleanEnergyPercent: null,
          slotsCount: 0,
          expectedSlotsCount: 48,
          isComplete: false,
        },
      ],
    };

    vi.mocked(energyMixApi.fetchEnergyMixForecast).mockResolvedValueOnce(forecast);
    const user = userEvent.setup();

    renderWithQueryClient(<EnergyMixSection />);

    expect(await screen.findByText('Niepełny dzień')).toBeInTheDocument();
    expect(screen.getByText('32')).toBeInTheDocument();
    expect(screen.getByText('Brak danych prognozy')).toBeInTheDocument();

    const dayAfterButton = screen
      .getAllByRole('button')
      .find((btn) => within(btn).queryByText('Pojutrze'));
    await user.click(dayAfterButton!);

    expect(screen.getByText(/API nie zwróciło jeszcze slotów prognozy/i)).toBeInTheDocument();
  });

  it('shows stale cache warning and displays friendly error on 503 API outage', async () => {
    const staleForecast: EnergyMixForecastResponse = {
      isStale: true,
      lastSyncedAtUtc: '2026-12-06T11:00:00Z',
      days: [
        {
          date: '2026-12-06',
          averageMix: fullMix,
          cleanEnergyPercent: 65.0,
          slotsCount: 48,
          expectedSlotsCount: 48,
          isComplete: true,
        },
      ],
    };

    vi.mocked(energyMixApi.fetchEnergyMixForecast).mockResolvedValueOnce(staleForecast);

    const { unmount } = renderWithQueryClient(<EnergyMixSection />);
    expect(await screen.findByText(/dane z cache'u/i)).toBeInTheDocument();
    unmount();

    const api503 = new AxiosError<ProblemDetails>('Unavailable', 'ERR_BAD_RESPONSE', undefined, undefined, {
      status: 503,
      statusText: 'Service Unavailable',
      headers: new AxiosHeaders(),
      config: { headers: new AxiosHeaders() },
      data: { status: 503, errorCode: 'energy_mix_unavailable' },
    });
    vi.mocked(energyMixApi.fetchEnergyMixForecast).mockRejectedValueOnce(api503);

    renderWithQueryClient(<EnergyMixSection />);
    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/chwilowo niedostępne/i);
  });
});
