import { LookbackHours } from '../models/metric';

export function rangeFromLookback(hours: LookbackHours, now = new Date()): { fromUtc: string; toUtc: string } {
  const toUtc = new Date(now.getTime() + 60_000);
  const fromUtc = new Date(toUtc.getTime() - hours * 60 * 60 * 1000);
  return {
    fromUtc: fromUtc.toISOString(),
    toUtc: toUtc.toISOString()
  };
}

export function formatUtc(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }

  return `${new Date(value).toISOString().slice(0, 19).replace('T', ' ')} UTC`;
}

export function toUtcInputValue(value: string): string {
  return new Date(value).toISOString().slice(0, 16);
}

export function fromUtcInputValue(value: string): string | null {
  if (!value) {
    return null;
  }

  const parsed = new Date(`${value}:00.000Z`);
  return Number.isNaN(parsed.getTime()) ? null : parsed.toISOString();
}

export function validateUtcRange(fromUtc: string, toUtc: string): string | null {
  const from = new Date(fromUtc).getTime();
  const to = new Date(toUtc).getTime();
  if (Number.isNaN(from) || Number.isNaN(to)) {
    return 'Enter a valid UTC start and end time.';
  }
  if (from >= to) {
    return 'The start of the range must be earlier than the end.';
  }
  if (to - from > 7 * 24 * 60 * 60 * 1000) {
    return 'The requested range cannot exceed 7 days.';
  }
  return null;
}
