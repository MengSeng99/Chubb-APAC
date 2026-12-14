import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { ClaimsByStatus, DashboardFilter, DashboardSummary, MarketExposure, OfficerWorkload } from './models';

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly api = inject(ApiService);

  summary(filter: DashboardFilter): Observable<DashboardSummary> {
    return this.api.get<DashboardSummary>('/api/dashboard/summary', { ...filter });
  }

  workload(filter: DashboardFilter): Observable<OfficerWorkload[]> {
    return this.api.get<OfficerWorkload[]>('/api/dashboard/workload', { ...filter });
  }

  claimsByStatus(filter: DashboardFilter): Observable<ClaimsByStatus[]> {
    return this.api.get<ClaimsByStatus[]>('/api/dashboard/claims-by-status', { ...filter });
  }

  exposureByMarket(filter: DashboardFilter): Observable<MarketExposure[]> {
    return this.api.get<MarketExposure[]>('/api/dashboard/exposure-by-market', { ...filter });
  }
}
