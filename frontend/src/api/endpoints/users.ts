import { http } from '@/api/httpClient';
import type { CreateUserDto, User } from '@/types/users';

/** Somente administradores (o backend exige a policy AdminOnly). */
export const UsersApi = {
  list: () => http.get<User[]>('/api/users'),
  create: (dto: CreateUserDto) => http.post<{ id: string }>('/api/users', dto),
};

export const userKeys = {
  all: ['users'] as const,
};
