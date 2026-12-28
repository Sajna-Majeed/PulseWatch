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
