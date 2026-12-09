import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnDestroy, computed, effect, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { forkJoin } from 'rxjs';
import { RentPaymentDto } from '../../core/models/finance.models';
import { BedDto, RoomDto } from '../../core/models/pg.models';
import {
  RegistrationDetailDto,
  RegistrationSummaryDto,
  TenantDetailDto,
  TenantDocumentDto,
  TenantSummaryDto,
} from '../../core/models/tenant.models';
import { PropertyContextService } from '../../core/services/property-context.service';
import { RegistrationApiService } from '../../core/services/registration-api.service';
import { RentApiService } from '../../core/services/rent-api.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { TenantApiService } from '../../core/services/tenant-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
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

interface DocumentPreviewState {
  fileName: string;
  contentType: string;
  safeUrl: SafeResourceUrl;
  rawUrl: string;
}

@Component({
  selector: 'app-tenants',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorAlertComponent,
    ConfirmDialogComponent,
    StatCardComponent,
    StatusBadgeComponent,
    SearchFilterBarComponent,
    ModalDialogComponent,
    PaginationComponent,
    FeatureLockBannerComponent,
  ],
  templateUrl: './tenants.component.html',
  styleUrl: './tenants.component.css',
})
export class TenantsComponent implements OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly sanitizer = inject(DomSanitizer);
  protected readonly propertyContext = inject(PropertyContextService);
  protected readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly roomApi = inject(RoomApiService);
  private readonly tenantApi = inject(TenantApiService);
  private readonly rentApi = inject(RentApiService);
  private readonly registrationApi = inject(RegistrationApiService);
  private readonly toast = inject(ToastService);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly modalError = signal<string | null>(null);
  protected readonly activeTab = signal<'tenants' | 'registrations'>('tenants');

  protected readonly properties = this.propertyContext.properties;
  protected readonly rooms = signal<RoomDto[]>([]);
  protected readonly tenants = signal<TenantSummaryDto[]>([]);
  protected readonly registrations = signal<RegistrationSummaryDto[]>([]);
  protected readonly selectedPropertyId = this.propertyContext.selectedPropertyId;

  protected readonly searchQuery = signal('');
  protected readonly statusFilter = signal('');
  protected readonly regStatusFilter = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = 10;

  protected readonly showAddTenant = signal(false);
  protected readonly editingTenant = signal<TenantDetailDto | null>(null);
  protected readonly showLinkGenerator = signal(false);
  protected readonly generatedLinkUrl = signal<string | null>(null);
  protected readonly copiedLink = signal(false);

  protected readonly selectedTenant = signal<TenantDetailDto | null>(null);
  protected readonly tenantPayments = signal<RentPaymentDto[]>([]);
  protected readonly vacatingTenant = signal<TenantSummaryDto | null>(null);
  protected readonly reviewingReg = signal<RegistrationDetailDto | null>(null);
  protected readonly revokingReg = signal<RegistrationSummaryDto | null>(null);
  protected readonly docPreview = signal<DocumentPreviewState | null>(null);

  protected readonly historyUnlocked = computed(() =>
    this.subscriptionApi.hasFeature('Tenants.History'),
  );

  protected readonly pendingReviewCount = computed(
    () =>
      this.registrations().filter(
        (r) => r.status === 'FormSubmitted' || r.status === 'PendingVerification',
      ).length,
  );

  protected readonly stats = computed(() => {
    const list = this.tenants();
    return {
      total: list.length,
      active: list.filter((t) => t.status === 'Active').length,
      vacatedOrNotice: list.filter((t) => t.status !== 'Active').length,
      pendingReviews: this.pendingReviewCount(),
    };
  });

  protected readonly filteredTenants = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const status = this.statusFilter();
    return this.tenants().filter((t) => {
      if (status && t.status !== status) {
        return false;
      }
      if (!q) {
        return true;
      }
      return (
        t.fullName.toLowerCase().includes(q) ||
        t.mobileNumber.includes(q) ||
        (t.roomNumber ?? '').toLowerCase().includes(q) ||
        t.propertyName.toLowerCase().includes(q)
      );
    });
  });

  protected readonly pagedTenants = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredTenants().slice(start, start + this.pageSize);
  });

  protected readonly filteredRegistrations = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const st = this.regStatusFilter();
    return this.registrations().filter((r) => {
      if (st && r.status !== st) {
        return false;
      }
      if (!q) {
        return true;
      }
      return (
        (r.fullName ?? '').toLowerCase().includes(q) ||
        (r.mobileNumber ?? '').includes(q) ||
        r.propertyName.toLowerCase().includes(q)
      );
    });
  });

  protected readonly tenantForm = this.fb.nonNullable.group({
    propertyId: ['', [Validators.required]],
    roomId: ['', [Validators.required]],
    bedId: ['', [Validators.required]],
    fullName: ['', [Validators.required, Validators.minLength(2)]],
    mobileNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
    email: ['', [Validators.email]],
    joiningDate: [this.todayIso(), [Validators.required]],
    monthlyRent: [7000, [Validators.required, Validators.min(100)]],
    securityDeposit: [10000, [Validators.required, Validators.min(0)]],
    status: [1],
  });

  protected readonly linkForm = this.fb.nonNullable.group({
    propertyId: ['', [Validators.required]],
    preferredRoomId: [''],
    preferredBedId: [''],
    expiryHours: [72, [Validators.required, Validators.min(1), Validators.max(720)]],
  });

  protected readonly approveForm = this.fb.nonNullable.group({
    roomId: ['', [Validators.required]],
    bedId: ['', [Validators.required]],
    joiningDate: [this.todayIso(), [Validators.required]],
    monthlyRent: [7000, [Validators.required, Validators.min(100)]],
    securityDeposit: [10000, [Validators.required, Validators.min(0)]],
  });

  protected readonly rejectReason = signal('');

  constructor() {
    effect(() => {
      const propId = this.propertyContext.selectedPropertyId() || undefined;
      this.page.set(1);
      this.loadAll(propId);
    });
  }

  ngOnDestroy(): void {
    this.closeDocPreview();
  }

  protected onPropertyFilterChange(propertyId: string): void {
    this.propertyContext.selectProperty(propertyId);
  }

  protected onTenantPropertyChanged(): void {
    this.tenantForm.patchValue({ roomId: '', bedId: '' });
  }

  protected openAddTenant(): void {
    const defaultProp = this.selectedPropertyId() || this.properties()[0]?.id || '';
    const defaultDeposit =
      this.properties().find((p) => p.id === defaultProp)?.defaultSecurityDeposit ?? 0;
    this.editingTenant.set(null);
    this.modalError.set(null);
    this.tenantForm.controls.propertyId.enable();
    this.tenantForm.controls.joiningDate.enable();
    this.tenantForm.reset({
      propertyId: defaultProp,
      roomId: '',
      bedId: '',
      fullName: '',
      mobileNumber: '',
      email: '',
      joiningDate: this.todayIso(),
      monthlyRent: 7000,
      securityDeposit: defaultDeposit,
      status: 1,
    });
    this.showAddTenant.set(true);
  }

  protected openEditTenant(detail: TenantDetailDto): void {
    const statusMap: Record<string, number> = { Active: 1, NoticePeriod: 2, Vacated: 3 };
    this.editingTenant.set(detail);
    this.modalError.set(null);
    this.tenantForm.controls.propertyId.disable();
    this.tenantForm.controls.joiningDate.disable();
    this.tenantForm.reset({
      propertyId: detail.propertyId,
      roomId: detail.roomId ?? '',
      bedId: detail.bedId ?? '',
      fullName: detail.fullName,
      mobileNumber: detail.mobileNumber,
      email: detail.email ?? '',
      joiningDate: detail.joiningDate,
      monthlyRent: detail.monthlyRent,
      securityDeposit: detail.securityDeposit,
      status: statusMap[detail.status] ?? 1,
    });
    this.showAddTenant.set(true);
  }

  protected openLinkGenerator(): void {
    const defaultProp = this.selectedPropertyId() || this.properties()[0]?.id || '';
    this.modalError.set(null);
    this.linkForm.reset({
      propertyId: defaultProp,
      preferredRoomId: '',
      preferredBedId: '',
      expiryHours: 72,
    });
    this.generatedLinkUrl.set(null);
    this.copiedLink.set(false);
    this.showLinkGenerator.set(true);
  }

  protected availableRoomsForProperty(propertyId: string, includeRoomId?: string | null): RoomDto[] {
    return this.rooms().filter(
      (r) =>
        r.propertyId === propertyId &&
        (r.id === includeRoomId ||
          (r.status !== 'Maintenance' && r.beds.some((b) => b.status === 'Vacant'))),
    );
  }

  protected vacantBedsForRoom(roomId: string, includeBedId?: string | null): BedDto[] {
    return (
      this.rooms()
        .find((r) => r.id === roomId)
        ?.beds.filter((b) => b.status === 'Vacant' || b.id === includeBedId) ?? []
    );
  }

  protected onTenantRoomChanged(roomId: string): void {
    const room = this.rooms().find((r) => r.id === roomId);
    const editing = this.editingTenant();
    const keepBed =
      editing && editing.roomId === roomId
        ? room?.beds.find((b) => b.id === editing.bedId)
        : undefined;
    const firstBed = keepBed ?? room?.beds.find((b) => b.status === 'Vacant');
    this.tenantForm.patchValue({
      bedId: firstBed?.id ?? '',
      monthlyRent: room?.monthlyRentPerBed ?? this.tenantForm.controls.monthlyRent.value,
    });
  }

  protected onApproveRoomChanged(roomId: string): void {
    const room = this.rooms().find((r) => r.id === roomId);
    const firstBed = room?.beds.find((b) => b.status === 'Vacant');
    this.approveForm.patchValue({
      bedId: firstBed?.id ?? '',
      monthlyRent: room?.monthlyRentPerBed ?? this.approveForm.controls.monthlyRent.value,
    });
  }

  protected saveTenant(): void {
    if (this.tenantForm.invalid) {
      this.tenantForm.markAllAsTouched();
      this.modalError.set('Please complete all required tenant fields before saving.');
      return;
    }

    this.saving.set(true);
    this.modalError.set(null);
    const raw = this.tenantForm.getRawValue();
    const editing = this.editingTenant();

    const request$ = editing
      ? this.tenantApi.update(editing.id, {
          fullName: raw.fullName.trim(),
          mobileNumber: raw.mobileNumber.trim(),
          email: raw.email.trim() || null,
          monthlyRent: Number(raw.monthlyRent),
          securityDeposit: Number(raw.securityDeposit),
          roomId: raw.roomId || null,
          bedId: raw.bedId || null,
          status: Number(raw.status),
        })
      : this.tenantApi.create({
          propertyId: raw.propertyId,
          roomId: raw.roomId,
          bedId: raw.bedId,
          fullName: raw.fullName.trim(),
          mobileNumber: raw.mobileNumber.trim(),
          email: raw.email.trim() || null,
          joiningDate: raw.joiningDate,
          monthlyRent: Number(raw.monthlyRent),
          securityDeposit: Number(raw.securityDeposit),
        });

    request$.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.showAddTenant.set(false);
        this.editingTenant.set(null);
        if (this.selectedTenant()?.id === saved.id) {
          this.selectedTenant.set(saved);
        }
        this.toast.success(editing ? 'Tenant updated' : 'Tenant added', raw.fullName);
        this.loadAll();
      },
      error: (err) => {
        this.saving.set(false);
        this.modalError.set(extractApiErrorMessage(err, 'Failed to save tenant.'));
      },
    });
  }

  protected generateLink(): void {
    if (this.linkForm.invalid) {
      this.linkForm.markAllAsTouched();
      this.modalError.set('Please select a property and valid link validity hours.');
      return;
    }

    this.saving.set(true);
    this.modalError.set(null);
    const raw = this.linkForm.getRawValue();

    this.registrationApi
      .createLink({
        propertyId: raw.propertyId,
        preferredRoomId: raw.preferredRoomId || null,
        preferredBedId: raw.preferredBedId || null,
        expiryHours: Number(raw.expiryHours),
      })
      .subscribe({
        next: (res) => {
          this.saving.set(false);
          this.generatedLinkUrl.set(`${window.location.origin}${res.relativePath}`);
          this.toast.success('Registration link created', 'Ready to copy or share on WhatsApp.');
          this.loadTenantsAndRegistrations();
        },
        error: (err) => {
          this.saving.set(false);
          this.modalError.set(extractApiErrorMessage(err, 'Failed to generate registration link.'));
        },
      });
  }

  protected copyGeneratedLink(): void {
    const url = this.generatedLinkUrl();
    if (!url) {
      return;
    }
    void navigator.clipboard.writeText(url);
    this.copiedLink.set(true);
    this.toast.info('Link copied', 'Paste into WhatsApp or SMS to send to your tenant.');
  }

  protected whatsappShareHref(): string {
    const url = this.generatedLinkUrl() ?? '';
    const msg = encodeURIComponent(
      `Please complete your PG tenant registration using this secure link: ${url}`,
    );
    return `https://wa.me/?text=${msg}`;
  }

  protected viewTenant(id: string): void {
    this.errorMessage.set(null);
    this.tenantPayments.set([]);
    this.tenantApi.getById(id).subscribe({
      next: (detail) => {
        this.selectedTenant.set(detail);
        if (this.historyUnlocked()) {
          this.rentApi.getPayments(detail.propertyId).subscribe({
            next: (all) =>
              this.tenantPayments.set(all.filter((p) => p.tenantId === detail.id).slice(0, 8)),
            error: () => {},
          });
        }
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load tenant details.')),
    });
  }

  protected executeVacate(): void {
    const tenant = this.vacatingTenant();
    if (!tenant) {
      return;
    }
    this.vacatingTenant.set(null);

    this.tenantApi.vacate(tenant.id, this.todayIso()).subscribe({
      next: () => {
        this.selectedTenant.set(null);
        this.toast.success('Tenant vacated', `${tenant.fullName} checked out & bed released.`);
        this.loadAll();
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to vacate tenant.')),
    });
  }

  protected openReview(regId: string): void {
    this.errorMessage.set(null);
    this.rejectReason.set('');

    this.registrationApi.getById(regId).subscribe({
      next: (detail) => {
        this.reviewingReg.set(detail);
        const propRooms = this.availableRoomsForProperty(detail.propertyId);
        const preferredRoom =
          propRooms.find((r) => r.id === detail.preferredRoomId) ?? propRooms[0];
        const preferredBed =
          preferredRoom?.beds.find((b) => b.id === detail.preferredBedId && b.status === 'Vacant') ??
          preferredRoom?.beds.find((b) => b.status === 'Vacant');
        const propDeposit =
          this.properties().find((p) => p.id === detail.propertyId)?.defaultSecurityDeposit ?? 0;

        this.approveForm.reset({
          roomId: preferredRoom?.id ?? '',
          bedId: preferredBed?.id ?? '',
          joiningDate: detail.expectedJoiningDate ?? this.todayIso(),
          monthlyRent: preferredRoom?.monthlyRentPerBed ?? 7000,
          securityDeposit: propDeposit,
        });
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load application details.')),
    });
  }

  protected approveApplication(): void {
    const reg = this.reviewingReg();
    if (!reg || this.approveForm.invalid) {
      this.approveForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    const raw = this.approveForm.getRawValue();

    this.registrationApi
      .approve(reg.id, {
        roomId: raw.roomId,
        bedId: raw.bedId,
        joiningDate: raw.joiningDate,
        monthlyRent: Number(raw.monthlyRent),
        securityDeposit: Number(raw.securityDeposit),
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.reviewingReg.set(null);
          this.activeTab.set('tenants');
          this.toast.success('Application approved', `${reg.fullName} allocated to bed.`);
          this.loadAll();
        },
        error: (err) => {
          this.saving.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Failed to approve application.'));
        },
      });
  }

  protected rejectApplication(): void {
    const reg = this.reviewingReg();
    const reason = this.rejectReason().trim();
    if (!reg || reason.length < 3) {
      this.errorMessage.set('Please enter a rejection reason (at least 3 characters).');
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);

    this.registrationApi.reject(reg.id, reason).subscribe({
      next: () => {
        this.saving.set(false);
        this.reviewingReg.set(null);
        this.toast.info('Application rejected', reg.fullName || 'Applicant notified.');
        this.loadTenantsAndRegistrations();
      },
      error: (err) => {
        this.saving.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to reject application.'));
      },
    });
  }

  protected executeRevoke(): void {
    const reg = this.revokingReg();
    if (!reg) {
      return;
    }
    this.revokingReg.set(null);

    this.registrationApi.revoke(reg.id).subscribe({
      next: () => {
        this.toast.info('Registration link revoked');
        this.loadTenantsAndRegistrations();
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to revoke link.')),
    });
  }

  protected previewDocument(doc: TenantDocumentDto): void {
    this.registrationApi.downloadDocument(doc.id).subscribe({
      next: (blob) => {
        this.closeDocPreview();
        const rawUrl = URL.createObjectURL(blob);
        this.docPreview.set({
          fileName: doc.originalFileName,
          contentType: doc.contentType,
          rawUrl,
          safeUrl: this.sanitizer.bypassSecurityTrustResourceUrl(rawUrl),
        });
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load document preview.')),
    });
  }

  protected closeDocPreview(): void {
    const current = this.docPreview();
    if (current) {
      URL.revokeObjectURL(current.rawUrl);
      this.docPreview.set(null);
    }
  }

  protected downloadDocument(doc: TenantDocumentDto): void {
    this.registrationApi.downloadDocument(doc.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = doc.originalFileName;
        anchor.click();
        URL.revokeObjectURL(url);
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to download document.')),
    });
  }

  private loadAll(propId = this.selectedPropertyId() || undefined): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    forkJoin({
      rooms: this.roomApi.getAll(),
      tenants: this.tenantApi.getAll(propId),
      registrations: this.registrationApi.getAll(propId),
    }).subscribe({
      next: ({ rooms, tenants, registrations }) => {
        this.rooms.set(rooms);
        this.tenants.set(tenants);
        this.registrations.set(registrations);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load tenants data.'));
      },
    });
  }

  private loadTenantsAndRegistrations(): void {
    const propId = this.selectedPropertyId() || undefined;
    forkJoin({
      tenants: this.tenantApi.getAll(propId),
      registrations: this.registrationApi.getAll(propId),
    }).subscribe({
      next: ({ tenants, registrations }) => {
        this.tenants.set(tenants);
        this.registrations.set(registrations);
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to refresh list.')),
    });
  }

  private todayIso(): string {
    return new Date().toISOString().slice(0, 10);
  }
}
