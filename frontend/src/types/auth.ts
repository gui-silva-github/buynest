export type Role = 'Admin' | 'Operator';

export interface CurrentUser {
  id: string;
  name: string;
  email: string;
  role: Role;
  tenantId: string;
  tenantName: string;
}


export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: CurrentUser;
}

export interface LoginRequest {
  email: string;
  password: string;
}

/** Cadastro de uma nova empresa (tenant) com o seu primeiro administrador. */
export interface RegisterRequest {
  companyName: string;
  name: string;
  email: string;
  password: string;
}