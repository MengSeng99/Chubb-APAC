import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';

export const API_BASE_URL = 'http://localhost:5080';

export interface ApiError {
  status: number;
  message: string;
  fieldErrors: Record<string, string[]>;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  get<T>(path: string, params?: Record<string, unknown>): Observable<T> {
    return this.http
      .get<T>(`${API_BASE_URL}${path}`, { params: this.toParams(params) })
      .pipe(catchError((error) => throwError(() => this.toApiError(error))));
  }

  post<T>(path: string, body: unknown): Observable<T> {
    return this.http
      .post<T>(`${API_BASE_URL}${path}`, body)
      .pipe(catchError((error) => throwError(() => this.toApiError(error))));
  }

  postForm<T>(path: string, body: FormData): Observable<T> {
    return this.http
      .post<T>(`${API_BASE_URL}${path}`, body)
      .pipe(catchError((error) => throwError(() => this.toApiError(error))));
  }

  getBlob(path: string): Observable<Blob> {
    return this.http
      .get(`${API_BASE_URL}${path}`, { responseType: 'blob' })
      .pipe(catchError((error) => throwError(() => this.toApiError(error))));
  }

  private toParams(params?: Record<string, unknown>): HttpParams {
    let httpParams = new HttpParams();
    if (!params) {
      return httpParams;
    }

    for (const [key, value] of Object.entries(params)) {
      if (value !== null && value !== undefined && value !== '') {
        httpParams = httpParams.set(key, String(value));
      }
    }

    return httpParams;
  }

  private toApiError(error: unknown): ApiError {
    const response = error as {
      status?: number;
      error?: { detail?: string; title?: string; errors?: Record<string, string[]> };
    };

    const fieldErrors: Record<string, string[]> = {};
    if (response?.error?.errors) {
      for (const [key, messages] of Object.entries(response.error.errors)) {
        fieldErrors[key.replace(/^request\./i, '')] = messages;
      }
    }

    return {
      status: response?.status ?? 0,
      message:
        response?.error?.detail ??
        response?.error?.title ??
        (response?.status === 0
          ? 'Cannot reach the API. Is the backend running on port 5080?'
          : 'Unexpected error. Please try again.'),
      fieldErrors
    };
  }
}
