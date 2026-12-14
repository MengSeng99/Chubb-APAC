import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ClaimService } from '../../core/claim.service';
import { ApiError } from '../../core/api.service';
import { CLAIM_STATUSES, CLAIM_TYPES, ClaimFilter, ClaimStatus, ClaimSummary, ClaimType } from '../../core/models';
import { ClaimsTableComponent } from '../../shared/claims-table.component';
import { EmptyStateComponent } from '../../shared/empty-state.component';
import { LoadingComponent } from '../../shared/loading.component';
import { PaginationComponent } from '../../shared/pagination.component';

@Component({
  selector: 'app-my-claims',
  standalone: true,
  imports: [RouterLink, ReactiveFormsModule, ClaimsTableComponent, EmptyStateComponent, LoadingComponent, PaginationComponent],
  templateUrl: './my-claims.component.html'
})
export class MyClaimsComponent implements OnInit {
  private readonly claimService = inject(ClaimService);
  private readonly fb = inject(FormBuilder);

  readonly statuses = CLAIM_STATUSES;
  readonly types = CLAIM_TYPES;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly claims = signal<ClaimSummary[]>([]);
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);

  readonly filters = this.fb.nonNullable.group({
    status: [''],
    claimType: ['' as ClaimType | ''],
    search: ['']
  });

  ngOnInit(): void {
    this.load();
  }

  load(page = 1): void {
    this.loading.set(true);
    this.error.set(null);

    const values = this.filters.getRawValue();
    const filter: ClaimFilter = {
      page,
      pageSize: 10,
      status: (values.status || null) as ClaimStatus | null,
      claimType: values.claimType || null,
      search: values.search || null,
      sortBy: 'updatedAt',
      sortDirection: 'desc'
    };

    this.claimService.list(filter).subscribe({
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

  apply(): void {
    this.load(1);
  }

  reset(): void {
    this.filters.reset({ status: '', claimType: '', search: '' });
    this.load(1);
  }
}
