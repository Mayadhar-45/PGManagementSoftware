import { Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  standalone: true,
  template: `
    @if (totalItems() > pageSize()) {
      <div class="pagination-bar" data-testid="pagination-bar">
        <span class="pagination-meta">
          Showing {{ startItem() }}–{{ endItem() }} of {{ totalItems() }}
        </span>
        <div class="pagination-actions">
          <button
            type="button"
            class="btn btn-secondary btn-sm"
            [disabled]="page() <= 1"
            (click)="pageChange.emit(page() - 1)">
            Previous
          </button>
          <span class="page-indicator">Page {{ page() }} of {{ totalPages() }}</span>
          <button
            type="button"
            class="btn btn-secondary btn-sm"
            [disabled]="page() >= totalPages()"
            (click)="pageChange.emit(page() + 1)">
            Next
          </button>
        </div>
      </div>
    }
  `,
  styles: `
    .pagination-bar {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 0.75rem;
      padding: 0.875rem 0 0;
    }
    .pagination-meta,
    .page-indicator {
      font-size: 0.8125rem;
      color: var(--text-muted);
    }
    .pagination-actions {
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
  `,
})
export class PaginationComponent {
  readonly page = input(1);
  readonly pageSize = input(10);
  readonly totalItems = input(0);
  readonly pageChange = output<number>();

  protected readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalItems() / Math.max(1, this.pageSize()))),
  );
  protected readonly startItem = computed(() =>
    this.totalItems() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1,
  );
  protected readonly endItem = computed(() =>
    Math.min(this.totalItems(), this.page() * this.pageSize()),
  );
}
