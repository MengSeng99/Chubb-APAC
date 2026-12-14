import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { NotificationService } from '../core/notification.service';
import { roleLabel } from '../core/format';
import { DatePipe } from '@angular/common';

interface NavItem {
  label: string;
  path: string;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, DatePipe],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.scss'
})
export class ShellComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly user = this.auth.user;
  readonly roleLabel = roleLabel;
  readonly notificationsList = this.notifications.notifications;
  readonly unread = computed(() => this.notifications.unreadCount());
  readonly showNotifications = signal(false);
  readonly menuOpen = signal(false);

  readonly nav = computed<NavItem[]>(() => {
    switch (this.auth.role()) {
      case 'Claimant':
        return [
          { label: 'Dashboard', path: '/claimant/dashboard' },
          { label: 'My claims', path: '/claimant/claims' },
          { label: 'Submit a claim', path: '/claimant/claims/new' }
        ];
      case 'ClaimsOfficer':
        return [
          { label: 'Officer dashboard', path: '/officer/dashboard' },
          { label: 'Claims inbox', path: '/officer/inbox' },
          { label: 'My assigned claims', path: '/officer/assigned' }
        ];
      case 'Manager':
        return [
          { label: 'Management dashboard', path: '/manager/dashboard' },
          { label: 'Claims overview', path: '/manager/claims' },
          { label: 'Outstanding exposure', path: '/manager/exposure' },
          { label: 'Officer workload', path: '/manager/workload' },
          { label: 'Claims by status', path: '/manager/by-status' }
        ];
      default:
        return [];
    }
  });

  ngOnInit(): void {
    this.notifications.load();
  }

  toggleNotifications(): void {
    this.showNotifications.update((open) => !open);
    if (this.showNotifications()) {
      this.notifications.load();
    }
  }

  logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
