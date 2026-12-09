import { Component, input } from '@angular/core';

@Component({
  selector: 'app-loading-spinner',
  standalone: true,
  template: `
    <div class="loading-box" data-testid="loading-indicator" role="status" aria-live="polite">
      <div class="spinner" aria-hidden="true"></div>
      <span>{{ message() }}</span>
    </div>
  `,
  styles: `
    .loading-box {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 0.75rem;
      padding: 2.5rem 1rem;
      color: var(--text-secondary);
      font-size: 0.9375rem;
    }
    .spinner {
      width: 32px;
      height: 32px;
      border: 3px solid var(--border-color);
      border-top-color: var(--primary);
      border-radius: 50%;
      animation: spin 0.75s linear infinite;
    }
    @keyframes spin {
      to { transform: rotate(360deg); }
    }
  `,
})
export class LoadingSpinnerComponent {
  readonly message = input('Loading...');
}
