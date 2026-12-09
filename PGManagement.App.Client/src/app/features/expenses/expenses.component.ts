import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ExpenseDto } from '../../core/models/finance.models';
import { ExpenseApiService } from '../../core/services/expense-api.service';
import { PropertyContextService } from '../../core/services/property-context.service';
import { ToastService } from '../../core/services/toast.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { MONTH_OPTIONS, yearOptions } from '../../core/utils/date.util';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ErrorAlertComponent } from '../../shared/components/error-alert.component';
import { ModalDialogComponent } from '../../shared/components/modal-dialog.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { SearchFilterBarComponent } from '../../shared/components/search-filter-bar.component';
import { SkeletonLoaderComponent } from '../../shared/components/skeleton-loader.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';

@Component({
  selector: 'app-expenses',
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
    SearchFilterBarComponent,
    ModalDialogComponent,
    PaginationComponent,
  ],
  templateUrl: './expenses.component.html',
  styleUrl: './expenses.component.css',
})
export class ExpensesComponent {
  private readonly fb = inject(FormBuilder);
  protected readonly propertyContext = inject(PropertyContextService);
  private readonly expenseApi = inject(ExpenseApiService);
  private readonly toast = inject(ToastService);

  private readonly now = new Date();
  protected readonly months = MONTH_OPTIONS;
  protected readonly years = yearOptions(this.now.getFullYear());

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly modalError = signal<string | null>(null);

  protected readonly properties = this.propertyContext.properties;
  protected readonly expenses = signal<ExpenseDto[]>([]);
  protected readonly selectedPropertyId = this.propertyContext.selectedPropertyId;
  protected readonly selectedCategory = signal<number | undefined>(undefined);
  protected readonly selectedYear = signal(this.now.getFullYear());
  protected readonly selectedMonth = signal(this.now.getMonth() + 1);
  protected readonly searchQuery = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = 12;

  protected readonly showForm = signal(false);
  protected readonly editingExpense = signal<ExpenseDto | null>(null);
  protected readonly deletingExpense = signal<ExpenseDto | null>(null);

  protected readonly filteredExpenses = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    if (!q) {
      return this.expenses();
    }
    return this.expenses().filter(
      (e) =>
        e.description.toLowerCase().includes(q) ||
        e.category.toLowerCase().includes(q) ||
        e.propertyName.toLowerCase().includes(q),
    );
  });

  protected readonly pagedExpenses = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredExpenses().slice(start, start + this.pageSize);
  });

  protected readonly summary = computed(() => {
    const list = this.expenses();
    const total = list.reduce((sum, e) => sum + e.amount, 0);
    const utilities = list
      .filter((e) => e.category === 'Electricity' || e.category === 'Water')
      .reduce((sum, e) => sum + e.amount, 0);
    const upkeep = list
      .filter((e) => e.category === 'Maintenance' || e.category === 'Cleaning')
      .reduce((sum, e) => sum + e.amount, 0);
    return { total, utilities, upkeep, count: list.length };
  });

  protected readonly form = this.fb.nonNullable.group({
    propertyId: ['', [Validators.required]],
    category: [1, [Validators.required]],
    amount: [500, [Validators.required, Validators.min(1)]],
    expenseDate: [this.now.toISOString().slice(0, 10), [Validators.required]],
    description: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(500)]],
  });

  constructor() {
    effect(() => {
      const propId = this.propertyContext.selectedPropertyId() || undefined;
      this.page.set(1);
      this.loadExpenses(propId);
    });
  }

  protected onPropertyChange(propertyId: string): void {
    this.propertyContext.selectProperty(propertyId);
  }

  protected onFilterChange(): void {
    this.page.set(1);
    this.loadExpenses();
  }

  protected openCreateForm(): void {
    this.editingExpense.set(null);
    this.modalError.set(null);
    this.form.reset({
      propertyId: this.selectedPropertyId() || this.properties()[0]?.id || '',
      category: 1,
      amount: 500,
      expenseDate: new Date().toISOString().slice(0, 10),
      description: '',
    });
    this.showForm.set(true);
  }

  protected openEditForm(expense: ExpenseDto): void {
    const categoryMap: Record<string, number> = {
      Electricity: 1,
      Water: 2,
      Maintenance: 3,
      Cleaning: 4,
      Other: 5,
    };
    this.editingExpense.set(expense);
    this.modalError.set(null);
    this.form.reset({
      propertyId: expense.propertyId,
      category: categoryMap[expense.category] ?? 5,
      amount: expense.amount,
      expenseDate: expense.expenseDate,
      description: expense.description,
    });
    this.showForm.set(true);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.modalError.set('Please complete all required expense fields before saving.');
      return;
    }

    this.saving.set(true);
    this.modalError.set(null);
    const raw = this.form.getRawValue();
    const editing = this.editingExpense();
    const payload = {
      propertyId: raw.propertyId,
      category: Number(raw.category),
      amount: Number(raw.amount),
      expenseDate: raw.expenseDate,
      description: raw.description,
    };

    const req$ = editing
      ? this.expenseApi.update(editing.id, payload)
      : this.expenseApi.create(payload);

    req$.subscribe({
      next: () => {
        this.saving.set(false);
        this.showForm.set(false);
        this.editingExpense.set(null);
        this.toast.success(editing ? 'Expense updated' : 'Expense recorded', raw.description);
        this.loadExpenses();
      },
      error: (err) => {
        this.saving.set(false);
        this.modalError.set(extractApiErrorMessage(err, 'Failed to save expense.'));
      },
    });
  }

  protected executeDelete(): void {
    const exp = this.deletingExpense();
    if (!exp) {
      return;
    }
    this.deletingExpense.set(null);

    this.expenseApi.delete(exp.id).subscribe({
      next: () => {
        this.toast.success('Expense deleted', exp.description);
        this.loadExpenses();
      },
      error: (err) =>
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to delete expense.')),
    });
  }

  private loadExpenses(propId = this.selectedPropertyId() || undefined): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.expenseApi
      .getAll(propId, this.selectedCategory(), Number(this.selectedYear()), Number(this.selectedMonth()))
      .subscribe({
        next: (list) => {
          this.expenses.set(list);
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load expenses.'));
        },
      });
  }
}
