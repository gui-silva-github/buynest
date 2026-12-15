import type { Role } from './auth';

export interface User {
  id: string;
  name: string;
  email: string;
  role: Role;
  isActive: boolean;
  createdAt: string;
}

/** Novo usuário da mesma empresa (o tenant vem do token de quem cria). */
export interface CreateUserDto {
  name: string;
  email: string;
  password: string;
  role: Role;
}