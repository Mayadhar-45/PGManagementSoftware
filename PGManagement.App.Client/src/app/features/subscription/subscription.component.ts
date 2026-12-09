import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import {
  CurrentSubscription,
  SubscriptionPlan,
  SubscriptionTransaction,
} from '../../core/models/subscription.models';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-subscription',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    ErrorAlertComponent,
    EmptyStateComponent,
    ConfirmDialogComponent,
  ],
  templateUrl: './subscription.component.html',
  styleUrl: './subscription.component.css',
})
export class SubscriptionComponent implements OnInit {
  protected readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly toast = inject(ToastService);

  protected readonly loading = signal(true);
  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly billingCycle = signal<1 | 2>(1);

  protected readonly plans = signal<SubscriptionPlan[]>([]);
  protected readonly current = signal<CurrentSubscription | null>(null);
  protected readonly transactions = signal<SubscriptionTransaction[]>([]);
  protected readonly pendingUpgradePlan = signal<SubscriptionPlan | null>(null);

  protected readonly allFeatureRows = computed(() => {
    const list = this.plans();
    if (list.length === 0) {
      return [];
    }
    return list[list.length - 1].entitlements.map((item) => ({
      featureKey: item.featureKey,
      displayName: item.displayName,
      category: item.category,
      enabledByPlan: list.map((p) =>
        p.entitlements.some((e) => e.featureKey === item.featureKey && e.isEnabled),
      ),
    }));
  });

  ngOnInit(): void {
    this.loadData();
  }

  protected priceFor(plan: SubscriptionPlan): number {
    return this.billingCycle() === 2 ? plan.yearlyPriceInr : plan.monthlyPriceInr;
  }

  protected canUpgradeTo(plan: SubscriptionPlan): boolean {
    const cur = this.current();
    if (!cur) {
      return false;
    }
    const order: Record<string, number> = { Basic: 1, Standard: 2, Premium: 3 };
    return (order[plan.code] ?? 0) > (order[cur.planCode] ?? 0);
  }

  protected confirmUpgrade(plan: SubscriptionPlan): void {
    this.pendingUpgradePlan.set(plan);
  }

  protected executeUpgrade(): void {
    const plan = this.pendingUpgradePlan();
    if (!plan) {
      return;
    }
    this.pendingUpgradePlan.set(null);
    this.submitting.set(true);
    this.errorMessage.set(null);

    this.subscriptionApi
      .requestUpgrade({ planCode: plan.code, billingCycle: this.billingCycle() })
      .subscribe({
        next: (tx) => {
          this.submitting.set(false);
          this.toast.success(
            'Upgrade request created',
            `Invoice ${tx.invoiceNumber} generated (${tx.status}). Contact Super Admin for Phase 1 manual activation.`,
          );
          this.loadData();
        },
        error: (err) => {
          this.submitting.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Failed to request plan upgrade.'));
        },
      });
  }

  protected requestRenewal(): void {
    this.submitting.set(true);
    this.errorMessage.set(null);

    this.subscriptionApi.requestRenewal({ billingCycle: this.billingCycle() }).subscribe({
      next: (tx) => {
        this.submitting.set(false);
        this.toast.success(
          'Renewal request logged',
          `Invoice ${tx.invoiceNumber} submitted for activation.`,
        );
        this.loadData();
      },
      error: (err) => {
        this.submitting.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to request subscription renewal.'));
      },
    });
  }

  private loadData(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    forkJoin({
      plans: this.subscriptionApi.getAvailablePlans(),
      current: this.subscriptionApi.getCurrent(),
      transactions: this.subscriptionApi.getTransactions(),
    }).subscribe({
      next: ({ plans, current, transactions }) => {
        this.plans.set(plans);
        this.current.set(current);
        this.transactions.set(transactions);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load subscription details.'));
      },
    });
  }
}
