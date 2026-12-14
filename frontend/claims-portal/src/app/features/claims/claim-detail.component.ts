import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ClaimService } from '../../core/claim.service';
import { DashboardService } from '../../core/dashboard.service';
import { ApiError } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { ClaimDetail, OfficerWorkload } from '../../core/models';
import { formatDateTime, formatMoney, statusLabel } from '../../core/format';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { LoadingComponent } from '../../shared/loading.component';
import { MoneyPipe } from '../../shared/money.pipe';

@Component({
  selector: 'app-claim-detail',
  standalone: true,
  imports: [ReactiveFormsModule, DatePipe, DecimalPipe, RouterLink, StatusBadgeComponent, LoadingComponent, MoneyPipe],
  templateUrl: './claim-detail.component.html',
  styleUrl: './claim-detail.component.scss'
})
export class ClaimDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly claimService = inject(ClaimService);
  private readonly dashboard = inject(DashboardService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly claim = signal<ClaimDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);
  readonly actionSuccess = signal<string | null>(null);
  readonly busy = signal(false);
  readonly panel = signal<string | null>(null);
  readonly officers = signal<OfficerWorkload[]>([]);
  readonly selectedFile = signal<File | null>(null);
  readonly responseDrafts: Record<string, string> = {};

  readonly user = this.auth.user;
  readonly today = new Date().toISOString().slice(0, 10);
  readonly formatDateTime = formatDateTime;
  readonly formatMoney = formatMoney;
  readonly statusLabel = statusLabel;
  readonly isManager = computed(() => this.auth.role() === 'Manager');

  readonly infoForm = this.fb.nonNullable.group({
    question: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(1000)]]
  });

  readonly assessmentForm = this.fb.nonNullable.group({
    damageDescription: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(4000)]],
    assessedAmount: [0, [Validators.required, Validators.min(0)]],
    recommendation: ['Approve' as 'Approve' | 'Reject', [Validators.required]],
    remarks: ['']
  });

  readonly decisionForm = this.fb.nonNullable.group({
    decisionType: ['Approved' as 'Approved' | 'Rejected', [Validators.required]],
    approvedAmount: [0, [Validators.min(0)]],
    remarks: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(2000)]]
  });

  readonly settlementForm = this.fb.nonNullable.group({
    settlementAmount: [0, [Validators.required, Validators.min(0.01)]],
    settlementDate: [this.today, [Validators.required]],
    remarks: ['']
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set('Claim id is missing from the URL.');
      this.loading.set(false);
      return;
    }

    this.load(id);
  }

  load(id: string): void {
    this.loading.set(true);
    this.claimService.get(id).subscribe({
      next: (claim) => {
        this.applyClaim(claim);
        this.loading.set(false);
      },
      error: (apiError: ApiError) => {
        this.error.set(apiError.message);
        this.loading.set(false);
      }
    });
  }

  can(action: string): boolean {
    return this.claim()?.allowedActions.includes(action) ?? false;
  }

  togglePanel(name: string): void {
    this.actionError.set(null);
    this.actionSuccess.set(null);
    this.panel.update((current) => (current === name ? null : name));

    if (name === 'assign' && this.isManager() && this.officers().length === 0) {
      const market = this.claim()?.market ?? null;
      this.dashboard.workload({ market }).subscribe({
        next: (officers) => this.officers.set(officers),
        error: () => this.officers.set([])
      });
    }

    if (name === 'settlement' && this.claim()) {
      const approved = this.claim()!.approvedAmount ?? 0;
      this.settlementForm.patchValue({ settlementAmount: approved, settlementDate: this.today });
    }

    if (name === 'assessment' && this.claim()) {
      this.assessmentForm.patchValue({ assessedAmount: this.claim()!.estimatedLoss });
    }
  }

  pickup(): void {
    const claim = this.claim();
    const user = this.user();
    if (!claim || !user) {
      return;
    }

    this.run(this.claimService.assign(claim.id, user.id), 'Claim assigned to you and moved to under review.');
  }

  assignTo(officerId: string): void {
    const claim = this.claim();
    if (!claim || !officerId) {
      this.actionError.set('Select an officer first.');
      return;
    }

    this.run(this.claimService.assign(claim.id, officerId), 'Claim reassigned.');
  }

  submitInformationRequest(): void {
    const claim = this.claim();
    if (!claim) {
      return;
    }

    if (this.infoForm.invalid) {
      this.infoForm.markAllAsTouched();
      return;
    }

    this.run(
      this.claimService.requestInformation(claim.id, this.infoForm.getRawValue().question),
      'Information request sent to the claimant.',
      () => this.infoForm.reset({ question: '' })
    );
  }

  submitAssessment(): void {
    const claim = this.claim();
    if (!claim) {
      return;
    }

    if (this.assessmentForm.invalid) {
      this.assessmentForm.markAllAsTouched();
      return;
    }

    const values = this.assessmentForm.getRawValue();
    this.run(
      this.claimService.assess(claim.id, {
        damageDescription: values.damageDescription,
        assessedAmount: Number(values.assessedAmount),
        recommendation: values.recommendation,
        remarks: values.remarks
      }),
      'Assessment recorded. The claim is now in assessment.'
    );
  }

  submitDecision(): void {
    const claim = this.claim();
    if (!claim) {
      return;
    }

    if (this.decisionForm.invalid) {
      this.decisionForm.markAllAsTouched();
      return;
    }

    const values = this.decisionForm.getRawValue();
    const approvedAmount = values.decisionType === 'Approved' ? Number(values.approvedAmount) : null;

    this.run(
      this.claimService.decide(claim.id, {
        decisionType: values.decisionType,
        approvedAmount,
        remarks: values.remarks
      }),
      `Decision recorded: ${values.decisionType.toLowerCase()}.`
    );
  }

  submitSettlement(): void {
    const claim = this.claim();
    if (!claim) {
      return;
    }

    if (this.settlementForm.invalid) {
      this.settlementForm.markAllAsTouched();
      return;
    }

    const values = this.settlementForm.getRawValue();
    this.run(
      this.claimService.settle(claim.id, {
        settlementAmount: Number(values.settlementAmount),
        settlementDate: `${values.settlementDate}T00:00:00Z`,
        remarks: values.remarks
      }),
      'Settlement recorded. The claim is closed.'
    );
  }

  respond(requestId: string): void {
    const claim = this.claim();
    const draft = (this.responseDrafts[requestId] ?? '').trim();
    if (!claim) {
      return;
    }

    if (draft.length < 5) {
      this.actionError.set('Write at least 5 characters before sending your response.');
      return;
    }

    this.run(this.claimService.respondToInformation(claim.id, requestId, draft), 'Response sent to the claims officer.');
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile.set(input.files && input.files.length > 0 ? input.files[0] : null);
  }

  upload(): void {
    const claim = this.claim();
    const file = this.selectedFile();
    if (!claim || !file) {
      this.actionError.set('Choose a file first.');
      return;
    }

    this.busy.set(true);
    this.actionError.set(null);
    this.actionSuccess.set(null);
    this.claimService.upload(claim.id, file).subscribe({
      next: () => {
        this.busy.set(false);
        this.selectedFile.set(null);
        this.actionSuccess.set('Document uploaded.');
        this.load(claim.id);
      },
      error: (apiError: ApiError) => {
        this.busy.set(false);
        this.actionError.set(apiError.message);
      }
    });
  }

  download(documentId: string, fileName: string): void {
    const claim = this.claim();
    if (!claim) {
      return;
    }

    this.claimService.download(claim.id, documentId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (apiError: ApiError) => this.actionError.set(apiError.message)
    });
  }

  pendingRequestId(): string | null {
    const pending = this.claim()?.informationRequests.find((request) => request.status === 'Pending');
    return pending ? pending.id : null;
  }

  private run(
    request: Observable<ClaimDetail>,
    successMessage: string,
    after?: () => void
  ): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.actionError.set(null);
    this.actionSuccess.set(null);

    request.subscribe({
      next: (claim) => {
        this.busy.set(false);
        this.panel.set(null);
        this.applyClaim(claim);
        this.actionSuccess.set(successMessage);
        if (after) {
          after();
        }
      },
      error: (apiError: ApiError) => {
        this.busy.set(false);
        this.actionError.set(apiError.message);
      }
    });
  }

  private applyClaim(claim: ClaimDetail): void {
    this.claim.set(claim);
    this.error.set(null);
  }
}
