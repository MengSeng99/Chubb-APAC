import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { DashboardService } from '../../core/dashboard.service';
import { ApiError } from '../../core/api.service';
import { DashboardFilter, DashboardSummary, MarketExposure } from '../../core/models';
import { DashboardFilterComponent } from '../../shared/dashboard-filter.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { MoneyPipe } from '../../shared/money.pipe';

@Component({
  selector: 'app-exposure',
  standalone: true,
  imports: [DashboardFilterComponent, EmptyStateComponent, LoadingComponent, MoneyPipe],
  templateUrl: './exposure.component.html'
})
export class ExposureComponent implements OnInit {
  private readonly dashboard = inject(DashboardService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<DashboardSummary | null>(null);
  readonly markets = signal<MarketExposure[]>([]);

  readonly maxExposure = computed(() =>
    Math.max(1, ...this.markets().map((row) => row.outstandingEstimatedExposure))
  );

  ngOnInit(): void {
    this.load({});
  }

  load(filter: DashboardFilter): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      summary: this.dashboard.summary(filter),
      markets: this.dashboard.exposureByMarket(filter)
    }).subscribe({
      next: ({ summary, markets }) => {
        this.summary.set(summary);
        this.markets.set(markets);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }

  barWidth(amount: number): string {
    return `${Math.round((amount / this.maxExposure()) * 100)}%`;
  }
}
