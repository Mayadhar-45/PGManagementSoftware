import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-feature-lock-banner',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="lock-banner card" role="status" data-testid="feature-lock-banner">
      <div class="lock-copy">
        <span class="badge badge-warning">{{ requiredPlan() }} Feature</span>
        <h3 class="lock-title">{{ title() }}</h3>
        <p class="lock-desc">{{ description() }}</p>
      </div>
      <a routerLink="/subscription" class="btn btn-primary" data-testid="upgrade-plan-cta">
        {{ ctaLabel() }}
      </a>
    </div>
  `,
  styles: `
    .lock-banner {
      display: flex;
      flex-direction: column;
      gap: 1rem;
      border-color: var(--warning-border);
      background: linear-gradient(135deg, #fffdf7 0%, #ffffff 100%);
    }
    @media (min-width: 640px) {
      .lock-banner {
        flex-direction: row;
        align-items: center;
        justify-content: space-between;
      }
    }
    .lock-copy {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: 0.375rem;
    }
    .lock-title {
      margin: 0;
      font-size: 1rem;
      font-weight: 700;
      color: var(--text-primary);
    }
    .lock-desc {
      margin: 0;
      font-size: 0.875rem;
      color: var(--text-secondary);
      max-width: 620px;
    }
  `,
})
export class FeatureLockBannerComponent {
  readonly title = input.required<string>();
  readonly description = input.required<string>();
  readonly requiredPlan = input('Standard / Premium');
  readonly ctaLabel = input('Upgrade Plan');
}
