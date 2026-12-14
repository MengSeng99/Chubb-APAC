import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClaimService } from '../../core/claim.service';
import { ApiError } from '../../core/api.service';
import { ClaimSummary } from '../../core/models';
import { AuthService } from '../../core/auth.service';
import { LoadingComponent } from '../../shared/loading.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { ClaimsTableComponent } from '../../shared/claims-table.component';
import { MoneyPipe } from '../../shared/money.pipe';

@Component({
  selector: 'app-claimant-dashboard',
  standalone: true,
  imports: [RouterLink, LoadingComponent, EmptyStateComponent, ClaimsTableComponent, MoneyPipe],
  templateUrl: './claimant-dashboard.component.html'
})
export class ClaimantDashboardComponent implements OnInit {
  private readonly claims = inject(ClaimService);
  private readonly auth = inject(AuthService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly allClaims = signal<ClaimSummary[]>([]);
  readonly user = this.auth.user;

  readonly active = computed(() =>
    this.allClaims().filter((claim) =>
      ['Submitted', 'UnderReview', 'InformationRequired', 'Assessment'].includes(claim.status)
    )
  );
  readonly awaitingInformation = computed(() =>
    this.allClaims().filter((claim) => claim.status === 'InformationRequired')
  );
  readonly settled = computed(() => this.allClaims().filter((claim) => claim.status === 'Settled'));
  readonly totalEstimated = computed(() =>
    this.allClaims().reduce((sum, claim) => sum + claim.estimatedLoss, 0)
  );
  readonly recent = computed(() =>
    [...this.allClaims()]
      .sort((a, b) => b.updatedAtUtc.localeCompare(a.updatedAtUtc))
      .slice(0, 5)
  );

  ngOnInit(): void {
    this.claims.list({ page: 1, pageSize: 100, sortBy: 'updatedAt', sortDirection: 'desc' }).subscribe({
      next: (page) => {
        this.allClaims.set(page.items);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }
}
