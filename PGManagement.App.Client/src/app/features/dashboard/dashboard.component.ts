import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { MonthlyFinancialPointDto, RentRecordDto } from '../../core/models/finance.models';
import { DashboardSummaryDto } from '../../core/models/pg.models';
import { RegistrationSummaryDto } from '../../core/models/tenant.models';
import { DashboardApiService } from '../../core/services/dashboard-api.service';
import { AuthService } from '../../core/services/auth.service';
import { PropertyContextService } from '../../core/services/property-context.service';
import { RegistrationApiService } from '../../core/services/registration-api.service';
import { RentApiService } from '../../core/services/rent-api.service';
import { ReportApiService } from '../../core/services/report-api.service';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { FeatureLockBannerComponent } from '../../shared/components/feature-lock-banner.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
    FormsModule,
    RouterLink,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorAlertComponent,
    StatCardComponent,
    StatusBadgeComponent,
    FeatureLockBannerComponent,
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css',
})
export class DashboardComponent {
  private readonly dashboardApi = inject(DashboardApiService);
  private readonly rentApi = inject(RentApiService);
  private readonly registrationApi = inject(RegistrationApiService);
  private readonly reportApi = inject(ReportApiService);
  protected readonly authService = inject(AuthService);
  protected readonly propertyContext = inject(PropertyContextService);
  protected readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly router = inject(Router);

  protected readonly ownerFirstName = computed(() => {
    const fullName = this.authService.currentUser()?.fullName?.trim();
    if (!fullName) {
      return 'Owner';
    }
    return fullName;
  });

  protected readonly workspaceContextLabel = computed(() => {
    const selectedId = this.propertyContext.selectedPropertyId();
    if (selectedId) {
      const prop = this.propertyContext.properties().find((p) => p.id === selectedId);
      if (prop) {
        return prop.name;
      }
    }
    return this.authService.organizationName();
  });

  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly summary = signal<DashboardSummaryDto | null>(null);
  protected readonly pendingRentItems = signal<RentRecordDto[]>([]);
  protected readonly recentRegistrations = signal<RegistrationSummaryDto[]>([]);
  protected readonly monthlySeries = signal<MonthlyFinancialPointDto[]>([]);

  protected readonly reportsEnabled = computed(
    () => this.subscriptionApi.currentSubscription()?.features['Reports.Standard'] === true,
  );

  protected readonly occupancyRate = computed(() => {
    const s = this.summary();
    if (!s || s.totalBeds <= 0) {
      return 0;
    }
    return Math.round((s.occupiedBeds / s.totalBeds) * 100);
  });

  protected readonly chartPoints = computed(() => {
    const raw = this.monthlySeries();
    const currentMonth = new Date().getMonth() + 1;
    const slice = raw.length > 0
      ? raw.filter((p) => p.month <= currentMonth).slice(-6)
      : [];

    const maxVal = Math.max(
      1,
      ...slice.flatMap((p) => [p.rentCollected, p.totalExpenses]),
    );

    return slice.map((p) => ({
      label: MONTH_NAMES[(p.month - 1) % 12] ?? String(p.month),
      collected: p.rentCollected,
      expenses: p.totalExpenses,
      collectedPct: Math.round((p.rentCollected / maxVal) * 100),
      expensesPct: Math.round((p.totalExpenses / maxVal) * 100),
    }));
  });

  protected readonly currentMonthComparison = computed(() => {
    const s = this.summary();
    if (!s) {
      return { incomePct: 0, expensePct: 0, net: 0 };
    }
    const maxVal = Math.max(1, s.monthlyRentCollected, s.monthlyExpenses);
    return {
      incomePct: Math.round((s.monthlyRentCollected / maxVal) * 100),
      expensePct: Math.round((s.monthlyExpenses / maxVal) * 100),
      net: s.monthlyRentCollected - s.monthlyExpenses,
    };
  });

  constructor() {
    effect(() => {
      const propId = this.propertyContext.selectedPropertyId() || undefined;
      const canLoadReports = this.reportsEnabled();
      this.loadDashboard(propId, canLoadReports);
    });
  }

  protected onPropertyChange(propertyId: string): void {
    this.propertyContext.selectProperty(propertyId);
  }

  protected formatAction(action: string): string {
    return action.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  protected goToProperties(): void {
    void this.router.navigate(['/properties']);
  }

  private loadDashboard(propertyId: string | undefined, loadMonthlyReport: boolean): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    const now = new Date();
    const year = now.getFullYear();
    const month = now.getMonth() + 1;

    forkJoin({
      summary: this.dashboardApi.getSummary(propertyId),
      rentRecords: this.rentApi.getRecords(propertyId, year, month).pipe(catchError(() => of([] as RentRecordDto[]))),
      registrations: this.registrationApi.getAll(propertyId).pipe(catchError(() => of([] as RegistrationSummaryDto[]))),
      monthly: loadMonthlyReport
        ? this.reportApi.getMonthlyOverview(year, propertyId).pipe(catchError(() => of([] as MonthlyFinancialPointDto[])))
        : of([] as MonthlyFinancialPointDto[]),
    }).subscribe({
      next: ({ summary, rentRecords, registrations, monthly }) => {
        this.summary.set(summary);
        this.pendingRentItems.set(
          rentRecords.filter((r) => r.status !== 'Paid').slice(0, 5),
        );
        this.recentRegistrations.set(registrations.slice(0, 5));
        this.monthlySeries.set(monthly);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load dashboard data.'));
      },
    });
  }
}
