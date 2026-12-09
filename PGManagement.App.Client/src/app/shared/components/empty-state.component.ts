import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  template: `
    <div class="empty-box card" data-testid="empty-state">
      <h3 class="empty-title">{{ title() }}</h3>
      @if (description()) {
        <p class="empty-desc">{{ description() }}</p>
      }
      @if (actionLabel()) {
        <button
          type="button"
          class="btn btn-primary"
          [attr.data-testid]="actionTestId()"
          (click)="action.emit()">
          {{ actionLabel() }}
        </button>
      }
    </div>
  `,
  styles: `
    .empty-box {
      text-align: center;
      padding: 2.5rem 1.25rem;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 0.75rem;
    }
    .empty-title {
      margin: 0;
      font-size: 1.0625rem;
      font-weight: 600;
    }
    .empty-desc {
      margin: 0;
      color: var(--text-secondary);
      font-size: 0.875rem;
      max-width: 400px;
    }
  `,
})
export class EmptyStateComponent {
  readonly title = input.required<string>();
  readonly description = input('');
  readonly actionLabel = input('');
  readonly actionTestId = input('empty-state-action');
  readonly action = output<void>();
}
