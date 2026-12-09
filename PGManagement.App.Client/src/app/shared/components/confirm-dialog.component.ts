import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  template: `
    @if (open()) {
      <div class="dialog-backdrop" (click)="cancel.emit()">
        <div
          class="dialog-panel card"
          role="dialog"
          aria-modal="true"
          data-testid="confirm-dialog"
          (click)="$event.stopPropagation()">
          <h2 class="dialog-title">{{ title() }}</h2>
          <p class="dialog-message">{{ message() }}</p>
          <div class="dialog-actions">
            <button
              type="button"
              class="btn btn-secondary"
              data-testid="confirm-dialog-cancel"
              (click)="cancel.emit()">
              {{ cancelLabel() }}
            </button>
            <button
              type="button"
              class="btn"
              [class.btn-danger]="destructive()"
              [class.btn-primary]="!destructive()"
              data-testid="confirm-dialog-confirm"
              (click)="confirm.emit()">
              {{ confirmLabel() }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    .dialog-backdrop {
      position: fixed;
      inset: 0;
      z-index: 1000;
      background: rgba(15, 23, 42, 0.55);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 1rem;
    }
    .dialog-panel {
      width: 100%;
      max-width: 420px;
      padding: 1.5rem;
      box-shadow: var(--shadow-md);
    }
    .dialog-title {
      margin: 0 0 0.5rem;
      font-size: 1.125rem;
      font-weight: 700;
    }
    .dialog-message {
      margin: 0 0 1.25rem;
      font-size: 0.9375rem;
      color: var(--text-secondary);
    }
    .dialog-actions {
      display: flex;
      flex-direction: column-reverse;
      gap: 0.5rem;
    }
    @media (min-width: 480px) {
      .dialog-actions {
        flex-direction: row;
        justify-content: flex-end;
      }
    }
  `,
})
export class ConfirmDialogComponent {
  readonly open = input(false);
  readonly title = input('Confirm Action');
  readonly message = input('Are you sure you want to continue?');
  readonly confirmLabel = input('Confirm');
  readonly cancelLabel = input('Cancel');
  readonly destructive = input(true);

  readonly confirm = output<void>();
  readonly cancel = output<void>();
}
