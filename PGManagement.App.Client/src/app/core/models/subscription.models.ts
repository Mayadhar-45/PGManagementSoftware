export interface PlanEntitlement {
  featureKey: string;
  displayName: string;
  category: string;
  isEnabled: boolean;
  usageLimit: number | null;
}

export interface SubscriptionPlan {
  id: string;
  code: string;
  name: string;
  tagline: string;
  monthlyPriceInr: number;
  yearlyPriceInr: number;
  maxProperties: number;
  defaultTrialDays: number;
  isActive: boolean;
  entitlements: PlanEntitlement[];
}

export interface CurrentSubscription {
  subscriptionId: string;
  planCode: string;
  planName: string;
  status: string;
  billingCycle: string;
  monthlyPriceInr: number;
  yearlyPriceInr: number;
  startDateUtc: string;
  endDateUtc: string;
  trialEndsAtUtc: string | null;
  remainingTrialDays: number;
  isTrialActive: boolean;
  isWritable: boolean;
  maxProperties: number;
  features: Record<string, boolean>;
  featureLimits: Record<string, number | null>;
}

export interface SubscriptionTransaction {
  id: string;
  planName: string;
  billingCycle: string;
  amountInr: number;
  status: string;
  invoiceNumber: string;
  paymentReference: string | null;
  paymentMethod: string;
  paidAtUtc: string | null;
  createdAtUtc: string;
  notes: string | null;
}

export interface ChangePlanPayload {
  planCode: string;
  billingCycle: 1 | 2;
}

export interface RenewSubscriptionPayload {
  billingCycle: 1 | 2;
}

export interface OwnerNotification {
  id: string;
  notificationType: string;
  title: string;
  message: string;
  isRead: boolean;
  createdAtUtc: string;
}
