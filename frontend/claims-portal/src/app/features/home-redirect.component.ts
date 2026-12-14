import { Component, OnInit, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { homePathFor } from '../core/guards';

@Component({
  selector: 'app-home-redirect',
  standalone: true,
  template: `<p class="muted">Loading your workspace…</p>`
})
export class HomeRedirectComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  ngOnInit(): void {
    void this.router.navigateByUrl(homePathFor(this.auth.role()));
  }
}
