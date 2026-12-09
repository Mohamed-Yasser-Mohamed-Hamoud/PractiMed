import { HttpErrorResponse } from '@angular/common/http';

export type ApiFailureKind = 'offline' | 'not-found' | 'bad-request' | 'rate-limited' | 'server' | 'unknown';

export interface ApiFailure {
  kind: ApiFailureKind;
  title: string;
  message: string;
}

/**
 * Turns an HTTP failure into Arabic copy a student can act on.
 * The message never mentions the API, the server process or anything a visitor cannot fix.
 */
export function describeHttpError(error: unknown): ApiFailure {
  const status = error instanceof HttpErrorResponse ? error.status : -1;

  if (status === 0) {
    return {
      kind: 'offline',
      title: 'تعذر الاتصال بالخدمة',
      message: 'تأكد من اتصالك بالإنترنت ثم أعد المحاولة.'
    };
  }

  if (status === 404) {
    return {
      kind: 'not-found',
      title: 'المحتوى غير موجود',
      message: 'ربما تم حذف هذا العنصر أو أن الرابط غير صحيح.'
    };
  }

  if (status === 400 || status === 422) {
    return {
      kind: 'bad-request',
      title: 'طلب غير صالح',
      message: 'راجع كلمات البحث أو الفلاتر المختارة ثم أعد المحاولة.'
    };
  }

  if (status === 429) {
    return {
      kind: 'rate-limited',
      title: 'طلبات كثيرة في وقت قصير',
      message: 'انتظر لحظات ثم أعد المحاولة.'
    };
  }

  if (status >= 500) {
    return {
      kind: 'server',
      title: 'الخدمة غير متاحة مؤقتاً',
      message: 'تعذر تحميل البيانات الآن. أعد المحاولة بعد قليل.'
    };
  }

  return {
    kind: 'unknown',
    title: 'حدث خطأ غير متوقع',
    message: 'أعد المحاولة، وإذا تكرر الخطأ فحدّث الصفحة.'
  };
}
