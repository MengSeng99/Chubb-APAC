import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { ApiError } from '../../core/api.service';
import { homePathFor } from '../../core/guards';

interface DemoAccount {
  label: string;
  email: string;
  role: string;
}

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);

  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  readonly demoAccounts: DemoAccount[] = [
    { label: 'Alice Tan', email: 'claimant.au@chubb-demo.com', role: 'Claimant · Australia' },
    { label: 'Marcus Lee', email: 'claimant.sg@chubb-demo.com', role: 'Claimant · Singapore' },
    { label: 'Priya Nair', email: 'officer.au@chubb-demo.com', role: 'Claims officer · Australia' },
    { label: 'Wei Ling Tan', email: 'officer.sg@chubb-demo.com', role: 'Claims officer · Singapore' },
    { label: 'Grace Lim', email: 'manager.apac@chubb-demo.com', role: 'Manager · APAC' }
  ];

  readonly form = this.fb.nonNullable.group({
    email: ['claimant.au@chubb-demo.com', [Validators.required, Validators.email]],
    password: ['Chubb@2026', [Validators.required]]
  });

  useDemoAccount(account: DemoAccount): void {
    this.form.setValue({ email: account.email, password: 'Chubb@2026' });
    this.error.set(null);
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    const { email, password } = this.form.getRawValue();
    this.auth.login(email, password).subscribe({
      next: () => {
        this.submitting.set(false);
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        const target = returnUrl ?? homePathFor(this.auth.role());
        void this.router.navigateByUrl(target);
      },
      error: (apiError: ApiError) => {
        this.submitting.set(false);
        this.error.set(apiError.message);
      }
    });
  }
}
