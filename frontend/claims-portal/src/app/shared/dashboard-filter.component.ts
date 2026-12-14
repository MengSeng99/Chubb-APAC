import { Component, EventEmitter, Output, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { CLAIM_TYPES, ClaimType, DashboardFilter, MARKETS, MarketCode } from '../core/models';

@Component({
  selector: 'app-dashboard-filter',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="apply()" class="toolbar">
      <div class="form-field">
        <label for="filterMarket">Market</label>
        <select id="filterMarket" formControlName="market">
          <option value="">All markets</option>
          @for (market of markets; track market) {
            <option [value]="market">{{ market }}</option>
          }
        </select>
      </div>
      <div class="form-field">
        <label for="filterType">Claim type</label>
        <select id="filterType" formControlName="claimType">
          <option value="">All types</option>
          @for (type of types; track type) {
            <option [value]="type">{{ type }}</option>
          }
        </select>
      </div>
      <div class="form-field">
        <label for="filterFrom">Created from</label>
        <input id="filterFrom" type="date" formControlName="createdFrom" />
      </div>
      <div class="form-field">
        <label for="filterTo">Created to</label>
        <input id="filterTo" type="date" formControlName="createdTo" />
      </div>
      <button type="submit" class="btn btn-primary btn-sm">Apply</button>
      <button type="button" class="btn btn-secondary btn-sm" (click)="reset()">Reset</button>
    </form>
  `
})
export class DashboardFilterComponent {
  private readonly fb = inject(FormBuilder);

  @Output() filterChange = new EventEmitter<DashboardFilter>();

  readonly markets = MARKETS;
  readonly types = CLAIM_TYPES;

  readonly form = this.fb.nonNullable.group({
    market: [''],
    claimType: [''],
    createdFrom: [''],
    createdTo: ['']
  });

  apply(resetPage = true): void {
    const values = this.form.getRawValue();
    this.filterChange.emit({
      market: (values.market || null) as MarketCode | null,
      claimType: (values.claimType || null) as ClaimType | null,
      createdFrom: values.createdFrom ? `${values.createdFrom}T00:00:00Z` : null,
      createdTo: values.createdTo ? `${values.createdTo}T23:59:59Z` : null
    });
    void resetPage;
  }

  reset(): void {
    this.form.reset({ market: '', claimType: '', createdFrom: '', createdTo: '' });
    this.filterChange.emit({ market: null, claimType: null, createdFrom: null, createdTo: null });
  }
}
