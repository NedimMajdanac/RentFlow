import { HttpErrorResponse } from '@angular/common/http';
import { extractFieldErrors } from '../../../core/http/api-error';


export function listErrorMessage(err: HttpErrorResponse, fallback: string): string {
  if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
  if (err.status === 401 || err.status === 403 || err.status === 404) return 'Nemate pravo da vidite ovaj pregled.';
  return Object.values(extractFieldErrors(err)).flat()[0] ?? fallback;
}

export function actionErrorMessage(err: HttpErrorResponse, gone: string): string {
  if (err.status === 0) return 'Server nije dostupan. Pokušajte ponovo.';
  if (err.status === 401 || err.status === 403) return 'Nemate pravo da izvršite ovu radnju.';
  if (err.status === 404) return gone;

  const fieldMessage = Object.values(extractFieldErrors(err)).flat()[0];
  return fieldMessage ?? err.error?.detail ?? err.error?.message ?? err.error?.title ?? 'Radnja nije uspjela. Pokušajte ponovo.';
}

export function isStale(err: HttpErrorResponse): boolean {
  return err.status === 400 || err.status === 404 || err.status === 409;
}