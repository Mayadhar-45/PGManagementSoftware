import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { RoomDto } from '../../core/models/pg.models';
import { PropertyContextService } from '../../core/services/property-context.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { ModalDialogComponent } from '../../shared/components/modal-dialog.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { SearchFilterBarComponent } from '../../shared/components/search-filter-bar.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-rooms',
  standalone: true,
  imports: [
    CurrencyPipe,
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
  ],
  templateUrl: './rooms.component.html',
  styleUrl: './rooms.component.css',
})
export class RoomsComponent {
  private readonly fb = inject(FormBuilder);
  private readonly roomApi = inject(RoomApiService);
  protected readonly propertyContext = inject(PropertyContextService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly formError = signal<string | null>(null);
  protected readonly properties = this.propertyContext.properties;
  protected readonly rooms = signal<RoomDto[]>([]);
  protected readonly selectedPropertyId = this.propertyContext.selectedPropertyId;

  protected readonly searchQuery = signal('');
  protected readonly statusFilter = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = 12;

  protected readonly showForm = signal(false);
  protected readonly editingRoom = signal<RoomDto | null>(null);
  protected readonly deletingRoom = signal<RoomDto | null>(null);

  protected readonly stats = computed(() => {
    const list = this.rooms();
    const totalBeds = list.reduce((sum, r) => sum + r.totalBeds, 0);
    const occupiedBeds = list.reduce((sum, r) => sum + r.occupiedBeds, 0);
    return {
      totalRooms: list.length,
      totalBeds,
      occupiedBeds,
      vacantBeds: Math.max(0, totalBeds - occupiedBeds),
    };
  });

  protected readonly filteredRooms = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const st = this.statusFilter();
    return this.rooms().filter((r) => {
      if (st && r.status !== st) {
        return false;
      }
      if (!q) {
        return true;
      }
      return (
        r.roomNumber.toLowerCase().includes(q) ||
        r.floor.toLowerCase().includes(q) ||
        r.propertyName.toLowerCase().includes(q) ||
        r.beds.some((b) => (b.currentTenantName ?? '').toLowerCase().includes(q))
      );
    });
  });

  protected readonly pagedRooms = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredRooms().slice(start, start + this.pageSize);
  });

  protected readonly form = this.fb.nonNullable.group({
    propertyId: ['', [Validators.required]],
    roomNumber: ['', [Validators.required, Validators.maxLength(30)]],
    floor: ['', [Validators.required, Validators.maxLength(30)]],
    totalBeds: [2, [Validators.required, Validators.min(1), Validators.max(20)]],
    monthlyRentPerBed: [7000, [Validators.required, Validators.min(100)]],
    status: [1, [Validators.required]],
  });

  constructor() {
    effect(() => {
      const propId = this.propertyContext.selectedPropertyId() || undefined;
      this.page.set(1);
      this.loadRooms(propId);
    });
  }

  protected onPropertyFilterChange(propertyId: string): void {
    this.propertyContext.selectProperty(propertyId);
  }

  protected onSearchChange(val: string): void {
    this.searchQuery.set(val);
    this.page.set(1);
  }

  protected onStatusFilterChange(val: string): void {
    this.statusFilter.set(val);
    this.page.set(1);
  }

  protected openCreateForm(): void {
    const defaultPropId = this.selectedPropertyId() || this.properties()[0]?.id || '';
    this.editingRoom.set(null);
    this.formError.set(null);
    this.form.reset({
      propertyId: defaultPropId,
      roomNumber: '',
      floor: '1st',
      totalBeds: 2,
      monthlyRentPerBed: 7000,
      status: 1,
    });
    this.form.controls.propertyId.enable();
    this.showForm.set(true);
  }

  protected openEditForm(room: RoomDto): void {
    this.editingRoom.set(room);
    this.formError.set(null);
    const statusMap: Record<string, number> = { Available: 1, Full: 2, Maintenance: 3 };
    this.form.reset({
      propertyId: room.propertyId,
      roomNumber: room.roomNumber,
      floor: room.floor,
      totalBeds: room.totalBeds,
      monthlyRentPerBed: room.monthlyRentPerBed,
      status: statusMap[room.status] ?? 1,
    });
    this.form.controls.propertyId.disable();
    this.showForm.set(true);
  }

  protected cancelForm(): void {
    this.showForm.set(false);
    this.editingRoom.set(null);
    this.formError.set(null);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formError.set('Please fix the highlighted room fields before saving.');
      return;
    }

    this.saving.set(true);
    this.formError.set(null);
    const raw = this.form.getRawValue();
    const editing = this.editingRoom();

    const request$ = editing
      ? this.roomApi.update(editing.id, {
          roomNumber: raw.roomNumber,
          floor: raw.floor,
          totalBeds: Number(raw.totalBeds),
          monthlyRentPerBed: Number(raw.monthlyRentPerBed),
          status: Number(raw.status),
        })
      : this.roomApi.create({
          propertyId: raw.propertyId,
          roomNumber: raw.roomNumber,
          floor: raw.floor,
          totalBeds: Number(raw.totalBeds),
          monthlyRentPerBed: Number(raw.monthlyRentPerBed),
        });

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.showForm.set(false);
        this.editingRoom.set(null);
        this.toast.success(editing ? 'Room updated' : 'Room added', `Room ${raw.roomNumber}`);
        this.propertyContext.refreshProperties();
        this.loadRooms();
      },
      error: (err) => {
        this.saving.set(false);
        this.formError.set(extractApiErrorMessage(err, 'Failed to save room.'));
      },
    });
  }

  protected confirmDelete(room: RoomDto): void {
    this.deletingRoom.set(room);
  }

  protected executeDelete(): void {
    const room = this.deletingRoom();
    if (!room) {
      return;
    }

    this.deletingRoom.set(null);
    this.errorMessage.set(null);

    this.roomApi.delete(room.id).subscribe({
      next: () => {
        this.toast.success('Room deleted', `Room ${room.roomNumber} removed.`);
        this.propertyContext.refreshProperties();
        this.loadRooms();
      },
      error: (err) => {
        this.errorMessage.set(extractApiErrorMessage(err, 'Could not delete room.'));
      },
    });
  }

  protected goToProperties(): void {
    void this.router.navigate(['/properties']);
  }

  private loadRooms(propId = this.selectedPropertyId() || undefined): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.roomApi.getAll(propId).subscribe({
      next: (rooms) => {
        this.rooms.set(rooms);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load rooms.'));
      },
    });
  }
}
