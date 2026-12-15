import { http } from "@/api/httpClient";
import type { AuthResponse, CurrentUser, LoginRequest, RegisterRequest } from '@/types/auth';

export const AuthApi = {
    login: (dto: LoginRequest) => http.post<AuthResponse>('/api/auth/login', dto),
    register: (dto: RegisterRequest) => http.post<AuthResponse>('/api/auth/register', dto),
    me: () => http.get<CurrentUser>('/api/auth/me'),
};