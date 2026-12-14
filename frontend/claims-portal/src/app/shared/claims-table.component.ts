import { Component, Input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ClaimSummary } from '../core/models';
import { StatusBadgeComponent } from './status-badge.component';
import { MoneyPipe } from './money.pipe';

@Component({
  selector: 'app-claims-table',
  standalone: true,
  imports: [RouterLink, DatePipe, StatusBadgeComponent, MoneyPipe],
  template: `
    <div class="table-wrap">
      <table class="table">
        <thead>
          <tr>
            <th>Claim</th>
            @if (showClaimant) {
              <th>Claimant</th>
            }
            <th>Market / type</th>
            <th>Incident date</th>
            <th>Estimated loss</th>
            <th>Status</th>
            <th>Officer</th>
            <th>Updated</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          @for (claim of claims; track claim.id) {
            <tr>
              <td>
                <a class="claim-link" [routerLink]="['/claims', claim.id]">{{ claim.claimNumber }}</a>
              </td>
              @if (showClaimant) {
                <td>{{ claim.claimantName }}</td>
              }
              <td>{{ claim.market }} · {{ claim.claimType }}</td>
              <td>{{ claim.incidentDateUtc | date: 'dd MMM yyyy' }}</td>
              <td>{{ claim.estimatedLoss | money: claim.market }}</td>
              <td><app-status-badge [status]="claim.status" /></td>
              <td>{{ claim.assignedOfficerName ?? 'Unassigned' }}</td>
              <td class="nowrap">{{ claim.updatedAtUtc | date: 'dd MMM yyyy, HH:mm' }}</td>
              <td class="text-right">
                <a class="btn btn-secondary btn-sm" [routerLink]="['/claims', claim.id]">Open</a>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class ClaimsTableComponent {
  @Input({ required: true }) claims: ClaimSummary[] = [];
  @Input() showClaimant = true;
}
