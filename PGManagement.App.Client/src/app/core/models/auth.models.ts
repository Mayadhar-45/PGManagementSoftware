export interface OwnerProfile {
  userId: string;
  organizationId: string;
  organizationName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  role: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: OwnerProfile;
}

export interface LoginPayload {
  email: string;
  password: string;
}

export interface RegisterOwnerPayload {
  organizationName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  password: string;
  planCode?: string;
}

export interface UpdateOwnerProfilePayload {
  fullName: string;
  phoneNumber: string;
}

export interface ChangePasswordPayload {
  currentPassword: string;
  newPassword: string;
}

export interface ApiProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}
