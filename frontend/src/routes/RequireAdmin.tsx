import type { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';
import { useAuth } from '@/contexts/AuthContext';

/**
 * Guarda de rota para telas só de administrador (operador → volta ao painel).
 * É só conforto de navegação: quem protege de verdade é o backend (policy AdminOnly).
 */
export function RequireAdmin({ children }: { children: ReactNode }) {
  const { isAdmin } = useAuth();
  if (!isAdmin) return <Navigate to="/" replace />;
  return children;
}