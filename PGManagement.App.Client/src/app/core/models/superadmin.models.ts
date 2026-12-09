export interface SuperAdminOverview {
  totalOrganizations: number;
  totalProperties: number;
  trialCount: number;
  activeCount: number;
  paymentPendingCount: number;
  expiredCount: number;
  cancelledOrSuspendedCount: number;
  totalSubscriptionRevenueInr: number;
}

export interface SuperAdminOwner {
  organizationId: string;
  organizationName: string;
  ownerName: string;
  ownerEmail: string;
  ownerPhone: string;
  propertyCount: number;
  planCode: string;
  planName: string;
  subscriptionStatus: string;
  endDateUtc: string;
  trialEndsAtUtc: string | null;
  createdAtUtc: string;
}

export interface SuperAdminProperty {
  id: string;
  organizationId: string;
  organizationName: string;
  name: string;
  propertyType: string;
  city: string;
  state: string;
  totalFloors: number;
  roomCount: number;
  isActive: boolean;
}

export interface SuperAdminSubscription {
  subscriptionId: string;
  organizationId: string;
  organizationName: string;
  ownerEmail: string;
  planCode: string;
  planName: string;
  status: string;
  billingCycle: string;
  startDateUtc: string;
  endDateUtc: string;
  trialEndsAtUtc: string | null;
  isTrialUsed: boolean;
  adminNotes: string | null;
}

export interface ActivateSubscriptionPayload {
  planCode: string;
  billingCycle: 1 | 2;
  durationDays: number;
  customAmountInr?: number | null;
  paymentReference?: string | null;
  notes?: string | null;
}

export interface ExtendSubscriptionPayload {
  additionalDays: number;
  notes?: string | null;
}

export interface UpdateSubscriptionStatusPayload {
  status: number;
  notes?: string | null;
}

export interface PlanEntitlementUpdateItem {
  featureKey: string;
  isEnabled: boolean;
  usageLimit: number | null;
}

export interface UpdateSubscriptionPlanPayload {
  name: string;
  tagline: string;
  monthlyPriceInr: number;
  yearlyPriceInr: number;
  maxProperties: number;
  defaultTrialDays: number;
  isActive: boolean;
  entitlements: PlanEntitlementUpdateItem[];
}

export interface SuperAdminTransaction {
  id: string;
  organizationId: string;
  organizationName: string;
  planName: string;
  billingCycle: string;
  amountInr: number;
  status: string;
  invoiceNumber: string;
  paymentReference: string | null;
  paymentMethod: string;
  paidAtUtc: string | null;
  createdAtUtc: string;
}
