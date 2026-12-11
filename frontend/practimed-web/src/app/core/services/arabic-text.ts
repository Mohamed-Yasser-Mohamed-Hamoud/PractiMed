/**
 * Durations are typed by the facility as free text, so «2 شهر» reached the cards. A number glued to
 * a unit is said properly here instead: «شهرين» for two, «٣ أشهر» for three to ten, and so on.
 * Anything that is not a bare number and a unit is left exactly as the facility wrote it.
 */
import { uiDateLocale } from './language.service';

const NUM = (value: number): string => value.toLocaleString('ar-EG');

const MONTHS = /شهر|شهور|أشهر|اشهر/;
const DAYS = /يوم|أيام|ايام/;
const WEEKS = /أسبوع|اسبوع|أسابيع|اسابيع/;
const YEARS = /سنة|سنوات|سنه/;

export function arabicDuration(text: string | null | undefined): string {
  const value = (text ?? '').trim();
  if (!value) {
    return '';
  }

  const match = value.match(/^(\d+)\s*([^\d\s]+)\s*$/);
  if (!match) {
    return value;
  }

  const count = Number(match[1]);
  const unit = match[2];
  if (!Number.isFinite(count) || count <= 0) {
    return value;
  }

  if (MONTHS.test(unit)) {
    if (count === 1) return 'شهر واحد';
    if (count === 2) return 'شهرين';
    return count <= 10 ? `${NUM(count)} أشهر` : `${NUM(count)} شهراً`;
  }
  if (DAYS.test(unit)) {
    if (count === 1) return 'يوم واحد';
    if (count === 2) return 'يومين';
    return count <= 10 ? `${NUM(count)} أيام` : `${NUM(count)} يوماً`;
  }
  if (WEEKS.test(unit)) {
    if (count === 1) return 'أسبوع واحد';
    if (count === 2) return 'أسبوعين';
    return count <= 10 ? `${NUM(count)} أسابيع` : `${NUM(count)} أسبوعاً`;
  }
  if (YEARS.test(unit)) {
    if (count === 1) return 'سنة واحدة';
    if (count === 2) return 'سنتين';
    return count <= 10 ? `${NUM(count)} سنوات` : `${NUM(count)} سنة`;
  }

  return value;
}

/**
 * A course price in Egyptian pounds, or null when the course predates the price field. The pages
 * say «غير محدد» in that case instead of a zero that would read as a free course.
 */
export function egpPrice(value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return '';
  }
  const locale = uiDateLocale() === 'en-GB' ? 'en-GB' : 'ar-EG';
  const amount = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 }).format(value);
  return `${amount} جنيه`;
}
