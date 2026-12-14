import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DashboardService } from '../../core/dashboard.service';
import { ApiError } from '../../core/api.service';
import { DashboardFilter, OfficerWorkload } from '../../core/models';
import { DashboardFilterComponent } from '../../shared/dashboard-filter.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { MoneyPipe } from '../../shared/money.pipe';

@Component({
  selector: 'app-workload',
  standalone: true,
  imports: [DashboardFilterComponent, EmptyStateComponent, LoadingComponent, MoneyPipe],
  templateUrl: './workload.component.html'
})
export class WorkloadComponent implements OnInit {
  private readonly dashboard = inject(DashboardService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly officers = signal<OfficerWorkload[]>([]);

  readonly maxActive = computed(() => Math.max(1, ...this.officers().map((officer) => officer.activeClaims)));
  readonly totalActive = computed(() => this.officers().reduce((sum, officer) => sum + officer.activeClaims, 0));

  ngOnInit(): void {
    this.load({});
  }

  load(filter: DashboardFilter): void {
    this.loading.set(true);
    this.error.set(null);
    this.dashboard.workload(filter).subscribe({
      next: (officers) => {
        this.officers.set(officers);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }

  barWidth(count: number): string {
    return `${Math.round((count / this.maxActive()) * 100)}%`;
  }
}
