import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ClaimService } from '../../core/claim.service';
import { ApiError } from '../../core/api.service';
import {
  CLAIM_STATUSES,
  CLAIM_TYPES,
  ClaimStatus,
  ClaimSummary,
  ClaimType,
  MARKETS,
  MarketCode
} from '../../core/models';
import { ClaimsTableComponent } from '../../shared/claims-table.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { PaginationComponent } from '../../shared/pagination.component';

@Component({
  selector: 'app-claims-overview',
  standalone: true,
  imports: [ReactiveFormsModule, ClaimsTableComponent, EmptyStateComponent, LoadingComponent, PaginationComponent],
  templateUrl: './claims-overview.component.html'
})
export class ClaimsOverviewComponent implements OnInit {
  private readonly claimService = inject(ClaimService);
  private readonly fb = inject(FormBuilder);

  readonly markets = MARKETS;
  readonly types = CLAIM_TYPES;
  readonly statuses = CLAIM_STATUSES;

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly claims = signal<ClaimSummary[]>([]);
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);

  readonly filters = this.fb.nonNullable.group({
    market: [''],
    claimType: [''],
    status: [''],
    search: [''],
    sortBy: ['createdAt'],
    sortDirection: ['desc' as 'asc' | 'desc']
  });

  ngOnInit(): void {
    this.load();
  }

  load(page = 1): void {
    this.loading.set(true);
    this.error.set(null);
    const values = this.filters.getRawValue();

    this.claimService
      .list({
        page,
        pageSize: 15,
        market: (values.market || null) as MarketCode | null,
        claimType: (values.claimType || null) as ClaimType | null,
        status: (values.status || null) as ClaimStatus | null,
        search: values.search || null,
        sortBy: values.sortBy,
        sortDirection: values.sortDirection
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

  reset(): void {
    this.filters.reset({ market: '', claimType: '', status: '', search: '', sortBy: 'createdAt', sortDirection: 'desc' });
    this.load(1);
  }
}
