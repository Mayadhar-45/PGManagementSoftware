import { Component, input } from '@angular/core';

@Component({
  selector: 'app-skeleton-loader',
  standalone: true,
  template: `
    @if (variant() === 'cards') {
      <div class="stats-grid" aria-busy="true" data-testid="loading-indicator">
        @for (item of items; track $index) {
          <div class="card sk-card">
            <div class="skeleton sk-line-sm"></div>
            <div class="skeleton sk-line-lg"></div>
            <div class="skeleton sk-line-md"></div>
          </div>
        }
      </div>
    } @else {
      <div class="card sk-table" aria-busy="true" data-testid="loading-indicator">
        @for (item of items; track $index) {
          <div class="skeleton sk-row"></div>
        }
      </div>
    }
  `,
  styles: `
    .sk-card {
      display: flex;
      flex-direction: column;
      gap: 0.625rem;
    }
    .sk-line-sm { height: 12px; width: 48%; }
    .sk-line-lg { height: 26px; width: 65%; }
    .sk-line-md { height: 12px; width: 72%; }
    .sk-table {
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
    }
    .sk-row {
      height: 36px;
      width: 100%;
    }
  `,
})
export class SkeletonLoaderComponent {
  readonly variant = input<'cards' | 'table'>('cards');
  readonly count = input(4);

  protected get items(): number[] {
    return Array.from({ length: this.count() }, (_, i) => i);
  }
}
