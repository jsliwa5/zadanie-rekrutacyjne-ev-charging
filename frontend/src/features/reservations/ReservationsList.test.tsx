import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { renderWithQueryClient } from '../../test/testUtils';
import * as reservationsApi from './api';
import { ReservationsList } from './ReservationsList';
import type { Reservation } from './types';

vi.mock('./api');

describe('ReservationsList', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(reservationsApi.fetchChargers).mockResolvedValue([]);
  });

  it('cancels a future active reservation via DELETE when Cancel button is clicked', async () => {
    const now = Date.now();
    const futureReservation: Reservation = {
      id: '30000000-0000-0000-0000-000000000010',
      chargerId: '20000000-0000-0000-0000-000000000001',
      chargerName: 'Westminster Whitehall Hub',
      chargerDistrict: 'Westminster',
      startUtc: new Date(now + 4 * 3_600_000).toISOString(),
      endUtc: new Date(now + 6 * 3_600_000).toISOString(),
      durationHours: 2,
      status: 'Active',
      createdAtUtc: new Date(now - 3_600_000).toISOString(),
      cancelledAtUtc: null,
    };

    vi.mocked(reservationsApi.fetchReservations).mockResolvedValue([futureReservation]);
    vi.mocked(reservationsApi.cancelReservation).mockResolvedValueOnce({
      ...futureReservation,
      status: 'Cancelled',
      cancelledAtUtc: new Date().toISOString(),
    });

    const user = userEvent.setup();

    renderWithQueryClient(<ReservationsList userLocation={null} />);

    expect(await screen.findByText('Westminster Whitehall Hub')).toBeInTheDocument();
    expect(screen.getByText('Aktywna')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /Anuluj/i }));

    await waitFor(() => {
      expect(reservationsApi.cancelReservation).toHaveBeenCalledWith(futureReservation.id);
    });
  });

  it('hides Cancel button for already-started and cancelled reservations', async () => {
    const now = Date.now();
    const inProgressReservation: Reservation = {
      id: '30000000-0000-0000-0000-000000000011',
      chargerId: '20000000-0000-0000-0000-000000000001',
      chargerName: 'Westminster Whitehall Hub',
      chargerDistrict: 'Westminster',
      startUtc: new Date(now - 30 * 60_000).toISOString(),
      endUtc: new Date(now + 90 * 60_000).toISOString(),
      durationHours: 2,
      status: 'Active',
      createdAtUtc: new Date(now - 2 * 3_600_000).toISOString(),
      cancelledAtUtc: null,
    };

    const cancelledReservation: Reservation = {
      id: '30000000-0000-0000-0000-000000000012',
      chargerId: '20000000-0000-0000-0000-000000000002',
      chargerName: 'Camden Lock Eco Charge',
      chargerDistrict: 'Camden',
      startUtc: new Date(now + 5 * 3_600_000).toISOString(),
      endUtc: new Date(now + 7 * 3_600_000).toISOString(),
      durationHours: 2,
      status: 'Cancelled',
      createdAtUtc: new Date(now - 3_600_000).toISOString(),
      cancelledAtUtc: new Date(now - 10 * 60_000).toISOString(),
    };

    vi.mocked(reservationsApi.fetchReservations).mockResolvedValue([
      inProgressReservation,
      cancelledReservation,
    ]);

    renderWithQueryClient(<ReservationsList userLocation={null} />);

    const rows = await screen.findAllByRole('row');
    // Header row + 2 data rows
    expect(rows).toHaveLength(3);
    expect(within(rows[1]).getByText('W trakcie')).toBeInTheDocument();
    expect(within(rows[2]).getByText('Anulowana')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Anuluj/i })).not.toBeInTheDocument();
  });
});
