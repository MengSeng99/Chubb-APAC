import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { homePathFor } from '../core/guards';

@Component({
  selector: 'app-forbidden',
  standalone: true,
  template: `
    <div class="card">
      <div class="card-body">
        <h1>Access denied</h1>
        <p class="muted">Your role does not include this page. The API also rejects unauthorized requests.</p>
        <button type="button" class="btn btn-primary" style="margin-top: 16px" (click)="goHome()">
          Back to my dashboard
        </button>
      </div>
    </div>
  `
})
export class ForbiddenComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  goHome(): void {
    void this.router.navigateByUrl(homePathFor(this.auth.role()));
  }
}
