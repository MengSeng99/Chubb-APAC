import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import {
  AssessmentRecommendation,
  ClaimDetail,
  ClaimDocument,
  ClaimFilter,
  ClaimSummary,
  DecisionType,
  PagedResult
} from './models';

@Injectable({ providedIn: 'root' })
export class ClaimService {
  private readonly api = inject(ApiService);

  list(filter: ClaimFilter): Observable<PagedResult<ClaimSummary>> {
    return this.api.get<PagedResult<ClaimSummary>>('/api/claims', {
      page: filter.page ?? 1,
      pageSize: filter.pageSize ?? 10,
      market: filter.market,
      claimType: filter.claimType,
      status: filter.status,
      assignedOfficerId: filter.assignedOfficerId,
      search: filter.search,
      sortBy: filter.sortBy,
      sortDirection: filter.sortDirection
    });
  }

  get(id: string): Observable<ClaimDetail> {
    return this.api.get<ClaimDetail>(`/api/claims/${id}`);
  }

  track(claimNumber: string): Observable<ClaimDetail> {
    return this.api.get<ClaimDetail>(`/api/claims/track/${encodeURIComponent(claimNumber)}`);
  }

  create(payload: {
    market: string;
    claimType: string;
    incidentDate: string;
    description: string;
    location: string;
    estimatedLoss: number;
  }): Observable<ClaimSummary> {
    return this.api.post<ClaimSummary>('/api/claims', payload);
  }

  assign(id: string, officerId: string): Observable<ClaimDetail> {
    return this.api.post<ClaimDetail>(`/api/claims/${id}/assign`, { officerId });
  }

  requestInformation(id: string, question: string): Observable<ClaimDetail> {
    return this.api.post<ClaimDetail>(`/api/claims/${id}/request-information`, { question });
  }

  respondToInformation(id: string, informationRequestId: string, response: string): Observable<ClaimDetail> {
    return this.api.post<ClaimDetail>(`/api/claims/${id}/information-responses`, {
      informationRequestId,
      response
    });
  }

  assess(
    id: string,
    payload: {
      damageDescription: string;
      assessedAmount: number;
      recommendation: AssessmentRecommendation;
      remarks: string;
    }
  ): Observable<ClaimDetail> {
    return this.api.post<ClaimDetail>(`/api/claims/${id}/assessment`, payload);
  }

  decide(id: string, payload: { decisionType: DecisionType; approvedAmount: number | null; remarks: string }): Observable<ClaimDetail> {
    return this.api.post<ClaimDetail>(`/api/claims/${id}/decision`, payload);
  }

  settle(id: string, payload: { settlementAmount: number; settlementDate: string; remarks: string }): Observable<ClaimDetail> {
    return this.api.post<ClaimDetail>(`/api/claims/${id}/settlement`, payload);
  }

  documents(id: string): Observable<ClaimDocument[]> {
    return this.api.get<ClaimDocument[]>(`/api/claims/${id}/documents`);
  }

  upload(id: string, file: File): Observable<ClaimDocument> {
    const form = new FormData();
    form.append('file', file);
    return this.api.postForm<ClaimDocument>(`/api/claims/${id}/documents`, form);
  }

  download(id: string, documentId: string): Observable<Blob> {
    return this.api.getBlob(`/api/claims/${id}/documents/${documentId}/download`);
  }
}
