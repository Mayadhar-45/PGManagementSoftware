import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  RentCollectionSummaryDto,
  RentPaymentDto,
  RentRecordDto,
} from '../../core/models/finance.models';
import { TenantSummaryDto } from '../../core/models/tenant.models';
import { PropertyContextService } from '../../core/services/property-context.service';
import { RentApiService } from '../../core/services/rent-api.service';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { TenantApiService } from '../../core/services/tenant-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { MONTH_OPTIONS, monthLabel, yearOptions } from '../../core/utils/date.util';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { FeatureLockBannerComponent } from '../../shared/components/feature-lock-banner.component';
import { ModalDialogComponent } from '../../shared/components/modal-dialog.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { SearchFilterBarComponent } from '../../shared/components/search-filter-bar.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-rent',
  standalone: true,
  imports: [
    CurrencyPipe,
    FormsModule,
    ReactiveFormsModule,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorAlertComponent,
    StatCardComponent,
    StatusBadgeComponent,
    SearchFilterBarComponent,
    ModalDialogComponent,
    ConfirmDialogComponent,
    PaginationComponent,
    FeatureLockBannerComponent,
  ],
  templateUrl: './rent.component.html',
  styleUrl: './rent.component.css',
})
export class RentComponent {
  private readonly fb = inject(FormBuilder);
  protected readonly propertyContext = inject(PropertyContextService);
  protected readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly tenantApi = inject(TenantApiService);
  private readonly rentApi = inject(RentApiService);
  private readonly toast = inject(ToastService);

  private readonly now = new Date();
  protected readonly months = MONTH_OPTIONS;
  protected readonly years = yearOptions(this.now.getFullYear());
  protected readonly monthLabel = monthLabel;

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly modalError = signal<string | null>(null);
  protected readonly activeTab = signal<'records' | 'payments'>('records');

  protected readonly properties = this.propertyContext.properties;
  protected readonly tenants = signal<TenantSummaryDto[]>([]);
  protected readonly records = signal<RentRecordDto[]>([]);
  protected readonly payments = signal<RentPaymentDto[]>([]);
  protected readonly summary = signal<RentCollectionSummaryDto | null>(null);

  protected readonly selectedPropertyId = this.propertyContext.selectedPropertyId;
  protected readonly selectedYear = signal(this.now.getFullYear());
  protected readonly selectedMonth = signal(this.now.getMonth() + 1);
  protected readonly searchQuery = signal('');
  protected readonly statusFilter = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = 10;

  protected readonly showPaymentForm = signal(false);
  protected readonly pendingConfirmation = signal(false);
  protected readonly reminderRecord = signal<RentRecordDto | null>(null);
  protected readonly reminderMessage = signal('');

  protected readonly autoGenerateUnlocked = computed(() =>
    this.subscriptionApi.hasFeature('Rent.AutoGenerate'),
  );
  protected readonly remindersUnlocked = computed(() =>
    this.subscriptionApi.hasFeature('Notifications.ManualWhatsAppReminders'),
  );

