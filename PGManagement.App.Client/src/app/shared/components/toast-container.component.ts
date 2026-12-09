import { Component, inject } from '@angular/core';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-toast-container',
  standalone: true,
  template: `
    <div class="toast-stack" aria-live="polite" aria-atomic="true" data-testid="toast-container">
      @for (toast of toastService.toasts(); track toast.id) {
        <div class="toast-item" [attr.data-tone]="toast.tone" role="status" data-testid="toast-item">
          <div class="toast-content">
            <div class="toast-title">{{ toast.title }}</div>
            @if (toast.message) {
              <div class="toast-msg">{{ toast.message }}</div>
            }
          </div>
          <button
            type="button"
            class="toast-close"
            aria-label="Close notification"
            (click)="toastService.dismiss(toast.id)">
            ×
          </button>
        </div>
      }
    </div>
  `,
  styles: `
    .toast-stack {
      position: fixed;
      top: 1rem;
      right: 1rem;
      z-index: 1200;
      display: flex;
      flex-direction: column;
      gap: 0.625rem;
      width: min(380px, calc(100vw - 2rem));
      pointer-events: none;
    }
    .toast-item {
      pointer-events: auto;
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 0.75rem;
      padding: 0.8125rem 0.9375rem;
      border-radius: var(--radius-md);
      background: var(--bg-surface);
      border: 1px solid var(--border-color);
      box-shadow: var(--shadow-md);
      border-left-width: 4px;
    }
    .toast-item[data-tone='success'] { border-left-color: var(--success); }
    .toast-item[data-tone='error'] { border-left-color: var(--danger); }
    .toast-item[data-tone='warning'] { border-left-color: var(--warning); }
    .toast-item[data-tone='info'] { border-left-color: var(--info); }
    .toast-title {
      font-size: 0.875rem;
      font-weight: 600;
      color: var(--text-primary);
    }
    .toast-msg {
      margin-top: 0.125rem;
      font-size: 0.8125rem;
      color: var(--text-secondary);
    }
    .toast-close {
      background: none;
      border: none;
      color: var(--text-muted);
      font-size: 1.125rem;
      line-height: 1;
      cursor: pointer;
      padding: 0.125rem 0.25rem;
    }
  `,
})
export class ToastContainerComponent {
  protected readonly toastService = inject(ToastService);
}
