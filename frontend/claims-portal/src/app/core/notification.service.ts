import { Injectable, inject, signal } from '@angular/core';
import { ApiService } from './api.service';
import { AppNotification } from './models';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly api = inject(ApiService);
  private readonly items = signal<AppNotification[]>([]);

  readonly notifications = this.items.asReadonly();

  load(): void {
    this.api.get<AppNotification[]>('/api/notifications').subscribe({
      next: (notifications) => this.items.set(notifications),
      error: () => this.items.set([])
    });
  }

  unreadCount(): number {
    return this.items().filter((item) => !item.isRead).length;
  }
}
