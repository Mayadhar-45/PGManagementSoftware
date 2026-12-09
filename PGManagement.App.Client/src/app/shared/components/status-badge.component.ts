import { Component, computed, input } from '@angular/core';

export type BadgeTone = 'success' | 'warning' | 'danger' | 'info' | 'primary' | 'neutral';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `
    <span class="badge" [class]="'badge badge-' + resolvedTone()" [attr.data-testid]="testId() || null">
      <span class="status-dot" aria-hidden="true"></span>
      {{ label() || status() }}
    </span>
  `,
  styles: `
    .status-dot {
      width: 6px;
      height: 6px;
      border-radius: 50%;
      background: currentColor;
      flex-shrink: 0;
    }
  `,
})
export class StatusBadgeComponent {
  readonly status = input<string>('');
  readonly label = input<string>('');
  readonly tone = input<BadgeTone | null>(null);
  readonly testId = input<string>('');

  protected readonly resolvedTone = computed<BadgeTone>(() => {
    const explicit = this.tone();
    if (explicit) {
      return explicit;
    }

    const normalized = this.status().trim().toLowerCase();
    if (['paid', 'active', 'approved', 'vacant', 'available'].includes(normalized)) {
      return 'success';
    }
    if (['pending', 'partial', 'trial', 'noticeperiod', 'paymentpending', 'formsubmitted', 'linkgenerated'].includes(normalized)) {
      return 'warning';
    }
    if (['overdue', 'expired', 'rejected', 'suspended', 'cancelled', 'failed'].includes(normalized)) {
      return 'danger';
    }
    if (['occupied', 'full', 'reserved'].includes(normalized)) {
      return 'info';
    }
    return 'neutral';
  });
}
