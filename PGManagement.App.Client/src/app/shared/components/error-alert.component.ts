import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-error-alert',
  standalone: true,
  template: `
    @if (message()) {
      <div class="alert-error" role="alert" data-testid="error-alert">
        <span class="alert-text">{{ message() }}</span>
        @if (dismissible()) {
          <button
            type="button"
            class="alert-close"
            aria-label="Dismiss error"
            data-testid="error-alert-dismiss"
            (click)="dismiss.emit()">
            ×
          </button>
        }
      </div>
    }
  `,
  styles: `
    .alert-error {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 0.75rem;
      padding: 0.75rem 1rem;
      background: var(--danger-soft);
      border: 1px solid #fecaca;
      border-radius: var(--radius-sm);
      color: var(--danger);
      font-size: 0.875rem;
      font-weight: 500;
      margin-bottom: 1rem;
    }
    .alert-close {
      background: none;
      border: none;
      color: inherit;
      font-size: 1.25rem;
      line-height: 1;
      cursor: pointer;
      min-width: 32px;
      min-height: 32px;
    }
  `,
})
export class ErrorAlertComponent {
  readonly message = input<string | null>(null);
  readonly dismissible = input(true);
  readonly dismiss = output<void>();
}
