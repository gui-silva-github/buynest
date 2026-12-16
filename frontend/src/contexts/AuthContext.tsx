import { useQueryClient } from '@tanstack/react-query';
import { createContext, useCallback, useContext, useMemo, useRef, useState, type ReactNode } from 'react';
import { AuthApi } from '@/api/endpoints/auth';
import { configureHttpClient } from '@/api/httpClient';
import type { AuthResponse, CurrentUser, LoginRequest, RegisterRequest } from '@/types/auth';

interface Session {
    token: string;
    expiresAt: string;
    user: CurrentUser;
}

interface AuthContextValue {
    user: CurrentUser | null;
    token: string | null;
    isAuthenticated: boolean;
    isAdmin: boolean;
    login: (dto: LoginRequest) => Promise<void>;
    register: (dto: RegisterRequest) => Promise<void>;
    logout: () => void;
}

const STORAGE_KEY = 'buynest.session';

// localStorage pode falhar (aba anônima, bloqueio) -> sempre em try/catch
const readSession = (): Session | null => {
    try {
        const raw = localStorage.getItem(STORAGE_KEY);
        if (!raw) return null;
        const session = JSON.parse(raw) as Session;
        return new Date(session.expiresAt) > new Date() ? session : null;
    } catch {
        return null;
    }
};

const writeSession = (session: Session | null) => {
    try {
        if (session) localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
        else localStorage.removeItem(STORAGE_KEY);
    } catch {
        /* ignora: a sessão fica só em memória */
    }
};

const AuthContext = createContext<AuthContextValue | null>(null);

/**
 * Context como "Mediator": qualquer componente acessa usuário/login/logout sem prop drilling.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [session, setSession] = useState<Session | null>(readSession);
  const tokenRef = useRef<string | null>(session?.token ?? null);
  tokenRef.current = session?.token ?? null;

  const logout = useCallback(() => {
    writeSession(null);
    setSession(null);
    queryClient.clear(); // não deixa dados de um tenant no cache para o próximo login
  }, [queryClient]);

  // configurado durante o render para valer já nas primeiras queries dos filhos
  configureHttpClient(() => tokenRef.current, logout);

  const startSession = useCallback((response: AuthResponse) => {
    const next: Session = { token: response.accessToken, expiresAt: response.expiresAt, user: response.user };
    writeSession(next);
    tokenRef.current = next.token;
    setSession(next);
  }, []);

  const login = useCallback(
    async (dto: LoginRequest) => startSession(await AuthApi.login(dto)),
    [startSession],
  );

  // o cadastro já devolve o token: a pessoa entra direto, sem precisar fazer login em seguida
  const register = useCallback(
    async (dto: RegisterRequest) => startSession(await AuthApi.register(dto)),
    [startSession],
  );

  const value = useMemo<AuthContextValue>(
    () => ({
      user: session?.user ?? null,
      token: session?.token ?? null,
      isAuthenticated: !!session,
      isAdmin: session?.user.role === 'Admin',
      login,
      register,
      logout,
    }),
    [session, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components -- hook do próprio contexto
export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth deve ser usado dentro de <AuthProvider>');
  return context;
}