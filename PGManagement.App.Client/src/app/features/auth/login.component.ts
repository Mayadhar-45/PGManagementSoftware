import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { extractInitials } from '../../core/utils/initials.util';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { PasswordToggleComponent } from '../../shared/components/password-toggle.component';

const REMEMBER_EMAIL_KEY = 'pg_manager_remembered_email';
const REMEMBER_ORG_KEY = 'pg_manager_remembered_org';
const REMEMBER_NAME_KEY = 'pg_manager_remembered_name';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, ErrorAlertComponent, PasswordToggleComponent],
  templateUrl: './login.component.html',
  styleUrl: './auth.styles.css',
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  private readonly rememberedEmail = localStorage.getItem(REMEMBER_EMAIL_KEY) ?? '';
  protected readonly rememberedOrg = signal(localStorage.getItem(REMEMBER_ORG_KEY) ?? '');
  protected readonly rememberedName = signal(localStorage.getItem(REMEMBER_NAME_KEY) ?? '');
  protected readonly brandBadge = computed(() =>
    extractInitials(this.rememberedOrg(), 'PG'),
  );

  protected readonly loading = signal(false);
  protected readonly showPassword = signal(false);
  protected readonly showForgotHint = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    email: [this.rememberedEmail, [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
    rememberMe: [this.rememberedEmail.length > 0],
  });

  protected togglePassword(): void {
    this.showPassword.update((v) => !v);
  }

  protected toggleForgotHint(): void {
    this.showForgotHint.update((v) => !v);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { email, password, rememberMe } = this.form.getRawValue();
    this.loading.set(true);
    this.errorMessage.set(null);

    this.authService.login({ email: email.trim(), password }).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (rememberMe) {
          localStorage.setItem(REMEMBER_EMAIL_KEY, email.trim());
          localStorage.setItem(REMEMBER_ORG_KEY, res.user.organizationName);
          localStorage.setItem(REMEMBER_NAME_KEY, res.user.fullName);
        } else {
          localStorage.removeItem(REMEMBER_EMAIL_KEY);
          localStorage.removeItem(REMEMBER_ORG_KEY);
          localStorage.removeItem(REMEMBER_NAME_KEY);
        }
        const target = res.user.role === 'SuperAdmin' ? '/superadmin' : '/dashboard';
        void this.router.navigate([target]);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(
          extractApiErrorMessage(err, 'Unable to sign in. Please verify your credentials.'),
        );
      },
    });
  }
}
