import type { ApiErrorBody } from '@/types/api';
import { isEmpty } from '@/utils/isEmpty';

/** Erro normalizado de qualquer chamada HTTP - sempre no mesmo formato para a UI. */
export class ApiError extends Error {
    readonly status: number;
    readonly code: string;
    readonly errors?: Record<string, string[]>;
    readonly traceId?: string;

    constructor(status: number, body: Partial<ApiErrorBody>) {
        super(body.message ?? 'Erro inesperado.');
        this.name = 'ApiError';
        this.status = status;
        this.code = body.code ?? 'unknown_error';
        this.errors = body.errors;
        this.traceId = body.traceId;
    }

    get isValidation() {
        return this.status === 400 && !!this.errors;
    }
}

type TokenProvider = () => string | null;
type UnauthorizedHandler = () => void;

let getToken: TokenProvider = () => null;
let onUnauthorized: UnauthorizedHandler = () => undefined;

/** O AuthContext registra aqui como obter o token e o que fazer no 401 (Inversão de Dependência). */
export const configureHttpClient = (tokenProvider: TokenProvider, unauthorized: UnauthorizedHandler) => {
    getToken = tokenProvider;
    onUnauthorized = unauthorized;
}

const BASE_URL = import.meta.env.VITE_API_URL ?? '';

export const toQueryString = (params?: Record<string, unknown>) => {
    if (!params) return '';
    const query = new URLSearchParams();
    Object.entries(params).forEach(([key, value]) => {
        if (!isEmpty(value)) query.append(key, String(value));
    });
    const qs = query.toString();
    return qs ? `?${qs}` : '';
};

type Method = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';

async function request<T>(
    method: Method,
    url: string,
    body?: unknown,
    headers?: Record<string, string>,
): Promise<T> {
    const token = getToken();

    let response: Response;
    try {
        response = await fetch(`${BASE_URL}${url}`, {
            method,
            headers: {
                Accept: 'application/json',
                ...(body !== undefined ? { 'Content-Type': 'application/json' } : {}),
                ...(token ? { Authorization: `Bearer ${token}` } : {}),
                ...headers,
            },
            body: body !== undefined ? JSON.stringify(body) : undefined,
        });
    } catch {
        throw new ApiError(0, { code: 'network_error', message: 'Não foi possível conectar ao servidor.' });
    }

    if (response.status === 401 && token) onUnauthorized();

    if (!response.ok) {
        const errorBody = (await response.json().catch(() => ({}))) as Partial<ApiErrorBody>;
        if (!errorBody.message) {
            errorBody.message =
                response.status === 401
                    ? 'Sessão expirada ou credenciais inválidas.'
                    : response.status === 403
                        ? 'Você não tem permissão para esta ação.'
                        : response.status === 429
                            ? 'Muitas requisições. Aguarde um instante.'
                            : `Erro ${response.status}.`;
        }
        throw new ApiError(response.status, errorBody);
    }

    if (response.status === 204) return undefined as T;
    const text = await response.text();
    return (text ? JSON.parse(text) : undefined) as T;
}

/** Facade do HTTP: GET, POST, PUT, PATCH, DELETE (CRUD). */
export const http = {
    get: <T>(url: string, params?: Record<string, unknown>) =>
        request<T>('GET', `${url}${toQueryString(params)}`),
    post: <T>(url: string, body?: unknown, headers?: Record<string, string>) =>
        request<T>('POST', url, body, headers),
    put: <T = void>(url: string, body?: unknown) => request<T>('PUT', url, body),
    patch: <T = void>(url: string, body?: unknown) => request<T>('PATCH', url, body),
    delete: <T = void>(url: string) => request<T>('DELETE', url),
};