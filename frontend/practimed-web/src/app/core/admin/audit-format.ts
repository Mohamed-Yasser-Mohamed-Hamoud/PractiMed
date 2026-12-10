import { uiDateLocale } from '../services/language.service';

/**
 * The audit log stores one short technical line per action, written by the API. The panel is Arabic,
 * so the line is read here and said in words: field names in Arabic, status values translated, and
 * every timestamp shown as a normal date instead of an ISO string.
 */

const TARGET_LABELS: Record<string, string> = {
  facility: 'منشأة',
  article: 'مقال',
  payment: 'دفعة',
  user: 'حساب',
  admin: 'مدير',
  settings: 'إعدادات'
};

/** Values the API writes as enum names, said in Arabic. Gold and Free stay as they are: brand names. */
const WORDS: [RegExp, string][] = [
  [/\bApproval status\b/g, 'حالة الاعتماد'],
  [/\bPending\b/g, 'قيد المراجعة'],
  [/\bApproved\b/g, 'معتمدة'],
  [/\bRejected\b/g, 'مرفوضة'],
  [/\bSuspended\b/g, 'إيقاف'],
  [/\bReactivated\b/g, 'إعادة تفعيل'],
  [/\bfacility row\(s\)\b/g, 'منشأة'],
  [/\bfacility\b/g, 'المنشأة'],
  [/\bref\b/g, 'المرجع'],
  [/\breason:\s*/g, 'السبب: '],
  [/\bstart\b/g, 'تبدأ'],
  [/\bexpiry\b/g, 'تنتهي'],
  [/\bGold until\b/g, 'Gold حتى'],
  [/\bprice\b/g, 'السعر'],
  [/\bwallet set\b/g, 'المحفظة محددة'],
  [/\bwallet unset\b/g, 'المحفظة غير محددة'],
  [/\bunset\b/g, 'غير محدد'],
  [/\bdays\b/g, 'المدة'],
  [/\bPermissions set to:\s*/g, 'الصلاحيات: '],
  [/\bcreated with permissions:\s*/g, 'أُنشئ بصلاحيات: '],
  [/\bAccount reactivated\.?/g, 'تم تفعيل الحساب.'],
  [/\bAccount deactivated\.?/g, 'تم تعطيل الحساب.'],
  [/\bPassword reset with the operator recovery key\.?/g, 'تم تغيير كلمة المرور بمفتاح الاستعادة.'],
  [/\bDeleted account\s+/g, 'حُذف الحساب '],
  [/\bwith\s+(\d+)\s+منشأة/g, 'ومعه $1 منشأة'],
  [/\bInitial Super Admin provisioned for\s+/g, 'تهيئة المدير الأعلى للحساب '],
  [/\s*->\s*/g, ' إلى ']
];

/** The action names the API writes, said in Arabic. */
const ACTION_LABELS: Record<string, string> = {
  'provider.approved': 'اعتماد منشأة',
  'provider.rejected': 'رفض منشأة',
  'provider.suspended': 'إيقاف منشأة',
  'provider.reactivated': 'إعادة تفعيل منشأة',
  'provider.deleted': 'حذف حساب منشأة',
  'plan.changed': 'تغيير باقة',
  'article.published': 'نشر مقال',
  'article.rejected': 'رفض مقال',
  'admin.created': 'إنشاء حساب إداري',
  'admin.permissions': 'تعديل صلاحيات',
  'admin.status': 'تعطيل أو تفعيل حساب',
  'admin.bootstrapped': 'تهيئة المدير الأعلى',
  'admin.password-recovered': 'استعادة كلمة مرور',
  'payment.approved': 'اعتماد دفعة',
  'payment.rejected': 'رفض دفعة',
  'payment.settings': 'تعديل إعدادات الدفع'
};

export function auditActionLabel(action: string): string {
  return ACTION_LABELS[action] ?? action;
}

/**
 * Audit rows are written in UTC and arrive without an offset, so a bare date would be read as
 * local time and sit two hours off in Cairo. Anything without an explicit zone is taken as UTC.
 */
export function auditMoment(value: string): Date {
  const hasZone = /(?:Z|[+-]\d{2}:?\d{2})$/i.test(value);
  return new Date(hasZone ? value : `${value}Z`);
}

/** The moment in the reader's own time: a short date and a short time. */
export function auditMomentText(value: string): string {
  const date = auditMoment(value);
  return Number.isNaN(date.getTime())
    ? value
    : date.toLocaleString(uiDateLocale(), { dateStyle: 'short', timeStyle: 'short' });
}

function dayText(value: string): string {
  const date = auditMoment(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString(uiDateLocale());
}

/** "facility #13" in Arabic, or an empty string when the row has no target. */
export function auditTarget(type: string | null, id: number | null): string {
  if (!type) {
    return '';
  }
  const label = TARGET_LABELS[type] ?? type;
  return id === null || id === undefined ? label : `${label} #${id}`;
}

/** The stored line, said in Arabic with readable dates. */
export function auditDetails(action: string, details: string | null): string {
  let text = (details ?? '').trim();
  if (!text) {
    return '';
  }

  // Timestamps first, while they are still recognisable: 2026-12-10 00:00:00Z and 2026-12-10T00:00:00.
  text = text.replace(/\d{4}-\d{2}-\d{2}(?:[T ]\d{2}:\d{2}(?::\d{2})?(?:\.\d+)?Z?)?/g, (match) => dayText(match));

  for (const [pattern, replacement] of WORDS) {
    text = text.replace(pattern, replacement);
  }

  // An article's line is its title, then the reason after a dash.
  if (action === 'article.rejected' && text.includes(' — ')) {
    const [title, reason] = text.split(' — ');
    return `${title} · السبب: ${reason}`;
  }

  return text
    .replace(/;\s*/g, ' · ')
    .replace(/\.\s*$/, '')
    .replace(/\s{2,}/g, ' ')
    .trim();
}
