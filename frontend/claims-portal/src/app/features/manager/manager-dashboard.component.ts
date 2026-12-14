import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { forkJoin } from 'rxjs';
import { ClaimService } from '../../core/claim.service';
import { DashboardService } from '../../core/dashboard.service';
import { ApiError } from '../../core/api.service';
import { ClaimSummary, ClaimsByStatus, DashboardFilter, DashboardSummary } from '../../core/models';
import { ClaimsTableComponent } from '../../shared/claims-table.component';
import { DashboardFilterComponent } from '../../shared/dashboard-filter.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { MoneyPipe } from '../../shared/money.pipe';
import { statusLabel } from '../../core/format';

@Component({
  selector: 'app-manager-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    ClaimsTableComponent,
    DashboardFilterComponent,
    EmptyStateComponent,
    LoadingComponent,
    MoneyPipe,
    DatePipe
  ],
  templateUrl: './manager-dashboard.component.html'
})
export class ManagerDashboardComponent implements OnInit {
  private readonly claimService = inject(ClaimService);
  private readonly dashboard = inject(DashboardService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<DashboardSummary | null>(null);
  readonly byStatus = signal<ClaimsByStatus[]>([]);
  readonly recent = signal<ClaimSummary[]>([]);
  readonly filter = signal<DashboardFilter>({});

  readonly maxStatusCount = computed(() =>
    Math.max(1, ...this.byStatus().map((row) => row.count))
  );
  readonly statusLabel = statusLabel;

  ngOnInit(): void {
    this.load();
  }

  load(filter: DashboardFilter = this.filter()): void {
    this.filter.set(filter);
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      summary: this.dashboard.summary(filter),
      byStatus: this.dashboard.claimsByStatus(filter),
      recent: this.claimService.list({ page: 1, pageSize: 6, sortBy: 'updatedAt', sortDirection: 'desc', market: filter.market, claimType: filter.claimType })
    }).subscribe({
      next: ({ summary, byStatus, recent }) => {
        this.summary.set(summary);
        this.byStatus.set(byStatus);
        this.recent.set(recent.items);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }

  barWidth(count: number): string {
    return `${Math.round((count / this.maxStatusCount()) * 100)}%`;
  }
}
