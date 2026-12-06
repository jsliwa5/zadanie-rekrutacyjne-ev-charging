import { fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AxiosError, AxiosHeaders } from 'axios';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { ProblemDetails } from '../../api/apiError';
import {
  localDateTimeToUtcIso,
  toLocalDateInputValue,
  utcIsoToLocalDateAndTime,
} from '../../lib/dateTime';
import { renderWithQueryClient } from '../../test/testUtils';
import * as reservationsApi from './api';
import { CreateReservationForm } from './CreateReservationForm';
import type { Charger, Reservation } from './types';

vi.mock('./api');

const mockChargers: Charger[] = [
  {
    id: '20000000-0000-0000-0000-000000000001',
    name: 'Westminster Whitehall Hub',
    district: 'Westminster',
    address: '45 Whitehall, London SW1A 2BX',
    latitude: 51.5045,
    longitude: -0.126,
    distanceKm: null,
  },
  {
    id: '20000000-0000-0000-0000-000000000002',
    name: 'Camden Lock Eco Charge',
    district: 'Camden',
    address: '54 Chalk Farm Rd, London NW1 8AN',
    latitude: 51.5413,
    longitude: -0.1462,
    distanceKm: null,
  },
];

function getTomorrowLocalDate(): string {
  const tomorrow = new Date();
  tomorrow.setDate(tomorrow.getDate() + 1);
  return toLocalDateInputValue(tomorrow);
}

describe('CreateReservationForm', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(reservationsApi.fetchChargers).mockResolvedValue(mockChargers);
  });

  it('submits reservation payload in UTC and displays confirmation banner', async () => {
    const tomorrowDate = getTomorrowLocalDate();
    const expectedStartUtc = localDateTimeToUtcIso(tomorrowDate, '14:30');
    const expectedEndUtc = new Date(
      new Date(expectedStartUtc).getTime() + 3 * 3_600_000,
    ).toISOString();

    const created: Reservation = {
      id: '30000000-0000-0000-0000-000000000001',
      chargerId: mockChargers[1].id,
      chargerName: mockChargers[1].name,
      chargerDistrict: mockChargers[1].district,
      startUtc: expectedStartUtc,
      endUtc: expectedEndUtc,
      durationHours: 3,
      status: 'Active',
      createdAtUtc: new Date().toISOString(),
      cancelledAtUtc: null,
    };

    vi.mocked(reservationsApi.createReservation).mockResolvedValueOnce(created);
    const onCreated = vi.fn();
    const user = userEvent.setup();

    renderWithQueryClient(
      <CreateReservationForm
        userLocation={null}
        draft={null}
        draftVersion={0}
        onChargerChange={vi.fn()}
        onCreated={onCreated}
      />,
    );

    const chargerSelect = await screen.findByLabelText(/Ładowarka/i);
    await waitFor(() => expect(chargerSelect).toHaveValue(mockChargers[0].id));

    await user.selectOptions(chargerSelect, mockChargers[1].id);
    fireEvent.change(screen.getByLabelText(/Data rozpoczęcia/i), {
      target: { value: tomorrowDate },
    });
    await user.selectOptions(screen.getByLabelText(/Godzina startu/i), '14:30');
    await user.click(screen.getByRole('button', { name: '3 h' }));
    await user.click(screen.getByRole('button', { name: /Zarezerwuj ładowarkę/i }));

    await waitFor(() => {
      expect(reservationsApi.createReservation).toHaveBeenCalledWith({
        chargerId: mockChargers[1].id,
        startUtc: expectedStartUtc,
        durationHours: 3,
      });
    });

    expect(await screen.findByText('Rezerwacja utworzona')).toBeInTheDocument();
    expect(onCreated).toHaveBeenCalledWith(created);
  });

  it('displays clear Polish error message when API rejects with 409 overlap conflict', async () => {
    const tomorrowDate = getTomorrowLocalDate();
    const conflictError = new AxiosError<ProblemDetails>(
      'Conflict',
      'ERR_BAD_REQUEST',
      undefined,
      undefined,
      {
        status: 409,
        statusText: 'Conflict',
        headers: new AxiosHeaders(),
        config: { headers: new AxiosHeaders() },
        data: {
          status: 409,
          title: 'Conflict',
          errorCode: 'reservation_overlap',
          detail: 'Charger is already reserved during an overlapping time slot.',
        },
      },
    );

    vi.mocked(reservationsApi.createReservation).mockRejectedValueOnce(conflictError);
    const user = userEvent.setup();

    renderWithQueryClient(
      <CreateReservationForm
        userLocation={null}
        draft={null}
        draftVersion={0}
        onChargerChange={vi.fn()}
      />,
    );

    const chargerSelect = await screen.findByLabelText(/Ładowarka/i);
    await waitFor(() => expect(chargerSelect).toHaveValue(mockChargers[0].id));

    fireEvent.change(screen.getByLabelText(/Data rozpoczęcia/i), {
      target: { value: tomorrowDate },
    });
    await user.selectOptions(screen.getByLabelText(/Godzina startu/i), '12:00');
    await user.click(screen.getByRole('button', { name: /Zarezerwuj ładowarkę/i }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/ładowarka jest już zajęta w tym terminie/i);
  });

  it('prefills charger, date, time, and duration when external draft updates', async () => {
    const tomorrowDate = getTomorrowLocalDate();
    const draftStartUtc = localDateTimeToUtcIso(tomorrowDate, '16:30');
    const expectedLocal = utcIsoToLocalDateAndTime(draftStartUtc);

    const { rerender } = renderWithQueryClient(
      <CreateReservationForm
        userLocation={null}
        draft={null}
        draftVersion={0}
        onChargerChange={vi.fn()}
      />,
    );

    const chargerSelect = await screen.findByLabelText(/Ładowarka/i);
    await waitFor(() => expect(chargerSelect).toHaveValue(mockChargers[0].id));

    rerender(
      <CreateReservationForm
        userLocation={null}
        draft={{
          chargerId: mockChargers[1].id,
          startUtc: draftStartUtc,
          durationHours: 4,
        }}
        draftVersion={1}
        onChargerChange={vi.fn()}
      />,
    );

    expect(chargerSelect).toHaveValue(mockChargers[1].id);
    expect(screen.getByLabelText(/Data rozpoczęcia/i)).toHaveValue(expectedLocal.date);
    expect(screen.getByLabelText(/Godzina startu/i)).toHaveValue(expectedLocal.time);
    expect(screen.getByRole('button', { name: '4 h' })).toHaveAttribute('aria-pressed', 'true');
  });
});
