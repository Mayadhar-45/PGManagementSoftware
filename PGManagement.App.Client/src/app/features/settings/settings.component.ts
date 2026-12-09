import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { PropertyContextService } from '../../core/services/property-context.service';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { FeatureLockBannerComponent } from '../../shared/components/feature-lock-banner.component';
import { PasswordToggleComponent } from '../../shared/components/password-toggle.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

function newPasswordsMatch(control: AbstractControl): ValidationErrors | null {
  const pwd = control.get('newPassword')?.value as string | undefined;
  const confirm = control.get('confirmPassword')?.value as string | undefined;
  if (!pwd || !confirm) {
    return null;
  }
  return pwd === confirm ? null : { passwordMismatch: true };
}

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    StatusBadgeComponent,
    ErrorAlertComponent,
    FeatureLockBannerComponent,
    PasswordToggleComponent,
  ],
  templateUrl: './settings.component.html',
  styleUrl: './settings.component.css',
})
export class SettingsComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  protected readonly authService = inject(AuthService);
  protected readonly propertyContext = inject(PropertyContextService);
  protected readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly toast = inject(ToastService);

  protected readonly activeTab = signal<'profile' | 'security' | 'notifications' | 'staff'>('profile');
  protected readonly savingProfile = signal(false);
  protected readonly savingPassword = signal(false);
  protected readonly showCurrentPassword = signal(false);
  protected readonly showNewPassword = signal(false);
  protected readonly showConfirmPassword = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly profileForm = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(120)]],
    phoneNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
  });

  protected readonly passwordForm = this.fb.nonNullable.group(
    {
      currentPassword: ['', [Validators.required]],
      newPassword: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(100)]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: newPasswordsMatch },
  );

  ngOnInit(): void {
    const user = this.authService.currentUser();
    if (user) {
      this.profileForm.patchValue({
        fullName: user.fullName,
        phoneNumber: user.phoneNumber,
      });
    }
    this.subscriptionApi.refreshNotifications();
  }

  protected saveProfile(): void {
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    this.savingProfile.set(true);
    this.errorMessage.set(null);
    const val = this.profileForm.getRawValue();

    this.authService
      .updateProfile({ fullName: val.fullName.trim(), phoneNumber: val.phoneNumber.trim() })
      .subscribe({
        next: () => {
          this.savingProfile.set(false);
          this.toast.success('Profile updated', 'Your owner contact details were saved.');
        },
        error: (err) => {
          this.savingProfile.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Failed to update profile.'));
        },
      });
  }

  protected changePassword(): void {
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    this.savingPassword.set(true);
    this.errorMessage.set(null);
    const { currentPassword, newPassword } = this.passwordForm.getRawValue();

    this.authService.changePassword({ currentPassword, newPassword }).subscribe({
      next: () => {
        this.savingPassword.set(false);
        this.passwordForm.reset({ currentPassword: '', newPassword: '', confirmPassword: '' });
        this.toast.success('Password updated', 'Use your new password next time you sign in.');
      },
      error: (err) => {
        this.savingPassword.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to change password.'));
      },
    });
  }

  protected markRead(id: string): void {
    this.subscriptionApi.markNotificationRead(id).subscribe({ error: () => {} });
  }
}
