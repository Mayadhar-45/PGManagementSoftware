import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  MonthlyFinancialPointDto,
  PendingRentItemDto,
  PropertyOccupancyReportDto,
} from '../../core/models/finance.models';
import { PropertyContextService } from '../../core/services/property-context.service';
import { ReportApiService } from '../../core/services/report-api.service';
import { SubscriptionApiService } from '../../core/services/subscription-api.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { monthLabel, yearOptions } from '../../core/utils/date.util';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { FeatureLockBannerComponent } from '../../shared/components/feature-lock-banner.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [
    CurrencyPipe,
    FormsModule,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorAlertComponent,
    StatCardComponent,
    StatusBadgeComponent,
    FeatureLockBannerComponent,
  ],
  templateUrl: './reports.component.html',
  styleUrl: './reports.component.css',
})
export class ReportsComponent {
  protected readonly propertyContext = inject(PropertyContextService);
  protected readonly subscriptionApi = inject(SubscriptionApiService);
  private readonly reportApi = inject(ReportApiService);
  private readonly toast = inject(ToastService);

  private readonly now = new Date();
  protected readonly years = yearOptions(this.now.getFullYear());
  protected readonly monthLabel = monthLabel;

  protected readonly loading = signal(true);
  protected readonly exporting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly properties = this.propertyContext.properties;
  protected readonly selectedPropertyId = this.propertyContext.selectedPropertyId;
  protected readonly selectedYear = signal(this.now.getFullYear());

  protected readonly occupancy = signal<PropertyOccupancyReportDto[]>([]);
  protected readonly pendingRent = signal<PendingRentItemDto[]>([]);
  protected readonly monthlyOverview = signal<MonthlyFinancialPointDto[]>([]);

  protected readonly reportsUnlocked = computed(() =>
    this.subscriptionApi.hasFeature('Reports.Standard'),
  );
  protected readonly exportExcelPdfUnlocked = computed(() =>
    this.subscriptionApi.hasFeature('Reports.ExportExcelPdf'),
  );

  protected readonly annualTotals = computed(() => {
    const pts = this.monthlyOverview();
    const collected = pts.reduce((sum, p) => sum + p.rentCollected, 0);
    const expenses = pts.reduce((sum, p) => sum + p.totalExpenses, 0);
    const pending = pts.reduce((sum, p) => sum + p.pendingRent, 0);
    return {
      collected,
      expenses,
      netIncome: collected - expenses,
      pending,
    };
  });

  protected readonly chartBars = computed(() => {
    const pts = this.monthlyOverview();
    const maxVal = Math.max(1, ...pts.flatMap((p) => [p.rentCollected, p.totalExpenses]));
    return pts.map((p) => ({
      label: monthLabel(p.month).slice(0, 3),
      collected: p.rentCollected,
      expenses: p.totalExpenses,
      collectedPct: Math.round((p.rentCollected / maxVal) * 100),
      expensesPct: Math.round((p.totalExpenses / maxVal) * 100),
    }));
  });

  constructor() {
    effect(() => {
      const propId = this.propertyContext.selectedPropertyId() || undefined;
      const unlocked = this.reportsUnlocked();
      if (!unlocked) {
        this.loading.set(false);
        return;
      }
      this.loadReports(propId);
    });
  }

  protected onPropertyChange(propertyId: string): void {
    this.propertyContext.selectProperty(propertyId);
  }

  protected onFilterChange(): void {
    if (this.reportsUnlocked()) {
      this.loadReports();
    }
  }

  protected exportCsv(): void {
    if (!this.exportExcelPdfUnlocked()) {
      return;
    }
    const headers = ['Month', 'Year', 'Rent Billed', 'Rent Collected', 'Pending Rent', 'Expenses', 'Net Income'];
    const rows = this.monthlyOverview().map((p) => [
      monthLabel(p.month),
      p.year,
      p.rentBilled,
      p.rentCollected,
      p.pendingRent,
      p.totalExpenses,
      p.netIncome,
    ]);
    const csvLines = [
      headers.join(','),
      ...rows.map((r) => r.map((cell) => `"${String(cell).replace(/"/g, '""')}"`).join(',')),
    ];
    const blob = new Blob(['\uFEFF' + csvLines.join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = `pg-financial-report-${this.selectedYear()}.csv`;
    anchor.click();
    URL.revokeObjectURL(url);
    this.toast.success('Excel CSV exported', `Saved pg-financial-report-${this.selectedYear()}.csv`);
  }

  protected printPdfReport(): void {
    if (!this.exportExcelPdfUnlocked()) {
      return;
    }
    window.print();
  }

  protected exportData(): void {
    this.exporting.set(true);
    this.errorMessage.set(null);

    this.reportApi.exportOrganizationData().subscribe({
      next: (payload) => {
        this.exporting.set(false);
        const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' });
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = `pg-manager-export-${new Date().toISOString().slice(0, 10)}.json`;
        anchor.click();
        URL.revokeObjectURL(url);
        this.toast.success('JSON backup exported');
      },
      error: (err) => {
        this.exporting.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to export organization data.'));
      },
    });
  }

  private loadReports(propId = this.selectedPropertyId() || undefined): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    const year = Number(this.selectedYear());

    forkJoin({
      occupancy: this.reportApi.getOccupancy(propId),
      pendingRent: this.reportApi.getPendingRent(propId),
      monthlyOverview: this.reportApi.getMonthlyOverview(year, propId),
    }).subscribe({
      next: ({ occupancy, pendingRent, monthlyOverview }) => {
        this.occupancy.set(occupancy);
        this.pendingRent.set(pendingRent);
        this.monthlyOverview.set(monthlyOverview);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load reports.'));
      },
    });
  }
}
