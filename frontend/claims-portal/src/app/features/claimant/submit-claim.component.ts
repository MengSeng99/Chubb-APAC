import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ClaimService } from '../../core/claim.service';
import { ApiError } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { CLAIM_TYPES, ClaimType, MarketCode } from '../../core/models';

@Component({
  selector: 'app-submit-claim',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './submit-claim.component.html'
})
export class SubmitClaimComponent {
  private readonly fb = inject(FormBuilder);
  private readonly claimService = inject(ClaimService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly types = CLAIM_TYPES;
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);
  readonly fieldErrors = signal<Record<string, string[]>>({});
  readonly today = new Date().toISOString().slice(0, 10);

  readonly form = this.fb.nonNullable.group({
    claimType: ['Motor' as ClaimType, [Validators.required]],
    incidentDate: ['', [Validators.required]],
    location: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(2000)]],
    estimatedLoss: [1000, [Validators.required, Validators.min(0), Validators.max(100000000)]]
  });

  get market(): MarketCode | null {
    return this.auth.user()?.market ?? null;
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const market = this.market;
    if (!market) {
      this.error.set('Your account has no market assigned. Contact Chubb support.');
      return;
    }

    const values = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);
    this.fieldErrors.set({});

    this.claimService
      .create({
        market,
        claimType: values.claimType,
        incidentDate: new Date(`${values.incidentDate}T00:00:00Z`).toISOString(),
        description: values.description,
        location: values.location,
        estimatedLoss: Number(values.estimatedLoss)
      })
      .subscribe({
        next: (claim) => {
          this.submitting.set(false);
          void this.router.navigate(['/claims', claim.id]);
        },
        error: (apiError: ApiError) => {
          this.submitting.set(false);
          this.error.set(apiError.message);
          this.fieldErrors.set(apiError.fieldErrors);
        }
      });
  }

  errorFor(field: string): string | null {
    const errors = this.fieldErrors()[field];
    return errors && errors.length > 0 ? errors[0] : null;
  }
}
