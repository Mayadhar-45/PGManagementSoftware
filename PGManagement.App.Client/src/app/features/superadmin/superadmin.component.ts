import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { SubscriptionPlan } from '../../core/models/subscription.models';
import {
  SuperAdminOverview,
  SuperAdminOwner,
  SuperAdminProperty,
  SuperAdminSubscription,
  SuperAdminTransaction,
} from '../../core/models/superadmin.models';
import { AuthService } from '../../core/services/auth.service';
import { SuperAdminApiService } from '../../core/services/superadmin-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { ModalDialogComponent } from '../../shared/components/modal-dialog.component';
import { SearchFilterBarComponent } from '../../shared/components/search-filter-bar.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

interface EditablePlanDraft {
  id: string;
  code: string;
  name: string;
  tagline: string;
  monthlyPriceInr: number;
  yearlyPriceInr: number;
  maxProperties: number;
  defaultTrialDays: number;
  isActive: boolean;
  entitlements: {
    featureKey: string;
    displayName: string;
    category: string;
    isEnabled: boolean;
    usageLimit: number | null;
  }[];
}

@Component({
  selector: 'app-superadmin',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    StatCardComponent,
    StatusBadgeComponent,
    SearchFilterBarComponent,
    ModalDialogComponent,
    ErrorAlertComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
  ],
  templateUrl: './superadmin.component.html',
  styleUrl: './superadmin.component.css',
})
export class SuperAdminComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  protected readonly authService = inject(AuthService);
  private readonly api = inject(SuperAdminApiService);
  private readonly toast = inject(ToastService);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly activeTab = signal<'subscriptions' | 'properties' | 'plans' | 'transactions'>(
    'subscriptions',
  );

  protected readonly overview = signal<SuperAdminOverview | null>(null);
  protected readonly owners = signal<SuperAdminOwner[]>([]);
  protected readonly properties = signal<SuperAdminProperty[]>([]);
  protected readonly subscriptions = signal<SuperAdminSubscription[]>([]);
  protected readonly plans = signal<SubscriptionPlan[]>([]);
  protected readonly transactions = signal<SuperAdminTransaction[]>([]);

  protected readonly searchQuery = signal('');
  protected readonly subStatusFilter = signal('');
  protected readonly defaultTrialDays = signal(30);
  protected readonly editingPlan = signal<EditablePlanDraft | null>(null);

  protected readonly activatingSub = signal<SuperAdminSubscription | null>(null);
  protected readonly extendingSub = signal<SuperAdminSubscription | null>(null);
  protected readonly statusTargetSub = signal<SuperAdminSubscription | null>(null);

  protected readonly activateForm = this.fb.nonNullable.group({
    planCode: ['Standard', [Validators.required]],
    billingCycle: [1 as 1 | 2, [Validators.required]],
    durationDays: [30, [Validators.required, Validators.min(1), Validators.max(1095)]],
    paymentReference: [''],
    notes: [''],
  });

  protected readonly extendForm = this.fb.nonNullable.group({
    additionalDays: [15, [Validators.required, Validators.min(1), Validators.max(365)]],
    notes: [''],
  });

  protected readonly statusForm = this.fb.nonNullable.group({
    status: [2, [Validators.required]],
    notes: [''],
  });

  protected readonly filteredSubscriptions = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const st = this.subStatusFilter();
    return this.subscriptions().filter((s) => {
      if (st && s.status !== st) {
        return false;
      }
      if (!q) {
        return true;
      }
      return (
        s.organizationName.toLowerCase().includes(q) ||
        s.ownerEmail.toLowerCase().includes(q) ||
        s.planName.toLowerCase().includes(q)
      );
    });
  });

  protected readonly filteredProperties = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    if (!q) {
      return this.properties();
    }
    return this.properties().filter(
      (p) =>
        p.name.toLowerCase().includes(q) ||
        p.organizationName.toLowerCase().includes(q) ||
        p.city.toLowerCase().includes(q),
    );
  });

  protected readonly ownerByOrg = computed(() => {
    const map = new Map<string, SuperAdminOwner>();
    for (const o of this.owners()) {
      map.set(o.organizationId, o);
    }
    return map;
  });

  ngOnInit(): void {
    this.loadAll();
  }

  protected loadAll(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    forkJoin({
      overview: this.api.getOverview(),
      owners: this.api.getOwners(),
      properties: this.api.getProperties(),
      subscriptions: this.api.getSubscriptions(),
      plans: this.api.getPlans(),
      trialSetting: this.api.getDefaultTrialDays(),
      transactions: this.api.getTransactions(),
    }).subscribe({
      next: (res) => {
        this.overview.set(res.overview);
        this.owners.set(res.owners);
        this.properties.set(res.properties);
        this.subscriptions.set(res.subscriptions);
        this.plans.set(res.plans);
        this.defaultTrialDays.set(res.trialSetting.defaultTrialDays);
        this.transactions.set(res.transactions);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load Super Admin console.'));
      },
    });
  }

  protected openActivate(sub: SuperAdminSubscription): void {
    this.activatingSub.set(sub);
    this.activateForm.reset({
      planCode: sub.planCode || 'Standard',
      billingCycle: sub.billingCycle === 'Yearly' ? 2 : 1,
      durationDays: sub.billingCycle === 'Yearly' ? 365 : 30,
      paymentReference: '',
      notes: '',
    });
  }

  protected submitActivate(): void {
    const sub = this.activatingSub();
    if (!sub || this.activateForm.invalid) {
      return;
    }
    this.saving.set(true);
    const val = this.activateForm.getRawValue();

    this.api
      .activateSubscription(sub.organizationId, {
        planCode: val.planCode,
        billingCycle: Number(val.billingCycle) as 1 | 2,
        durationDays: Number(val.durationDays),
        paymentReference: val.paymentReference.trim() || null,
        notes: val.notes.trim() || null,
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.activatingSub.set(null);
          this.toast.success('Subscription activated', `${sub.organizationName} -> ${val.planCode}`);
          this.loadAll();
        },
        error: (err) => {
          this.saving.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Activation failed.'));
        },
      });
  }

  protected openExtend(sub: SuperAdminSubscription): void {
    this.extendingSub.set(sub);
    this.extendForm.reset({ additionalDays: 15, notes: '' });
  }

  protected submitExtend(): void {
    const sub = this.extendingSub();
    if (!sub || this.extendForm.invalid) {
      return;
    }
    this.saving.set(true);
    const val = this.extendForm.getRawValue();

    this.api
      .extendSubscription(sub.organizationId, {
        additionalDays: Number(val.additionalDays),
        notes: val.notes.trim() || null,
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.extendingSub.set(null);
          this.toast.success('Trial / expiry extended', `+${val.additionalDays} days for ${sub.organizationName}`);
          this.loadAll();
        },
        error: (err) => {
          this.saving.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Extension failed.'));
        },
      });
  }

  protected openStatusModal(sub: SuperAdminSubscription): void {
    const map: Record<string, number> = {
      Trial: 1,
      Active: 2,
      PaymentPending: 3,
      Expired: 4,
      Cancelled: 5,
      Suspended: 6,
    };
    this.statusTargetSub.set(sub);
    this.statusForm.reset({
      status: map[sub.status] ?? 2,
      notes: sub.adminNotes ?? '',
    });
  }

  protected submitStatusUpdate(): void {
    const sub = this.statusTargetSub();
    if (!sub || this.statusForm.invalid) {
      return;
    }
    this.saving.set(true);
    const val = this.statusForm.getRawValue();

    this.api
      .updateSubscriptionStatus(sub.organizationId, {
        status: Number(val.status),
        notes: val.notes.trim() || null,
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.statusTargetSub.set(null);
          this.toast.success('Subscription status updated', sub.organizationName);
          this.loadAll();
        },
        error: (err) => {
          this.saving.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Failed to update status.'));
        },
      });
  }

  protected saveDefaultTrialDays(): void {
    const days = Number(this.defaultTrialDays());
    if (Number.isNaN(days) || days < 1 || days > 365) {
      this.errorMessage.set('Default trial days must be between 1 and 365.');
      return;
    }

    this.saving.set(true);
    this.api.updateDefaultTrialDays(days).subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success('Trial setting saved', `Default free trial set to ${days} days.`);
      },
      error: (err) => {
        this.saving.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to update trial setting.'));
      },
    });
  }

  protected openEditPlan(plan: SubscriptionPlan): void {
    this.editingPlan.set({
      id: plan.id,
      code: plan.code,
      name: plan.name,
      tagline: plan.tagline,
      monthlyPriceInr: plan.monthlyPriceInr,
      yearlyPriceInr: plan.yearlyPriceInr,
      maxProperties: plan.maxProperties,
      defaultTrialDays: plan.defaultTrialDays,
      isActive: plan.isActive,
      entitlements: plan.entitlements.map((e) => ({ ...e })),
    });
  }

  protected savePlanConfig(): void {
    const draft = this.editingPlan();
    if (!draft) {
      return;
    }
    this.saving.set(true);

    this.api
      .updatePlan(draft.id, {
        name: draft.name.trim(),
        tagline: draft.tagline.trim(),
        monthlyPriceInr: Number(draft.monthlyPriceInr),
        yearlyPriceInr: Number(draft.yearlyPriceInr),
        maxProperties: Number(draft.maxProperties),
        defaultTrialDays: Number(draft.defaultTrialDays),
        isActive: draft.isActive,
        entitlements: draft.entitlements.map((e) => ({
          featureKey: e.featureKey,
          isEnabled: e.isEnabled,
          usageLimit: e.usageLimit,
        })),
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.editingPlan.set(null);
          this.toast.success('Plan configuration updated', `${draft.name} saved.`);
          this.loadAll();
        },
        error: (err) => {
          this.saving.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Failed to update plan.'));
        },
      });
  }
}
