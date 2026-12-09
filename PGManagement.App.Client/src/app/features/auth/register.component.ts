import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { SubscriptionPlan } from '../../core/models/subscription.models';
import { AuthService } from '../../core/services/auth.service';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { extractInitials } from '../../core/utils/initials.util';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { PasswordToggleComponent } from '../../shared/components/password-toggle.component';

function passwordsMatchValidator(control: AbstractControl): ValidationErrors | null {
  const pwd = control.get('password')?.value as string | undefined;
  const confirm = control.get('confirmPassword')?.value as string | undefined;
  if (!pwd || !confirm) {
    return null;
  }
  return pwd === confirm ? null : { passwordMismatch: true };
}

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, RouterLink, ErrorAlertComponent, PasswordToggleComponent],
  templateUrl: './register.component.html',
  styleUrl: './auth.styles.css',
})
export class RegisterComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly loading = signal(false);
  protected readonly loadingPlans = signal(true);
  protected readonly showPassword = signal(false);
  protected readonly showConfirm = signal(false);
  protected readonly plans = signal<SubscriptionPlan[]>([]);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group(
    {
      organizationName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
      fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(120)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(200)]],
      phoneNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
      password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(100)]],
      confirmPassword: ['', [Validators.required]],
      planCode: ['Standard', [Validators.required]],
    },
    { validators: passwordsMatchValidator },
  );

  ngOnInit(): void {
    this.subscriptionApi.getAvailablePlans().subscribe({
      next: (plans) => {
        this.plans.set(plans);
        if (plans.length > 0 && !plans.some((p) => p.code === this.form.controls.planCode.value)) {
          this.form.controls.planCode.setValue(plans[0].code);
        }
        this.loadingPlans.set(false);
      },
      error: () => {
        this.loadingPlans.set(false);
      },
    });
  }

  protected selectPlan(code: string): void {
    this.form.controls.planCode.setValue(code);
  }

  protected previewInitials(): string {
    return extractInitials(this.form.controls.organizationName.value, 'PG');
  }

  protected previewOrgName(): string {
    return this.form.controls.organizationName.value.trim() || 'Your PG Workspace';
  }

  protected previewHeading(): string {
    const org = this.form.controls.organizationName.value.trim();
    return org ? `Welcome to ${org}` : 'Create Your PG Account';
  }

  protected previewSubtitle(): string {
    const owner = this.form.controls.fullName.value.trim();
    return owner
      ? `${owner} · 30-day free trial included, no card required`
      : 'Start your 30-day free trial — no credit card required';
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { organizationName, fullName, email, phoneNumber, password, planCode } =
      this.form.getRawValue();

    this.loading.set(true);
    this.errorMessage.set(null);

    this.authService
      .register({
        organizationName: organizationName.trim(),
        fullName: fullName.trim(),
        email: email.trim(),
        phoneNumber: phoneNumber.trim(),
        password,
        planCode,
      })
      .subscribe({
        next: () => {
          this.loading.set(false);
          localStorage.setItem('pg_manager_remembered_email', email.trim());
          localStorage.setItem('pg_manager_remembered_org', organizationName.trim());
          localStorage.setItem('pg_manager_remembered_name', fullName.trim());
          this.toast.success(`Welcome, ${fullName.trim()}!`, `${organizationName.trim()} 30-day trial is active.`);
          void this.router.navigate(['/dashboard']);
        },
        error: (err) => {
          this.loading.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Registration failed. Please review your details.'));
          window.scrollTo({ top: 0, behavior: 'smooth' });
        },
      });
  }
}
