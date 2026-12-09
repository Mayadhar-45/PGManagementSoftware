export interface PropertyDto {
  id: string;
  name: string;
  propertyType: string;
  addressLine1: string;
  city: string;
  state: string;
  pinCode: string | null;
  contactNumber: string;
  totalFloors: number;
  description: string | null;
  defaultRentDueDay: number;
  defaultSecurityDeposit: number;
  isActive: boolean;
  totalRooms: number;
  totalBeds: number;
  occupiedBeds: number;
  availableBeds: number;
  createdAtUtc: string;
}

export interface CreatePropertyPayload {
  name: string;
  propertyType: number;
  addressLine1: string;
  city: string;
  state: string;
  pinCode?: string | null;
  contactNumber: string;
  totalFloors: number;
  description?: string | null;
  defaultRentDueDay: number;
  defaultSecurityDeposit: number;
}

export interface UpdatePropertyPayload extends CreatePropertyPayload {
  isActive: boolean;
}

export interface BedDto {
  id: string;
  bedLabel: string;
  status: 'Vacant' | 'Occupied' | 'Reserved' | 'Maintenance' | string;
  currentTenantId: string | null;
  currentTenantName: string | null;
}

export interface RoomDto {
  id: string;
  propertyId: string;
  propertyName: string;
  roomNumber: string;
  floor: string;
  totalBeds: number;
  occupiedBeds: number;
  availableBeds: number;
  monthlyRentPerBed: number;
  status: 'Available' | 'Full' | 'Maintenance' | string;
  beds: BedDto[];
}

export interface CreateRoomPayload {
  propertyId: string;
  roomNumber: string;
  floor: string;
  totalBeds: number;
  monthlyRentPerBed: number;
}

export interface UpdateRoomPayload {
  roomNumber: string;
  floor: string;
  totalBeds: number;
  monthlyRentPerBed: number;
  status: number;
}

export interface RecentPaymentItemDto {
  paymentId: string;
  tenantName: string;
  propertyName: string;
  amount: number;
  paymentMethod: string;
  paymentDate: string;
}

export interface RecentActivityItemDto {
  id: string;
  action: string;
  entityName: string;
  entityId: string | null;
  createdAtUtc: string;
}

export interface DashboardSummaryDto {
  totalRooms: number;
  totalBeds: number;
  occupiedBeds: number;
  vacantBeds: number;
  totalActiveTenants: number;
  pendingRegistrations: number;
  monthlyRentCollected: number;
  pendingRent: number;
  totalOutstandingRent: number;
  monthlyExpenses: number;
  recentPayments: RecentPaymentItemDto[];
  recentActivities: RecentActivityItemDto[];
}
