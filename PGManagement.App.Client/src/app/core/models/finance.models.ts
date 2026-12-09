export interface RentRecordDto {
  id: string;
  tenantId: string;
  tenantName: string;
  mobileNumber: string;
  propertyId: string;
  propertyName: string;
  roomNumber: string | null;
  bedLabel: string | null;
  billingYear: number;
  billingMonth: number;
  dueAmount: number;
  paidAmount: number;
  outstandingAmount: number;
  dueDate: string;
  status: string;
  lastPaymentDate: string | null;
}

export interface RentPaymentDto {
  id: string;
  rentRecordId: string;
  tenantId: string;
  tenantName: string;
  propertyId: string;
  propertyName: string;
  billingYear: number;
  billingMonth: number;
  amount: number;
  paymentDate: string;
  paymentMethod: string;
  referenceNumber: string | null;
  notes: string | null;
  createdAtUtc: string;
}

export interface RentCollectionSummaryDto {
  billingYear: number;
  billingMonth: number;
  totalBilled: number;
  totalCollected: number;
  totalPending: number;
  paidCount: number;
  pendingOrPartialCount: number;
}

export interface GenerateMonthlyRentResponse {
  generatedCount: number;
  alreadyExistingCount: number;
}

export interface RecordRentPaymentPayload {
  tenantId: string;
  billingYear: number;
  billingMonth: number;
  amount: number;
  paymentDate: string;
  paymentMethod: number;
  referenceNumber?: string | null;
  notes?: string | null;
}

export interface ExpenseDto {
  id: string;
  propertyId: string;
  propertyName: string;
  category: string;
  amount: number;
  expenseDate: string;
  description: string;
  createdAtUtc: string;
}

export interface CreateExpensePayload {
  propertyId: string;
  category: number;
  amount: number;
  expenseDate: string;
  description: string;
}

export interface MonthlyFinancialPointDto {
  year: number;
  month: number;
  rentBilled: number;
  rentCollected: number;
  pendingRent: number;
  totalExpenses: number;
  netIncome: number;
}

export interface PropertyOccupancyReportDto {
  propertyId: string;
  propertyName: string;
  totalRooms: number;
  totalBeds: number;
  occupiedBeds: number;
  vacantBeds: number;
  occupancyRatePercent: number;
}

export interface PendingRentItemDto {
  rentRecordId: string;
  tenantId: string;
  tenantName: string;
  mobileNumber: string;
  propertyName: string;
  roomNumber: string | null;
  billingYear: number;
  billingMonth: number;
  dueAmount: number;
  paidAmount: number;
  outstandingAmount: number;
  dueDate: string;
  status: string;
}
