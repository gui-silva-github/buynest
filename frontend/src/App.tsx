import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { App as AntApp, ConfigProvider, Spin } from 'antd';
import enUS from 'antd/locale/en_US';
import ptBR from 'antd/locale/pt_BR';
import { Suspense } from 'react';
import { useTranslation } from 'react-i18next';
import { RouterProvider } from 'react-router-dom';
import { ApiError } from '@/api/httpClient';
import { AuthProvider } from '@/contexts/AuthContext';
import { router } from '@/routes/router';
import { theme } from '@/theme';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000, // listagem inicial fica em cache por 30s (sem refetch a cada navegação)
      refetchOnWindowFocus: false,
      // erro 4xx não adianta repetir; 5xx/rede tenta de novo até 2x
      retry: (failureCount, error) =>
        !(error instanceof ApiError && error.status >= 400 && error.status < 500) && failureCount < 2,
    },
  },
});

export default function App() {
  const { i18n } = useTranslation();

  return (
    <QueryClientProvider client={queryClient}>
      <ConfigProvider theme={theme} locale={i18n.resolvedLanguage === 'en-US' ? enUS : ptBR}>
        <AntApp>
          <AuthProvider>
            <Suspense fallback={<Spin fullscreen />}>
              <RouterProvider router={router} />
            </Suspense>
          </AuthProvider>
        </AntApp>
      </ConfigProvider>
    </QueryClientProvider>
  );
}
