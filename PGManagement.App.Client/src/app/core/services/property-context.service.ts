import { Injectable, computed, inject, signal } from '@angular/core';
import { PropertyDto } from '../models/pg.models';
import { PropertyApiService } from './property-api.service';

@Injectable({ providedIn: 'root' })
export class PropertyContextService {
  private readonly propertyApi = inject(PropertyApiService);

  private readonly _properties = signal<PropertyDto[]>([]);
  private readonly _selectedPropertyId = signal<string>('');

  readonly properties = this._properties.asReadonly();
  readonly selectedPropertyId = this._selectedPropertyId.asReadonly();
  readonly selectedProperty = computed(() =>
    this._properties().find((p) => p.id === this._selectedPropertyId()) ?? null,
  );

  refreshProperties(): void {
    this.propertyApi.getAll().subscribe({
      next: (list) => {
        this._properties.set(list);
        const current = this._selectedPropertyId();
        if (current && !list.some((p) => p.id === current)) {
          this._selectedPropertyId.set('');
        }
      },
      error: () => {},
    });
  }

  selectProperty(propertyId: string): void {
    this._selectedPropertyId.set(propertyId);
  }
}
