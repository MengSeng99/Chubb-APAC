import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ClaimService } from '../../core/claim.service';
import { DashboardService } from '../../core/dashboard.service';
import { ApiError } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { ClaimSummary, DashboardSummary, OfficerWorkload } from '../../core/models';
import { ClaimsTableComponent } from '../../shared/claims-table.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { MoneyPipe } from '../../shared/money.pipe';

@Component({
  selector: 'app-officer-dashboard',
  standalone: true,
  imports: [RouterLink, ClaimsTableComponent, EmptyStateComponent, LoadingComponent, MoneyPipe],
  templateUrl: './officer-dashboard.component.html'
})
export class OfficerDashboardComponent implements OnInit {
  private readonly claimService = inject(ClaimService);
  private readonly dashboard = inject(DashboardService);
  private readonly auth = inject(AuthService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<DashboardSummary | null>(null);
  readonly myClaims = signal<ClaimSummary[]>([]);
  readonly workload = signal<OfficerWorkload | null>(null);
  readonly user = this.auth.user;

  readonly myActive = computed(() =>
    this.myClaims().filter((claim) =>
      ['Submitted', 'UnderReview', 'InformationRequired', 'Assessment'].includes(claim.status)
    )
  );
  readonly myAwaiting = computed(() =>
    this.myClaims().filter((claim) => ['InformationRequired', 'Assessment'].includes(claim.status))
  );

  ngOnInit(): void {
    const user = this.auth.user();
    forkJoin({
      summary: this.dashboard.summary({}),
      claims: this.claimService.list({ page: 1, pageSize: 100, assignedOfficerId: user?.id ?? null, sortBy: 'updatedAt', sortDirection: 'desc' }),
      workload: this.dashboard.workload({})
    }).subscribe({
      next: ({ summary, claims, workload }) => {
        this.summary.set(summary);
        this.myClaims.set(claims.items);
        this.workload.set(workload.find((officer) => officer.officerId === user?.id) ?? null);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }
}
