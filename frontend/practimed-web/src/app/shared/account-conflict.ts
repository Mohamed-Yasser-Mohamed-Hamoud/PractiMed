/**
 * Where to send someone whose Google email already belongs to another account type. The server marks
 * the conflict with the account type it found, so the page can name the right door instead of saying
 * "sign-in failed" to a person who simply used the wrong tab.
 *
 * A conflict that names the door the person is already standing on is never shown as a link: it
 * would send them to the page they are reading. In that case the honest message is that the Google
 * sign-in did not complete, and no link is offered.
 */
export interface AccountConflict {
  text: string;
  href?: string;
  label?: string;
}

export type AccountDoor = 'student' | 'provider' | 'admin';

export function accountConflict(accountType: string | null, currentDoor?: AccountDoor): AccountConflict | null {
  if (currentDoor && accountType === currentDoor) {
    return {
      text: 'هذا البريد مسجّل بالفعل على هذه الصفحة، لكن الدخول بجوجل لم يكتمل. جرّب مرة أخرى، أو سجّل بكلمة المرور.'
    };
  }

  switch (accountType) {
    case 'admin':
      return {
        text: 'هذا البريد مسجّل كحساب إدارة.',
        href: '/admin/login',
        label: 'الدخول من صفحة إدارة المنصة'
      };
    case 'provider':
      return {
        text: 'هذا البريد مسجّل كحساب منشأة.',
        href: '/provider/login',
        label: 'الدخول من صفحة مقدمي الخدمة'
      };
    case 'student':
      return {
        text: 'هذا البريد مسجّل كحساب طالب.',
        href: '/student/login',
        label: 'الدخول من صفحة الطلاب'
      };
    default:
      return {
        text: 'هذا البريد مسجّل بنوع حساب آخر.',
        href: '/student/login',
        label: 'اختر صفحة الدخول المناسبة'
      };
  }
}

/** The account type the API put on a 409, if any. */
export function conflictAccountType(error: unknown): string | null {
  const errors = (error as { error?: { errors?: Record<string, string[]> } })?.error?.errors;
  const value = errors?.['accountType'];
  return Array.isArray(value) && value.length > 0 ? value[0] : null;
}
