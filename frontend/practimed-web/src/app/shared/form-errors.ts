import { HttpErrorResponse } from '@angular/common/http';

/**
 * The API answers a rejected form with a ProblemDetails body whose `errors` map holds one Arabic
 * sentence per field, keyed by the C# property name (`DescriptionAr`). The form controls are named
 * in camelCase, so the keys are lowered before they are matched. Reading them is the difference
 * between "تعذّر إنشاء الحساب" and telling the person which field to fix.
 */
export function fieldErrors(error: unknown): Record<string, string> {
  const out: Record<string, string> = {};
  if (!(error instanceof HttpErrorResponse) || typeof error.error !== 'object' || error.error === null) {
    return out;
  }

  const errors = (error.error as { errors?: Record<string, string[] | string> | null }).errors;
  if (!errors) {
    return out;
  }

  for (const [key, value] of Object.entries(errors)) {
    const message = Array.isArray(value) ? value[0] : value;
    if (!message) {
      continue;
    }
    out[key.charAt(0).toLowerCase() + key.slice(1)] = message;
  }

  return out;
}

/** The server's own one-line reason, when the body carries one and no field owns it. */
export function formFailureMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse && typeof error.error === 'object' && error.error !== null) {
    const detail = (error.error as { detail?: string | null }).detail;
    if (detail) {
      return detail;
    }
  }
  return fallback;
}
