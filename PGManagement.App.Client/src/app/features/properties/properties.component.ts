import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { PropertyDto } from '../../core/models/pg.models';
import { PropertyApiService } from '../../core/services/property-api.service';
import { PropertyContextService } from '../../core/services/property-context.service';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { FeatureLockBannerComponent } from '../../shared/components/feature-lock-banner.component';
import { ModalDialogComponent } from '../../shared/components/modal-dialog.component';
import { SearchFilterBarComponent } from '../../shared/components/search-filter-bar.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-properties',
  standalone: true,
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorAlertComponent,
    StatCardComponent,
    StatusBadgeComponent,
    SearchFilterBarComponent,
    ModalDialogComponent,
    FeatureLockBannerComponent,
  ],
  templateUrl: './properties.component.html',
  styleUrl: './properties.component.css',
})
export class PropertiesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly propertyApi = inject(PropertyApiService);
  protected readonly propertyContext = inject(PropertyContextService);
  protected readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly toast = inject(ToastService);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly formError = signal<string | null>(null);
  protected readonly properties = signal<PropertyDto[]>([]);
  protected readonly searchQuery = signal('');
  protected readonly typeFilter = signal('');
  protected readonly showForm = signal(false);
  protected readonly editingId = signal<string | null>(null);

  protected readonly propertyTypes = [
    { value: 1, label: 'Boys PG' },
    { value: 2, label: 'Girls PG' },
    { value: 3, label: 'Co-living' },
    { value: 4, label: 'Hostel' },
    { value: 5, label: 'Other' },
  ];

  protected readonly canAddMoreProperties = computed(() => {
    const sub = this.subscriptionApi.currentSubscription();
    if (!sub) {
      return true;
    }
    if (!sub.isWritable) {
      return false;
    }
    return this.properties().length < sub.maxProperties;
  });

  protected readonly filteredProperties = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const type = this.typeFilter();
    return this.properties().filter((p) => {
      if (type && p.propertyType !== type) {
        return false;
      }
      if (!q) {
        return true;
      }
      return (
        p.name.toLowerCase().includes(q) ||
        p.city.toLowerCase().includes(q) ||
        p.state.toLowerCase().includes(q) ||
        p.addressLine1.toLowerCase().includes(q)
      );
    });
  });

  protected readonly totals = computed(() => {
    const list = this.properties();
    return {
      totalProps: list.length,
      totalRooms: list.reduce((acc, p) => acc + p.totalRooms, 0),
      totalBeds: list.reduce((acc, p) => acc + p.totalBeds, 0),
      occupiedBeds: list.reduce((acc, p) => acc + p.occupiedBeds, 0),
    };
  });

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
    propertyType: [1, [Validators.required]],
    addressLine1: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(250)]],
    city: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    state: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    pinCode: ['', [Validators.maxLength(10)]],
    contactNumber: ['', [Validators.required, Validators.pattern(/^\+?[0-9\s\-]{10,15}$/)]],
    totalFloors: [1, [Validators.required, Validators.min(1), Validators.max(100)]],
    description: ['', [Validators.maxLength(500)]],
    defaultRentDueDay: [5, [Validators.required, Validators.min(1), Validators.max(28)]],
    defaultSecurityDeposit: [0, [Validators.required, Validators.min(0)]],
    isActive: [true],
  });

  ngOnInit(): void {
    this.loadProperties();
  }

  protected openCreateForm(): void {
    this.editingId.set(null);
    this.formError.set(null);
    this.form.reset({
      name: '',
      propertyType: 1,
      addressLine1: '',
      city: '',
      state: '',
      pinCode: '',
      contactNumber: '',
      totalFloors: 1,
      description: '',
      defaultRentDueDay: 5,
      defaultSecurityDeposit: 0,
      isActive: true,
    });
    this.showForm.set(true);
  }

  protected openEditForm(prop: PropertyDto): void {
    const typeMap: Record<string, number> = {
      BoysPG: 1,
      GirlsPG: 2,
      CoLiving: 3,
      Hostel: 4,
      Other: 5,
    };
    this.editingId.set(prop.id);
    this.formError.set(null);
    this.form.reset({
      name: prop.name,
      propertyType: typeMap[prop.propertyType] ?? 1,
      addressLine1: prop.addressLine1,
      city: prop.city,
      state: prop.state,
      pinCode: prop.pinCode ?? '',
      contactNumber: prop.contactNumber,
      totalFloors: prop.totalFloors,
      description: prop.description ?? '',
      defaultRentDueDay: prop.defaultRentDueDay,
      defaultSecurityDeposit: prop.defaultSecurityDeposit,
      isActive: prop.isActive,
    });
    this.showForm.set(true);
  }

  protected cancelForm(): void {
    this.showForm.set(false);
    this.editingId.set(null);
    this.formError.set(null);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formError.set('Please fix the highlighted fields before saving.');
      return;
    }

    this.saving.set(true);
    this.formError.set(null);
    const val = this.form.getRawValue();
    const editId = this.editingId();
    const payload = {
      ...val,
      propertyType: Number(val.propertyType),
      totalFloors: Number(val.totalFloors),
      defaultRentDueDay: Number(val.defaultRentDueDay),
      defaultSecurityDeposit: Number(val.defaultSecurityDeposit),
      pinCode: val.pinCode.trim() || null,
      description: val.description.trim() || null,
    };

    const request$ = editId
      ? this.propertyApi.update(editId, payload)
      : this.propertyApi.create(payload);

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.showForm.set(false);
        this.editingId.set(null);
        this.toast.success(editId ? 'Property updated' : 'Property created', val.name);
        this.propertyContext.refreshProperties();
        this.loadProperties();
      },
      error: (err) => {
        this.saving.set(false);
        this.formError.set(extractApiErrorMessage(err, 'Failed to save property.'));
      },
    });
  }

  protected switchToProperty(prop: PropertyDto): void {
    this.propertyContext.selectProperty(prop.id);
    this.toast.info('Active PG switched', prop.name);
  }

  protected formatPropertyType(type: string): string {
    switch (type) {
      case 'BoysPG':
        return 'Boys PG';
      case 'GirlsPG':
        return 'Girls PG';
      case 'CoLiving':
        return 'Co-living';
      default:
        return type;
    }
  }

  private loadProperties(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.propertyApi.getAll().subscribe({
      next: (list) => {
        this.properties.set(list);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load properties.'));
      },
    });
  }
}
