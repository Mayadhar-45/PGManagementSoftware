import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import {
  PublicBedOptionDto,
  PublicRegistrationContextDto,
  TenantDocumentDto,
} from '../../core/models/tenant.models';
import { RegistrationApiService } from '../../core/services/registration-api.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { LoadingSpinnerComponent } from '../../shared/components/loading-spinner.component';

@Component({
  selector: 'app-public-registration',
  standalone: true,
  imports: [DatePipe, FormsModule, ReactiveFormsModule, LoadingSpinnerComponent, ErrorAlertComponent],
  templateUrl: './public-registration.component.html',
  styleUrl: './public-registration.component.css',
})
export class PublicRegistrationComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly registrationApi = inject(RegistrationApiService);

  private token = '';

  protected readonly loading = signal(true);
  protected readonly uploading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly fatalError = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly context = signal<PublicRegistrationContextDto | null>(null);
  protected readonly uploadedDocs = signal<TenantDocumentDto[]>([]);
  protected readonly selectedDocumentType = signal(1);

  protected readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
    mobileNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
    email: ['', [Validators.email, Validators.maxLength(200)]],
    dateOfBirth: [''],
    currentAddress: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(300)]],
    permanentAddress: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(300)]],
    city: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    state: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    pinCode: ['', [Validators.required, Validators.pattern(/^[1-9]\d{5}$/)]],
    emergencyContactName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
    emergencyContactRelationship: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(60)]],
    emergencyContactNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
    expectedJoiningDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
    preferredRoomId: [''],
    preferredBedId: [''],
  });

  ngOnInit(): void {
    this.token = this.route.snapshot.paramMap.get('token') ?? '';
    if (!this.token) {
      this.loading.set(false);
      this.fatalError.set('Invalid registration link.');
      return;
    }

    this.registrationApi.getPublicContext(this.token).subscribe({
      next: (ctx) => {
        this.context.set(ctx);
        this.form.patchValue({
          preferredRoomId: ctx.preferredRoomId ?? '',
          preferredBedId: ctx.preferredBedId ?? '',
        });
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.fatalError.set(extractApiErrorMessage(err, 'This registration link is invalid or expired.'));
      },
    });
  }

  protected bedsForSelectedRoom(): PublicBedOptionDto[] {
    const roomId = this.form.controls.preferredRoomId.value;
    return this.context()?.availableRooms.find((r) => r.roomId === roomId)?.vacantBeds ?? [];
  }

  protected onRoomChanged(): void {
    this.form.patchValue({ preferredBedId: '' });
  }

  protected onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) {
      return;
    }

    this.uploading.set(true);
    this.errorMessage.set(null);

    this.registrationApi.uploadPublicDocument(this.token, Number(this.selectedDocumentType()), file).subscribe({
      next: (doc) => {
        this.uploading.set(false);
        this.uploadedDocs.update((list) => [...list, doc]);
        input.value = '';
      },
      error: (err) => {
        this.uploading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to upload document.'));
        input.value = '';
      },
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set('Please complete all required fields highlighted below.');
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);
    const raw = this.form.getRawValue();

    this.registrationApi
      .submitPublic(this.token, {
        ...raw,
        email: raw.email || null,
        dateOfBirth: raw.dateOfBirth || null,
        preferredRoomId: raw.preferredRoomId || null,
        preferredBedId: raw.preferredBedId || null,
      })
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.submitted.set(true);
        },
        error: (err) => {
          this.submitting.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Could not submit registration.'));
        },
      });
  }
}
