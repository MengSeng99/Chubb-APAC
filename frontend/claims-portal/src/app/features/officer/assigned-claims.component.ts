import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ClaimService } from '../../core/claim.service';
import { ApiError } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { CLAIM_STATUSES, ClaimStatus, ClaimSummary } from '../../core/models';
import { ClaimsTableComponent } from '../../shared/claims-table.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { PaginationComponent } from '../../shared/pagination.component';

@Component({
  selector: 'app-assigned-claims',
  standalone: true,
  imports: [ReactiveFormsModule, ClaimsTableComponent, EmptyStateComponent, LoadingComponent, PaginationComponent],
  templateUrl: './assigned-claims.component.html'
})
export class AssignedClaimsComponent implements OnInit {
  private readonly claimService = inject(ClaimService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly statuses = CLAIM_STATUSES;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly claims = signal<ClaimSummary[]>([]);
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);

  readonly filters = this.fb.nonNullable.group({ status: [''] });

  ngOnInit(): void {
    this.load();
  }

  load(page = 1): void {
    const user = this.auth.user();
    this.loading.set(true);
    this.error.set(null);

    const status = this.filters.getRawValue().status || null;
    this.claimService
      .list({
        page,
        pageSize: 10,
        assignedOfficerId: user?.id ?? null,
        status: status as ClaimStatus | null,
        sortBy: 'updatedAt',
        sortDirection: 'desc'
      })
      .subscribe({
        next: (result) => {
          this.claims.set(result.items);
          this.page.set(result.page);
          this.totalPages.set(result.totalPages);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: (apiError: ApiError) => {
          this.error.set(apiError.message);
          this.loading.set(false);
        }
      });
  }
}
