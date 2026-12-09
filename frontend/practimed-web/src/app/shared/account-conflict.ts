/**
 * Where to send someone whose Google email already belongs to another account type. The server marks
 * the conflict with the account type it found, so the page can name the right door instead of saying
 * "sign-in failed" to a person who simply used the wrong tab.
 */
export interface AccountConflict {
  text: string;
  href: string;
  label: string;
}

export function accountConflict(accountType: string | null): AccountConflict {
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
