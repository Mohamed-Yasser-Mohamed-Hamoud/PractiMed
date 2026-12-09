import { AdminMe } from './admin.models';

/** One admin permission, the section it unlocks and the Arabic name of that duty. */
export interface AdminCapability {
  permission: string;
  label: string;
  path: string;
}

/**
 * The single place that maps an admin's permissions to what they may open and what their duty is
 * called. The shell label, the refusal fallback and the nav all read from here so a screen a role
 * cannot use is never offered and a refusal never sends them into another refusal.
 */
export const ADMIN_CAPABILITIES: AdminCapability[] = [
  { permission: 'statistics.view', label: 'مشرف إحصاءات', path: '/admin' },
  { permission: 'providers.manage', label: 'إدارة المنشآت', path: '/admin/providers' },
  { permission: 'providers.approve', label: 'اعتماد المنشآت', path: '/admin/approvals' },
  { permission: 'subscriptions.manage', label: 'إدارة الاشتراكات', path: '/admin/subscriptions' },
  { permission: 'articles.review', label: 'مراجعة المقالات', path: '/admin/articles' }
];

/** The capabilities this admin actually holds, in nav order. A Super Admin holds every one. */
export function heldCapabilities(me: AdminMe | null): AdminCapability[] {
  if (!me) {
    return [];
  }

  return ADMIN_CAPABILITIES.filter((c) => me.isSuperAdmin || me.permissions.includes(c.permission));
}

/** The role shown in the header, derived from the permission set rather than the account name. */
export function adminRoleLabel(me: AdminMe | null): string {
  if (!me) {
    return '';
  }

  if (me.isSuperAdmin) {
    return 'مدير أعلى';
  }

  const labels = heldCapabilities(me).map((c) => c.label);
  return labels.length > 0 ? labels.join(' · ') : 'بدون صلاحيات';
}

/** The first section this admin may open, or the no-access panel when they hold nothing. */
export function defaultAdminRoute(me: AdminMe | null): string {
  const first = heldCapabilities(me)[0];
  return first ? first.path : '/admin/no-access';
}
