import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { renderWithQueryClient } from '../../test/testUtils';
import * as reservationsApi from './api';
import { RecommendedSlotCard } from './RecommendedSlotCard';
import type { RecommendedSlotResponse } from './types';

vi.mock('./api');

describe('RecommendedSlotCard', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders recommended charger with distance and passes draft on book button click', async () => {
    const response: RecommendedSlotResponse = {
      status: 'Available',
      durationHours: 2,
      isForecastStale: false,
      forecastLastSyncedAtUtc: '2026-12-06T12:00:00Z',
      recommendation: {
        startUtc: '2026-12-07T10:00:00Z',
        endUtc: '2026-12-07T12:00:00Z',
        averageCleanEnergyPercent: 84.25,
        suggestedCharger: {
          id: '20000000-0000-0000-0000-000000000001',
          name: 'Westminster Whitehall Hub',
          district: 'Westminster',
          address: '45 Whitehall, London SW1A 2BX',
          latitude: 51.5045,
          longitude: -0.126,
          distanceKm: 0.42,
        },
        otherAvailableChargers: [
          {
            id: '20000000-0000-0000-0000-000000000002',
            name: 'Camden Lock Eco Charge',
            district: 'Camden',
            address: '54 Chalk Farm Rd, London NW1 8AN',
            latitude: 51.5413,
            longitude: -0.1462,
            distanceKm: 4.15,
          },
        ],
      },
    };

    vi.mocked(reservationsApi.fetchRecommendedSlot).mockResolvedValueOnce(response);
    const onApply = vi.fn();
    const user = userEvent.setup();

    renderWithQueryClient(
      <RecommendedSlotCard
        durationHours={2}
        userLocation={{ lat: 51.508, lng: -0.1281 }}
        onApplyRecommendation={onApply}
      />,
    );

    expect(await screen.findByText('Westminster Whitehall Hub')).toBeInTheDocument();
    expect(screen.getByText('84.25%')).toBeInTheDocument();
    expect(screen.getByText('0.42 km')).toBeInTheDocument();
    expect(screen.getByText(/Camden Lock Eco Charge \(4\.2 km\)/)).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /Zarezerwuj ten termin/i }));

    expect(onApply).toHaveBeenCalledWith({
      chargerId: '20000000-0000-0000-0000-000000000001',
      startUtc: '2026-12-07T10:00:00Z',
      durationHours: 2,
    });
  });

  it('shows clear message when no available slots exist', async () => {
    const response: RecommendedSlotResponse = {
      status: 'NoAvailableSlots',
      durationHours: 3,
      isForecastStale: false,
      forecastLastSyncedAtUtc: '2026-12-06T12:00:00Z',
      recommendation: null,
    };

    vi.mocked(reservationsApi.fetchRecommendedSlot).mockResolvedValueOnce(response);

    renderWithQueryClient(
      <RecommendedSlotCard
        durationHours={3}
        userLocation={null}
        onApplyRecommendation={vi.fn()}
      />,
    );

    expect(await screen.findByText(/Wszystkie ładowarki są już zajęte/i)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Zarezerwuj ten termin/i })).not.toBeInTheDocument();
  });
});
