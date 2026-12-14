export type UserRole = 'Claimant' | 'ClaimsOfficer' | 'Manager';
export type MarketCode = 'AU' | 'SG' | 'HK' | 'MY' | 'TH' | 'ID';
export type ClaimType = 'Motor' | 'Property';
export type ClaimStatus =
  | 'Submitted'
  | 'UnderReview'
  | 'InformationRequired'
  | 'Assessment'
  | 'Approved'
  | 'Rejected'
  | 'Settled';
export type AssessmentRecommendation = 'Approve' | 'Reject';
export type DecisionType = 'Approved' | 'Rejected';
export type InformationRequestStatus = 'Pending' | 'Responded';

export const MARKETS: MarketCode[] = ['AU', 'SG', 'HK', 'MY', 'TH', 'ID'];
export const CLAIM_TYPES: ClaimType[] = ['Motor', 'Property'];
export const CLAIM_STATUSES: ClaimStatus[] = [
  'Submitted',
  'UnderReview',
  'InformationRequired',
  'Assessment',
  'Approved',
  'Rejected',
  'Settled'
];

export interface User {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  market: MarketCode | null;
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  user: User;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ClaimSummary {
  id: string;
  claimNumber: string;
  claimantId: string;
  claimantName: string;
  market: MarketCode;
  claimType: ClaimType;
  status: ClaimStatus;
  incidentDateUtc: string;
  estimatedLoss: number;
  approvedAmount: number | null;
  assignedOfficerId: string | null;
  assignedOfficerName: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface StatusHistoryEntry {
  fromStatus: ClaimStatus | null;
  toStatus: ClaimStatus;
  changedById: string;
  changedByName: string | null;
  changedAtUtc: string;
  remarks: string | null;
}

export interface ClaimDocument {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedById: string;
  uploadedByName: string | null;
  uploadedAtUtc: string;
}

export interface ClaimAssessment {
  id: string;
  officerId: string;
  officerName: string | null;
  damageDescription: string;
  assessedAmount: number;
  recommendation: AssessmentRecommendation;
  remarks: string;
  assessedAtUtc: string;
}

export interface ClaimDecision {
  id: string;
  officerId: string;
  officerName: string | null;
  decisionType: DecisionType;
  approvedAmount: number | null;
  remarks: string;
  decidedAtUtc: string;
}

export interface InformationRequest {
  id: string;
  question: string;
  requestedById: string;
  requestedByName: string | null;
  requestedAtUtc: string;
  response: string | null;
  respondedAtUtc: string | null;
  status: InformationRequestStatus;
}

export interface ClaimDetail extends ClaimSummary {
  description: string;
  location: string;
  settlementAmount: number | null;
  settlementDateUtc: string | null;
  rowVersion: string;
  allowedActions: string[];
  statusHistory: StatusHistoryEntry[];
  documents: ClaimDocument[];
  assessments: ClaimAssessment[];
  decisions: ClaimDecision[];
  informationRequests: InformationRequest[];
}

export interface DashboardSummary {
  totalClaims: number;
  activeClaims: number;
  awaitingInformation: number;
  awaitingAssessment: number;
  approvedClaims: number;
  rejectedClaims: number;
  settledClaims: number;
  outstandingEstimatedExposure: number;
  approvedButUnsettledExposure: number;
  settledAmount: number;
  processedEvents: number;
  pendingEvents: number;
  asOfUtc: string;
}

export interface OfficerWorkload {
  officerId: string;
  officerName: string;
  market: MarketCode | null;
  activeClaims: number;
  awaitingInformation: number;
  awaitingAssessment: number;
  approvedClaims: number;
  settledClaims: number;
  totalAssignedClaims: number;
  activeEstimatedExposure: number;
}

export interface ClaimsByStatus {
  status: ClaimStatus;
  count: number;
  estimatedLoss: number;
  approvedAmount: number;
  settledAmount: number;
}

export interface MarketExposure {
  market: MarketCode;
  totalClaims: number;
  activeClaims: number;
  outstandingEstimatedExposure: number;
  approvedButUnsettledExposure: number;
  settledAmount: number;
}

export interface AppNotification {
  id: string;
  claimId: string | null;
  title: string;
  message: string;
  createdAtUtc: string;
  isRead: boolean;
}

export interface ClaimFilter {
  page?: number;
  pageSize?: number;
  market?: MarketCode | null;
  claimType?: ClaimType | null;
  status?: ClaimStatus | null;
  assignedOfficerId?: string | null;
  search?: string | null;
  sortBy?: string | null;
  sortDirection?: 'asc' | 'desc' | null;
}

export interface DashboardFilter {
  market?: MarketCode | null;
  claimType?: ClaimType | null;
  createdFrom?: string | null;
  createdTo?: string | null;
}