  protected readonly filteredRecords = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const st = this.statusFilter();
    return this.records().filter((r) => {
      if (st && r.status !== st) {
        return false;
      }
      if (!q) {
        return true;
      }
      return (
        r.tenantName.toLowerCase().includes(q) ||
        r.mobileNumber.includes(q) ||
        (r.roomNumber ?? '').toLowerCase().includes(q) ||
        r.propertyName.toLowerCase().includes(q)
      );
    });
  });

  protected readonly pagedRecords = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredRecords().slice(start, start + this.pageSize);
  });

  protected readonly filteredPayments = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    if (!q) {
      return this.payments();
    }
    return this.payments().filter(
      (p) =>
        p.tenantName.toLowerCase().includes(q) ||
        p.propertyName.toLowerCase().includes(q) ||
        (p.referenceNumber ?? '').toLowerCase().includes(q),
    );
  });

  protected readonly paymentForm = this.fb.nonNullable.group({
    tenantId: ['', [Validators.required]],
    billingYear: [this.now.getFullYear(), [Validators.required]],
    billingMonth: [this.now.getMonth() + 1, [Validators.required]],
    amount: [7000, [Validators.required, Validators.min(1)]],
    paymentDate: [this.now.toISOString().slice(0, 10), [Validators.required]],
    paymentMethod: [2, [Validators.required]],
    referenceNumber: [''],
    notes: [''],
  });

  constructor() {
    effect(() => {
      const propId = this.propertyContext.selectedPropertyId() || undefined;
      this.page.set(1);
      this.loadTenantsAndRent(propId);
    });
  }

  protected onPropertyChange(propertyId: string): void {
    this.propertyContext.selectProperty(propertyId);
  }

  protected onFilterChange(): void {
    this.page.set(1);
    this.loadRentData();
  }

  protected generateBills(): void {
    if (!this.autoGenerateUnlocked()) {
      this.toast.warning('Standard Plan Required', 'Upgrade to auto-generate monthly rent records.');
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);

    this.rentApi
      .generateMonthly(
        this.selectedYear(),
        this.selectedMonth(),
        this.selectedPropertyId() || undefined,
      )
      .subscribe({
        next: (res) => {
          this.saving.set(false);
          this.toast.success(
            'Bills generated',
            `${res.generatedCount} bill(s) created for ${monthLabel(this.selectedMonth())} ${this.selectedYear()}.`,
          );
          this.loadRentData();
        },
        error: (err) => {
          this.saving.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Failed to generate monthly bills.'));
        },
      });
  }

  protected openPaymentForm(record?: RentRecordDto): void {
    const defaultTenant = record?.tenantId ?? this.tenants()[0]?.id ?? '';
    const defaultAmount =
      record?.outstandingAmount ??
      this.tenants().find((t) => t.id === defaultTenant)?.monthlyRent ??
      7000;

    this.modalError.set(null);
    this.paymentForm.reset({
      tenantId: defaultTenant,
      billingYear: record?.billingYear ?? this.selectedYear(),
      billingMonth: record?.billingMonth ?? this.selectedMonth(),
      amount: defaultAmount,
      paymentDate: new Date().toISOString().slice(0, 10),
      paymentMethod: 2,
      referenceNumber: '',
      notes: '',
    });
    this.showPaymentForm.set(true);
  }

  protected onTenantSelected(tenantId: string): void {
    const existingRecord = this.records().find((r) => r.tenantId === tenantId);
    const tenant = this.tenants().find((t) => t.id === tenantId);
    const amount = existingRecord ? existingRecord.outstandingAmount : tenant?.monthlyRent ?? 0;
    if (amount > 0) {
      this.paymentForm.patchValue({ amount });
    }
  }

  protected requestPaymentConfirmation(): void {
    if (this.paymentForm.invalid) {
      this.paymentForm.markAllAsTouched();
      this.modalError.set('Please complete all required payment fields.');
      return;
    }
    this.modalError.set(null);
    this.pendingConfirmation.set(true);
  }

  protected confirmationSummaryText(): string {
    const raw = this.paymentForm.getRawValue();
    const tenant = this.tenants().find((t) => t.id === raw.tenantId);
    return `Record ₹${raw.amount} from ${tenant?.fullName ?? 'selected tenant'} for ${monthLabel(Number(raw.billingMonth))} ${raw.billingYear}?`;
  }

  protected executeRecordPayment(): void {
    this.pendingConfirmation.set(false);
    this.saving.set(true);
    this.modalError.set(null);
    const raw = this.paymentForm.getRawValue();

    this.rentApi
      .recordPayment({
        tenantId: raw.tenantId,
        billingYear: Number(raw.billingYear),
        billingMonth: Number(raw.billingMonth),
        amount: Number(raw.amount),
        paymentDate: raw.paymentDate,
        paymentMethod: Number(raw.paymentMethod),
        referenceNumber: raw.referenceNumber || null,
        notes: raw.notes || null,
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.showPaymentForm.set(false);
          this.toast.success('Payment recorded', `₹${raw.amount} logged successfully.`);
          this.loadRentData();
        },
        error: (err) => {
          this.saving.set(false);
          this.modalError.set(extractApiErrorMessage(err, 'Failed to record payment.'));
        },
      });
  }

  protected openReminderPreview(record: RentRecordDto): void {
    const period = `${monthLabel(record.billingMonth)} ${record.billingYear}`;
    const msg =
      `Hello ${record.tenantName}, reminder from ${record.propertyName}: ` +
      `Your PG rent for ${period} (Room ${record.roomNumber || '-'}) has a balance of ₹${record.outstandingAmount} due on ${record.dueDate}. Please settle at your earliest convenience. Thank you!`;
    this.reminderRecord.set(record);
    this.reminderMessage.set(msg);
  }

  protected whatsappReminderUrl(): string {
    const rec = this.reminderRecord();
    if (!rec) {
      return '#';
    }
    const cleanPhone = rec.mobileNumber.replace(/\D/g, '');
    const phoneWithCc = cleanPhone.length === 10 ? `91${cleanPhone}` : cleanPhone;
    return `https://wa.me/${phoneWithCc}?text=${encodeURIComponent(this.reminderMessage())}`;
  }

  private loadTenantsAndRent(propId = this.selectedPropertyId() || undefined): void {
    this.loading.set(true);
    this.tenantApi.getAll(propId, 1).subscribe({
      next: (tenants) => {
        this.tenants.set(tenants);
        this.loadRentData();
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load rent data.'));
      },
    });
  }

  private loadRentData(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    const propId = this.selectedPropertyId() || undefined;
    const year = Number(this.selectedYear());
    const month = Number(this.selectedMonth());

    forkJoin({
      summary: this.rentApi.getSummary(year, month, propId),
      records: this.rentApi.getRecords(propId, year, month),
      payments: this.rentApi.getPayments(propId, year, month),
    }).subscribe({
      next: ({ summary, records, payments }) => {
        this.summary.set(summary);
        this.records.set(records);
        this.payments.set(payments);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load rent records.'));
      },
    });
  }
}
