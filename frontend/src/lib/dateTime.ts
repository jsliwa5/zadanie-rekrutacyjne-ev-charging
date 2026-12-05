export const MAX_RESERVATION_ADVANCE_DAYS = 14;

export const HALF_HOUR_SLOTS: readonly string[] = Array.from({ length: 48 }, (_, index) => {
  const hours = String(Math.floor(index / 2)).padStart(2, '0');
  const minutes = index % 2 === 0 ? '00' : '30';
  return `${hours}:${minutes}`;
});

function pad2(value: number): string {
  return String(value).padStart(2, '0');
}

export function toLocalDateInputValue(date: Date): string {
  return `${date.getFullYear()}-${pad2(date.getMonth() + 1)}-${pad2(date.getDate())}`;
}

export function toLocalTimeSlotValue(date: Date): string {
  return `${pad2(date.getHours())}:${pad2(date.getMinutes())}`;
}

export function localDateTimeToUtcIso(dateStr: string, timeStr: string): string {
  const [year, month, day] = dateStr.split('-').map(Number);
  const [hour, minute] = timeStr.split(':').map(Number);
  const localDate = new Date(year, month - 1, day, hour, minute, 0, 0);
  return localDate.toISOString();
}

export function utcIsoToLocalDateAndTime(isoUtc: string): { date: string; time: string } {
  const date = new Date(isoUtc);
  return {
    date: toLocalDateInputValue(date),
    time: toLocalTimeSlotValue(date),
  };
}

export function getNextHalfHourSlot(now: Date = new Date()): { date: string; time: string } {
  const next = new Date(now.getTime());
  next.setSeconds(0, 0);

  const minutes = next.getMinutes();
  if (minutes === 0 && now.getSeconds() === 0 && now.getMilliseconds() === 0) {
    // Already aligned to :00
  } else if (minutes < 30) {
    next.setMinutes(30);
  } else if (minutes === 30 && now.getSeconds() === 0 && now.getMilliseconds() === 0) {
    // Already aligned to :30
  } else {
    next.setHours(next.getHours() + 1, 0, 0, 0);
  }

  return {
    date: toLocalDateInputValue(next),
    time: toLocalTimeSlotValue(next),
  };
}

export function getMaxReservationDateInputValue(now: Date = new Date()): string {
  const maxDate = new Date(now.getTime());
  maxDate.setDate(maxDate.getDate() + MAX_RESERVATION_ADVANCE_DAYS);
  return toLocalDateInputValue(maxDate);
}

const shortDateFormatter = new Intl.DateTimeFormat('pl-PL', {
  day: '2-digit',
  month: 'short',
});

const weekdayDateFormatter = new Intl.DateTimeFormat('pl-PL', {
  weekday: 'short',
  day: '2-digit',
  month: 'short',
});

const timeFormatter = new Intl.DateTimeFormat('pl-PL', {
  hour: '2-digit',
  minute: '2-digit',
});

export function formatDateTimeRange(startUtc: string, endUtc: string): string {
  const start = new Date(startUtc);
  const end = new Date(endUtc);
  const sameDay = toLocalDateInputValue(start) === toLocalDateInputValue(end);

  if (sameDay) {
    return `${shortDateFormatter.format(start)}, ${timeFormatter.format(start)} – ${timeFormatter.format(end)}`;
  }

  return `${shortDateFormatter.format(start)} ${timeFormatter.format(start)} – ${shortDateFormatter.format(end)} ${timeFormatter.format(end)}`;
}

export function formatIsoDateOnly(dateOnly: string): string {
  const [year, month, day] = dateOnly.split('-').map(Number);
  const date = new Date(year, month - 1, day);
  return weekdayDateFormatter.format(date);
}

export function formatTimeOnly(isoUtc: string): string {
  return timeFormatter.format(new Date(isoUtc));
}

export function getLocalTimeZoneLabel(): string {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
  } catch {
    return 'czas lokalny';
  }
}

