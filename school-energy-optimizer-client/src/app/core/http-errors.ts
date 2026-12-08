import { HttpErrorResponse } from '@angular/common/http';

/** Turns a failed save or delete into messages the user can read. */
export function describeSaveErrors(err: unknown): string[] {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0 || err.status >= 500) {
      return ['Няма връзка със сървъра. Опитайте отново след малко.'];
    }
    if (err.status === 403) {
      return ['Нямате права за тази промяна.'];
    }
    const body = err.error as { detail?: string; errors?: Record<string, string[]> } | null;
    if (body?.errors) {
      return [...new Set(Object.values(body.errors).flat())];
    }
    if (body?.detail) {
      return [body.detail];
    }
  }
  return ['Промяната не беше записана. Опитайте отново.'];
}
