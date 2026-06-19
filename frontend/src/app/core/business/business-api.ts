import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { catchError, of, throwError } from 'rxjs';

export interface BusinessProfile {
  name: string;
  category: string | null;
  address: string | null;
  contactEmail: string | null;
  contactPhone: string | null;
  logoBlobReference: string | null;
}

export interface UpdateBusinessProfileRequest {
  name: string;
  category: string | null;
  address: string | null;
  contactEmail: string | null;
  contactPhone: string | null;
}

@Injectable({ providedIn: 'root' })
export class BusinessApi {
  private readonly http = inject(HttpClient);

  /**
   * 404 means "business not configured yet" (fresh database) — the backend's intended signal.
   * Map it to a normal `null` value so `.value()` never throws a ResourceValueError; other
   * HTTP errors (401/500/…) still surface through `.error()`.
   */
  readonly profile = rxResource<BusinessProfile | null, unknown>({
    stream: () =>
      this.http.get<BusinessProfile>('/api/business/profile').pipe(
        catchError((err: unknown) =>
          err instanceof HttpErrorResponse && err.status === 404
            ? of(null)
            : throwError(() => err),
        ),
      ),
    defaultValue: null,
  });

  updateProfile(request: UpdateBusinessProfileRequest) {
    return this.http.put<BusinessProfile>('/api/business/profile', request);
  }

  uploadLogo(file: File) {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<{ logoBlobReference: string }>('/api/business/profile/logo', formData);
  }
}
