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

/**
 * Detail lines carry dates the API wrote as 2026-10-12. They are read here as the same short local
 * date the rest of the panel uses, so no raw date shape is left on an Arabic page.
 */
export function arabicDates(text: string): string {
  return text.replace(/\d{4}-\d{2}-\d{2}/g, (match) => {
    const date = serverMoment(match);
    return Number.isNaN(date.getTime()) ? match : date.toLocaleDateString(uiDateLocale());
  });
}
