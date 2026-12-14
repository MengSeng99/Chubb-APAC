import { Component, Input } from '@angular/core';
import { ClaimStatus } from '../core/models';
import { statusLabel } from '../core/format';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `<span [class]="'badge badge-' + cssClass">{{ label }}</span>`
})
export class StatusBadgeComponent {
  @Input({ required: true }) status!: ClaimStatus;

  get label(): string {
    return statusLabel(this.status);
  }

  get cssClass(): string {
    switch (this.status) {
      case 'Submitted':
        return 'neutral';
      case 'UnderReview':
        return 'info';
      case 'InformationRequired':
        return 'warning';
      case 'Assessment':
        return 'accent';
      case 'Approved':
        return 'success';
      case 'Rejected':
        return 'danger';
      case 'Settled':
        return 'settled';
      default:
        return 'neutral';
    }
  }
}
