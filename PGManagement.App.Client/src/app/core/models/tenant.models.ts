export interface TenantDocumentDto {
  id: string;
  documentType: string;
  originalFileName: string;
  contentType: string;
  fileSizeBytes: number;
  createdAtUtc: string;
}

export interface TenantSummaryDto {
  id: string;
  propertyId: string;
  propertyName: string;
  roomId: string | null;
  roomNumber: string | null;
  bedId: string | null;
  bedLabel: string | null;
  fullName: string;
  mobileNumber: string;
  joiningDate: string;
  vacatingDate: string | null;
  monthlyRent: number;
  securityDeposit: number;
  status: string;
}

export interface TenantDetailDto {
  id: string;
  propertyId: string;
  propertyName: string;
  roomId: string | null;
  roomNumber: string | null;
  bedId: string | null;
  bedLabel: string | null;
  fullName: string;
  mobileNumber: string;
  email: string | null;
  dateOfBirth: string | null;
  currentAddress: string | null;
  permanentAddress: string | null;
  city: string | null;
  state: string | null;
  pinCode: string | null;
  emergencyContactName: string | null;
  emergencyContactRelationship: string | null;
  emergencyContactNumber: string | null;
  joiningDate: string;
  vacatingDate: string | null;
  monthlyRent: number;
  securityDeposit: number;
  status: string;
  sourceRegistrationId: string | null;
  documents: TenantDocumentDto[];
}

export interface CreateTenantPayload {
  propertyId: string;
  roomId: string;
  bedId: string;
  fullName: string;
  mobileNumber: string;
  email?: string | null;
  dateOfBirth?: string | null;
  currentAddress?: string | null;
  permanentAddress?: string | null;
  city?: string | null;
  state?: string | null;
  pinCode?: string | null;
  emergencyContactName?: string | null;
  emergencyContactRelationship?: string | null;
  emergencyContactNumber?: string | null;
  joiningDate: string;
  monthlyRent: number;
  securityDeposit: number;
}

export interface UpdateTenantPayload {
  fullName: string;
  mobileNumber: string;
  email?: string | null;
  monthlyRent: number;
  securityDeposit: number;
  roomId?: string | null;
  bedId?: string | null;
  status: number;
}

export interface CreateRegistrationLinkPayload {
  propertyId: string;
  preferredRoomId?: string | null;
  preferredBedId?: string | null;
  expiryHours: number;
}

export interface CreateRegistrationLinkResponse {
  registrationId: string;
  rawToken: string;
  relativePath: string;
  expiresAtUtc: string;
  status: string;
}

export interface RegistrationSummaryDto {
  id: string;
  propertyId: string;
  propertyName: string;
  status: string;
  expiresAtUtc: string;
  isRevoked: boolean;
  fullName: string | null;
  mobileNumber: string | null;
  expectedJoiningDate: string | null;
  submittedAtUtc: string | null;
  documentCount: number;
  createdAtUtc: string;
}

export interface RegistrationDetailDto {
  id: string;
  propertyId: string;
  propertyName: string;
  preferredRoomId: string | null;
  preferredRoomNumber: string | null;
  preferredBedId: string | null;
  preferredBedLabel: string | null;
  status: string;
  expiresAtUtc: string;
  isRevoked: boolean;
  submittedAtUtc: string | null;
  reviewedAtUtc: string | null;
  rejectionReason: string | null;
  fullName: string | null;
  mobileNumber: string | null;
  email: string | null;
  dateOfBirth: string | null;
  currentAddress: string | null;
  permanentAddress: string | null;
  city: string | null;
  state: string | null;
  pinCode: string | null;
  emergencyContactName: string | null;
  emergencyContactRelationship: string | null;
  emergencyContactNumber: string | null;
  expectedJoiningDate: string | null;
  documents: TenantDocumentDto[];
}

export interface ApproveRegistrationPayload {
  roomId: string;
  bedId: string;
  joiningDate: string;
  monthlyRent: number;
  securityDeposit: number;
}

export interface PublicBedOptionDto {
  bedId: string;
  bedLabel: string;
}

export interface PublicRoomOptionDto {
  roomId: string;
  roomNumber: string;
  floor: string;
  monthlyRentPerBed: number;
  vacantBeds: PublicBedOptionDto[];
}

export interface PublicRegistrationContextDto {
  propertyName: string;
  city: string;
  preferredRoomId: string | null;
  preferredRoomNumber: string | null;
  preferredBedId: string | null;
  preferredBedLabel: string | null;
  expiresAtUtc: string;
  availableRooms: PublicRoomOptionDto[];
}

export interface SubmitPublicRegistrationPayload {
  fullName: string;
  mobileNumber: string;
  email?: string | null;
  dateOfBirth?: string | null;
  currentAddress: string;
  permanentAddress: string;
  city: string;
  state: string;
  pinCode: string;
  emergencyContactName: string;
  emergencyContactRelationship: string;
  emergencyContactNumber: string;
  expectedJoiningDate: string;
  preferredRoomId?: string | null;
  preferredBedId?: string | null;
}
