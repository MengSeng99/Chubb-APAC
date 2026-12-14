import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DashboardService } from '../../core/dashboard.service';
import { ApiError } from '../../core/api.service';
import { ClaimsByStatus, DashboardFilter } from '../../core/models';
import { statusLabel } from '../../core/format';
import { DashboardFilterComponent } from '../../shared/dashboard-filter.component';
import { LoadingComponent } from '../../shared/loading.component';
import { MoneyPipe } from '../../shared/money.pipe';
import { EmptyStateComponent } from '../../shared/empty-state.component';

@Component({
  selector: 'app-claims-by-status',
  standalone: true,
  imports: [DashboardFilterComponent, LoadingComponent, MoneyPipe, EmptyStateComponent],
  templateUrl: './claims-by-status.component.html'
})
export class ClaimsByStatusComponent implements OnInit {
  private readonly dashboard = inject(DashboardService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rows = signal<ClaimsByStatus[]>([]);
  readonly statusLabel = statusLabel;

  readonly total = computed(() => this.rows().reduce((sum, row) => sum + row.count, 0));
  readonly maxCount = computed(() => Math.max(1, ...this.rows().map((row) => row.count)));

  ngOnInit(): void {
    this.load({});
  }

  load(filter: DashboardFilter): void {
    this.loading.set(true);
    this.error.set(null);
    this.dashboard.claimsByStatus(filter).subscribe({
      next: (rows) => {
        this.rows.set(rows);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }

  barWidth(count: number): string {
    return `${Math.round((count / this.maxCount()) * 100)}%`;
  }

  share(count: number): string {
    const total = this.total();
    return total === 0 ? '0%' : `${Math.round((count / total) * 100)}%`;
  }
}
