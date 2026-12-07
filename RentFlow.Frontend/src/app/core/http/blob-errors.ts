import { HttpErrorResponse } from '@angular/common/http';

export async function normalizeBlobError(err: HttpErrorResponse): Promise<HttpErrorResponse> {
  if (!(err.error instanceof Blob)) return err;

  let body: unknown = null;
  try {
    const text = await err.error.text();
    body = text ? JSON.parse(text) : null;
  } catch {
  }

  return new HttpErrorResponse({
    error: body,
    status: err.status,
    statusText: err.statusText,
    url: err.url ?? undefined,
    headers: err.headers,
  });
}