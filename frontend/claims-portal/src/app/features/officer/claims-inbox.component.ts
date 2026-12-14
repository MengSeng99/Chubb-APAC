import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ClaimService } from '../../core/claim.service';
import { ApiError } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { ClaimSummary } from '../../core/models';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { MoneyPipe } from '../../shared/money.pipe';

@Component({
  selector: 'app-claims-inbox',
  standalone: true,
  imports: [RouterLink, DatePipe, EmptyStateComponent, LoadingComponent, MoneyPipe],
  templateUrl: './claims-inbox.component.html'
})
export class ClaimsInboxComponent implements OnInit {
  private readonly claimService = inject(ClaimService);
  private readonly auth = inject(AuthService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly claims = signal<ClaimSummary[]>([]);
  readonly busyId = signal<string | null>(null);
  readonly user = this.auth.user;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.claimService.list({ page: 1, pageSize: 50, status: 'Submitted', sortBy: 'createdAt', sortDirection: 'asc' }).subscribe({
      next: (page) => {
        this.claims.set(page.items);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }

  pickup(claim: ClaimSummary): void {
    const user = this.auth.user();
    if (!user) {
      return;
    }

    this.busyId.set(claim.id);
    this.message.set(null);
    this.claimService.assign(claim.id, user.id).subscribe({
      next: (updated) => {
        this.busyId.set(null);
        this.claims.update((claims) => claims.filter((item) => item.id !== claim.id));
        this.message.set(`Claim ${updated.claimNumber} is now assigned to you and under review.`);
      },
      error: (apiError: ApiError) => {
        this.busyId.set(null);
        this.error.set(apiError.message);
      }
    });
  }
}
