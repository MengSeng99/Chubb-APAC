import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { ApiService } from './api.service';
import { AuthResponse, User, UserRole } from './models';

const TOKEN_KEY = 'chubb.claims.token';
const USER_KEY = 'chubb.claims.user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiService);
  private readonly currentUser = signal<User | null>(this.readStoredUser());
  private readonly tokenValue = signal<string | null>(localStorage.getItem(TOKEN_KEY));

  readonly user = this.currentUser.asReadonly();
  readonly token = this.tokenValue.asReadonly();
  readonly isAuthenticated = computed(() => this.currentUser() !== null && this.tokenValue() !== null);
  readonly role = computed<UserRole | null>(() => this.currentUser()?.role ?? null);

  login(email: string, password: string): Observable<AuthResponse> {
    return this.api.post<AuthResponse>('/api/auth/login', { email, password }).pipe(
      tap((response) => {
        localStorage.setItem(TOKEN_KEY, response.token);
        localStorage.setItem(USER_KEY, JSON.stringify(response.user));
        this.tokenValue.set(response.token);
        this.currentUser.set(response.user);
      })
    );
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this.tokenValue.set(null);
    this.currentUser.set(null);
  }

  refreshProfile(): Observable<User> {
    return this.api.get<User>('/api/auth/me').pipe(tap((user) => this.currentUser.set(user)));
  }

  hasRole(...roles: UserRole[]): boolean {
    const role = this.role();
    return role !== null && roles.includes(role);
  }

  private readStoredUser(): User | null {
    const stored = localStorage.getItem(USER_KEY);
    if (!stored) {
      return null;
    }

    try {
      return JSON.parse(stored) as User;
    } catch {
      return null;
    }
  }
}
