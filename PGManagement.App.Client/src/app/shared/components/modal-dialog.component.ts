import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-modal-dialog',
  standalone: true,
  template: `
    @if (open()) {
      <div class="modal-backdrop" (click)="closeOnBackdrop() && closed.emit()">
        <div
          class="modal-shell card"
          [style.max-width]="maxWidth()"
          role="dialog"
          aria-modal="true"
          [attr.data-testid]="testId() || 'modal-dialog'"
          (click)="$event.stopPropagation()">
          <header class="modal-head">
            <div>
              <h2 class="modal-title">{{ title() }}</h2>
              @if (subtitle()) {
                <p class="modal-subtitle">{{ subtitle() }}</p>
              }
            </div>
            <button
              type="button"
              class="icon-btn"
              aria-label="Close modal"
              data-testid="modal-close-btn"
              (click)="closed.emit()">
              ×
            </button>
          </header>
          <div class="modal-body">
            <ng-content />
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    .modal-backdrop {
      position: fixed;
      inset: 0;
      z-index: 1000;
      background: rgba(15, 23, 42, 0.52);
      backdrop-filter: blur(2px);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 1rem;
    }
    .modal-shell {
      width: 100%;
      max-height: 90vh;
      display: flex;
      flex-direction: column;
      padding: 0;
      overflow: hidden;
      box-shadow: var(--shadow-lg);
    }
    .modal-head {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 1rem;
      padding: 1.125rem 1.25rem;
      border-bottom: 1px solid var(--border-color);
    }
    .modal-title {
      margin: 0;
      font-size: 1.0625rem;
      font-weight: 700;
    }
    .modal-subtitle {
      margin: 0.25rem 0 0;
      font-size: 0.8125rem;
      color: var(--text-muted);
    }
    .modal-body {
      padding: 1.25rem;
      overflow-y: auto;
    }
  `,
})
export class ModalDialogComponent {
  readonly open = input(false);
  readonly title = input.required<string>();
  readonly subtitle = input<string>('');
  readonly maxWidth = input('560px');
  readonly closeOnBackdrop = input(true);
  readonly testId = input('');
  readonly closed = output<void>();
}
