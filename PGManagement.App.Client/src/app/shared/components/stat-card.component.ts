import { Component, input } from '@angular/core';

@Component({
  selector: 'app-stat-card',
  standalone: true,
  template: `
    <article class="stat-card card card-interactive" [attr.data-accent]="valueTone()" [attr.data-testid]="testId() || null">
      <div class="stat-top">
        <span class="stat-label">{{ label() }}</span>
        @if (badge()) {
          <span class="badge" [class]="'badge badge-' + badgeTone()">{{ badge() }}</span>
        }
      </div>
      <div class="stat-value" [class]="'stat-value tone-' + valueTone()">{{ value() }}</div>
      @if (hint()) {
        <div class="stat-hint">{{ hint() }}</div>
      }
    </article>
  `,
  styles: `
    .stat-card {
      display: flex;
      flex-direction: column;
      gap: 0.375rem;
      border-top: 3px solid var(--border-color);
    }
    .stat-card[data-accent='primary'] { border-top-color: var(--primary); }
    .stat-card[data-accent='success'] { border-top-color: var(--success); }
    .stat-card[data-accent='warning'] { border-top-color: var(--warning); }
    .stat-card[data-accent='danger'] { border-top-color: var(--danger); }
    .stat-top {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 0.5rem;
    }
    .stat-label {
      font-size: 0.78rem;
      font-weight: 600;
      color: var(--text-muted);
    }
    .stat-value {
      font-size: 1.5rem;
      font-weight: 700;
      letter-spacing: -0.025em;
      font-variant-numeric: tabular-nums;
      color: var(--text-primary);
      line-height: 1.2;
    }
    .tone-success { color: var(--success); }
    .tone-warning { color: var(--warning); }
    .tone-danger { color: var(--danger); }
    .tone-primary { color: var(--primary); }
    .stat-hint {
      font-size: 0.75rem;
      color: var(--text-secondary);
    }
  `,
})
export class StatCardComponent {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly hint = input<string>('');
  readonly badge = input<string>('');
  readonly badgeTone = input<'success' | 'warning' | 'danger' | 'info' | 'primary' | 'neutral'>('neutral');
  readonly valueTone = input<'default' | 'success' | 'warning' | 'danger' | 'primary'>('default');
  readonly testId = input<string>('');
}
