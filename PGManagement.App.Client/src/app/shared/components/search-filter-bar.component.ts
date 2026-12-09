import { Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-search-filter-bar',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="filter-bar card">
      <div class="search-wrap">
        <svg class="search-icon" viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.75" aria-hidden="true">
          <circle cx="9" cy="9" r="6" />
          <path d="m14 14 4 4" stroke-linecap="round" />
        </svg>
        <input
          type="search"
          class="form-input search-input"
          [placeholder]="placeholder()"
          [ngModel]="query()"
          (ngModelChange)="queryChange.emit($event)"
          [attr.data-testid]="searchTestId()" />
      </div>
      <div class="filter-slots">
        <ng-content />
      </div>
    </div>
  `,
  styles: `
    .filter-bar {
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
      padding: 0.75rem 1rem;
      margin-bottom: 1rem;
    }
    @media (min-width: 768px) {
      .filter-bar {
        flex-direction: row;
        align-items: center;
        justify-content: space-between;
      }
    }
    .search-wrap {
      position: relative;
      flex: 1;
      max-width: 380px;
    }
    .search-icon {
      position: absolute;
      left: 0.75rem;
      top: 50%;
      transform: translateY(-50%);
      width: 16px;
      height: 16px;
      color: var(--text-muted);
      pointer-events: none;
    }
    .search-input {
      padding-left: 2.25rem;
      min-height: 38px;
      font-size: 0.875rem;
    }
    .filter-slots {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem;
    }
  `,
})
export class SearchFilterBarComponent {
  readonly query = input('');
  readonly placeholder = input('Search...');
  readonly searchTestId = input('search-input');
  readonly queryChange = output<string>();
}
