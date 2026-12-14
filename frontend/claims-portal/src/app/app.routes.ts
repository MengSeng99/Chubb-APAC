import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards';
import { ShellComponent } from './layout/shell.component';
import { LoginComponent } from './features/auth/login.component';
import { HomeRedirectComponent } from './features/home-redirect.component';
import { ForbiddenComponent } from './features/forbidden.component';
import { ClaimantDashboardComponent } from './features/claimant/claimant-dashboard.component';
import { MyClaimsComponent } from './features/claimant/my-claims.component';
import { SubmitClaimComponent } from './features/claimant/submit-claim.component';
import { OfficerDashboardComponent } from './features/officer/officer-dashboard.component';
import { ClaimsInboxComponent } from './features/officer/claims-inbox.component';
import { AssignedClaimsComponent } from './features/officer/assigned-claims.component';
import { ManagerDashboardComponent } from './features/manager/manager-dashboard.component';
import { ClaimsOverviewComponent } from './features/manager/claims-overview.component';
import { ExposureComponent } from './features/manager/exposure.component';
import { WorkloadComponent } from './features/manager/workload.component';
import { ClaimsByStatusComponent } from './features/manager/claims-by-status.component';
import { ClaimDetailComponent } from './features/claims/claim-detail.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent, canActivate: [guestGuard] },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'home' },
      { path: 'home', component: HomeRedirectComponent },
      { path: 'forbidden', component: ForbiddenComponent },
      {
        path: 'claimant',
        canActivate: [roleGuard(['Claimant'])],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
          { path: 'dashboard', component: ClaimantDashboardComponent },
          { path: 'claims', component: MyClaimsComponent },
          { path: 'claims/new', component: SubmitClaimComponent }
        ]
      },
      {
        path: 'officer',
        canActivate: [roleGuard(['ClaimsOfficer', 'Manager'])],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
          { path: 'dashboard', component: OfficerDashboardComponent },
          { path: 'inbox', component: ClaimsInboxComponent },
          { path: 'assigned', component: AssignedClaimsComponent }
        ]
      },
      {
        path: 'manager',
        canActivate: [roleGuard(['Manager'])],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
          { path: 'dashboard', component: ManagerDashboardComponent },
          { path: 'claims', component: ClaimsOverviewComponent },
          { path: 'exposure', component: ExposureComponent },
          { path: 'workload', component: WorkloadComponent },
          { path: 'by-status', component: ClaimsByStatusComponent }
        ]
      },
      { path: 'claims/:id', component: ClaimDetailComponent }
    ]
  },
  { path: '**', redirectTo: 'home' }
];
