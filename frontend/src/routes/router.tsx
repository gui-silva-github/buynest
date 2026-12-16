import { lazy } from 'react';
import { createBrowserRouter } from 'react-router-dom';
import { AppLayout } from '@/components/layout/AppLayout';
import { RequireAdmin } from './RequireAdmin';
import { RequireAuth } from './RequireAuth';

// Lazy loading: cada página vira um "chunk" baixado só quando a rota é acessada
const LoginPage = lazy(() => import('@/pages/auth/LoginPage'));
const RegisterPage = lazy(() => import('@/pages/auth/RegisterPage'));
const DashboardPage = lazy(() => import('@/pages/dashboard/DashboardPage'));
const ProductListPage = lazy(() => import('@/pages/products/ProductListPage'));
const ProductCreatePage = lazy(() => import('@/pages/products/ProductCreatePage'));
const ProductDetailsPage = lazy(() => import('@/pages/products/ProductDetailsPage'));
const InventoryListPage = lazy(() => import('@/pages/inventory/InventoryListPage'));
const InventoryDetailsPage = lazy(() => import('@/pages/inventory/InventoryDetailsPage'));
const OrderListPage = lazy(() => import('@/pages/orders/OrderListPage'));
const OrderCreatePage = lazy(() => import('@/pages/orders/OrderCreatePage'));
const OrderDetailsPage = lazy(() => import('@/pages/orders/OrderDetailsPage'));
const PaymentListPage = lazy(() => import('@/pages/payments/PaymentListPage'));
const UserListPage = lazy(() => import('@/pages/users/UserListPage'));
const NotFoundPage = lazy(() => import('@/pages/NotFoundPage'));

// Data router (createBrowserRouter) — necessário para o useBlocker (guard de alterações não salvas)
export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  { path: '/register', element: <RegisterPage /> },
  {
    path: '/',
    element: (
      <RequireAuth>
        <AppLayout />
      </RequireAuth>
    ),
    children: [
      { index: true, element: <DashboardPage /> },
      // operador não acessa o cadastro de produtos
      {
        path: 'users',
        element: (
          <RequireAdmin>
            <UserListPage />
          </RequireAdmin>
        ),
      },
      {
        path: 'products',
        element: (
          <RequireAdmin>
            <ProductListPage />
          </RequireAdmin>
        ),
      },
      {
        path: 'products/new',
        element: (
          <RequireAdmin>
            <ProductCreatePage />
          </RequireAdmin>
        ),
      },
      {
        path: 'products/:id',
        element: (
          <RequireAdmin>
            <ProductDetailsPage />
          </RequireAdmin>
        ),
      },
      { path: 'inventory', element: <InventoryListPage /> },
      { path: 'inventory/:productId', element: <InventoryDetailsPage /> },
      { path: 'orders', element: <OrderListPage /> },
      { path: 'orders/new', element: <OrderCreatePage /> },
      { path: 'orders/:id', element: <OrderDetailsPage /> },
      { path: 'payments', element: <PaymentListPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]);