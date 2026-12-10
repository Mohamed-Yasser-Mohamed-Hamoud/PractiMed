import { uiDateLocale } from './language.service';

/**
 * Times written by the API arrive in UTC without an offset, so a bare date would be read as local
 * time and sit two hours off in Cairo. Anything without an explicit zone is taken as UTC.
 */
export function serverMoment(value: string): Date {
  const hasZone = /(?:Z|[+-]\d{2}:?\d{2})$/i.test(value);
  return new Date(hasZone ? value : `${value}Z`);
}

/** The moment in the reader's own time: a short date and a short time. */
export function serverMomentText(value: string): string {
  const date = serverMoment(value);
  return Number.isNaN(date.getTime())
    ? value
    : date.toLocaleString(uiDateLocale(), { dateStyle: 'short', timeStyle: 'short' });
}
