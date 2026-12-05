import axios from 'axios';

export interface ProblemDetails {
  status?: number;
  title?: string;
  detail?: string;
  errorCode?: string;
  errors?: Record<string, string[]>;
}

export interface ParsedApiError {
  message: string;
  fieldErrors: string[];
  errorCode?: string;
  status?: number;
}

const ERROR_CODE_MESSAGES: Record<string, string> = {
  reservation_overlap:
    'Wybrana ładowarka jest już zajęta w tym terminie. Wybierz inną godzinę lub inną ładowarkę.',
  reservation_cannot_be_cancelled:
    'Tej rezerwacji nie można anulować — została już rozpoczęta lub wcześniej anulowana.',
  charger_not_found: 'Nie znaleziono wybranej ładowarki.',
  reservation_not_found: 'Nie znaleziono wskazanej rezerwacji.',
  invalid_reservation: 'Podane parametry rezerwacji są nieprawidłowe.',
  invalid_charging_duration: 'Czas ładowania musi mieścić się w przedziale od 1 do 6 pełnych godzin.',
  optimal_window_not_found:
    'Brak ciągłego okna prognozy dla wybranego czasu ładowania w najbliższych 48 godzinach.',
  energy_mix_unavailable:
    'Dane o miksie energetycznym UK są chwilowo niedostępne. Spróbuj ponownie za chwilę.',
  validation_failed: 'Popraw zaznaczone dane w formularzu.',
  invalid_request: 'Żądanie zawiera nieprawidłowy format danych.',
  internal_server_error: 'Wystąpił nieoczekiwany błąd po stronie serwera.',
};

export function parseApiError(error: unknown): ParsedApiError {
  if (axios.isAxiosError<ProblemDetails>(error)) {
    if (!error.response) {
      return {
        message: 'Nie udało się połączyć z serwerem API. Sprawdź, czy backend jest uruchomiony.',
        fieldErrors: [],
      };
    }

    const { status, data } = error.response;
    const problem = data && typeof data === 'object' ? data : undefined;
    const errorCode = problem?.errorCode;

    const fieldErrors = problem?.errors
      ? Object.values(problem.errors)
          .flat()
          .filter((msg): msg is string => typeof msg === 'string' && msg.trim().length > 0)
      : [];

    const mappedMessage = errorCode ? ERROR_CODE_MESSAGES[errorCode] : undefined;
    const fallbackMessage =
      problem?.detail?.trim() ||
      problem?.title?.trim() ||
      `Żądanie zakończyło się błędem (HTTP ${status}).`;

    return {
      message: mappedMessage ?? fallbackMessage,
      fieldErrors,
      errorCode,
      status,
    };
  }

  if (error instanceof Error && error.message.trim().length > 0) {
    return {
      message: error.message,
      fieldErrors: [],
    };
  }

  return {
    message: 'Wystąpił nieoczekiwany błąd.',
    fieldErrors: [],
  };
}

