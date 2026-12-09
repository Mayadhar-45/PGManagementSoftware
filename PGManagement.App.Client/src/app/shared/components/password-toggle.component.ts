import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-password-toggle',
  standalone: true,
  template: `
    <button
      type="button"
      class="eye-toggle-btn"
      [attr.aria-label]="visible() ? 'Hide password' : 'Show password'"
      [attr.title]="visible() ? 'Hide password' : 'Show password'"
      [attr.aria-pressed]="visible()"
      [attr.data-testid]="testId() || null"
      (click)="toggled.emit()">
      @if (visible()) {
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" width="18" height="18" aria-hidden="true">
          <path d="M3 3l18 18" stroke-linecap="round" />
          <path d="M10.58 10.58a2 2 0 002.84 2.84" stroke-linecap="round" />
          <path d="M9.88 5.09A9.77 9.77 0 0112 4.8c4.8 0 8.5 3.1 9.8 7.2a10.4 10.4 0 01-3.16 4.65M6.61 6.61A10.6 10.6 0 002.2 12c1.3 4.1 5 7.2 9.8 7.2a9.6 9.6 0 004.32-1" stroke-linecap="round" stroke-linejoin="round" />
        </svg>
      } @else {
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" width="18" height="18" aria-hidden="true">
          <path d="M2.2 12C3.5 7.9 7.2 4.8 12 4.8s8.5 3.1 9.8 7.2c-1.3 4.1-5 7.2-9.8 7.2S3.5 16.1 2.2 12z" stroke-linejoin="round" />
          <circle cx="12" cy="12" r="3" />
        </svg>
      }
    </button>
  `,
  styles: `
    .eye-toggle-btn {
      position: absolute;
      right: 0.375rem;
      top: 50%;
      transform: translateY(-50%);
      width: 32px;
      height: 32px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      border: none;
      border-radius: var(--radius-xs);
      background: transparent;
      color: var(--text-muted);
      cursor: pointer;
      transition: background-color 0.15s ease, color 0.15s ease;
    }
    .eye-toggle-btn:hover {
      background: var(--bg-muted);
      color: var(--text-primary);
    }
    .eye-toggle-btn:focus-visible {
      outline: 2px solid var(--primary);
      outline-offset: 1px;
    }
  `,
})
export class PasswordToggleComponent {
  readonly visible = input(false);
  readonly testId = input('');
  readonly toggled = output<void>();
}
