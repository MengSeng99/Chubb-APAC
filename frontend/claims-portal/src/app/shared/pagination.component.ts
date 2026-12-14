import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  standalone: true,
  template: `
    @if (totalPages > 0) {
      <div class="pagination">
        <span class="muted">Page {{ page }} of {{ totalPages }} · {{ totalCount }} record(s)</span>
        <div class="pagination-actions">
          <button type="button" class="btn btn-secondary btn-sm" [disabled]="page <= 1" (click)="pageChange.emit(page - 1)">
            Previous
          </button>
          <button
            type="button"
            class="btn btn-secondary btn-sm"
            [disabled]="page >= totalPages"
            (click)="pageChange.emit(page + 1)">
            Next
          </button>
        </div>
      </div>
    }
  `
})
export class PaginationComponent {
  @Input() page = 1;
  @Input() totalPages = 0;
  @Input() totalCount = 0;
  @Output() pageChange = new EventEmitter<number>();
}
