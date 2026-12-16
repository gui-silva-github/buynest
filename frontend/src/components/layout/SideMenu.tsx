import {
  AppstoreOutlined,
  CreditCardOutlined,
  DashboardOutlined,
  InboxOutlined,
  ShoppingCartOutlined,
  TeamOutlined,
} from '@ant-design/icons';
import { Menu } from 'antd';
import { useTranslation } from 'react-i18next';
import { useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '@/contexts/AuthContext';

const ITEMS = [
  { key: '/', icon: <DashboardOutlined />, label: 'menu.dashboard' },
  { key: '/users', icon: <TeamOutlined />, label: 'menu.users', adminOnly: true },
  { key: '/products', icon: <AppstoreOutlined />, label: 'menu.products', adminOnly: true },
  { key: '/inventory', icon: <InboxOutlined />, label: 'menu.inventory' },
  { key: '/orders', icon: <ShoppingCartOutlined />, label: 'menu.orders' },
  { key: '/payments', icon: <CreditCardOutlined />, label: 'menu.payments' },
];

export function SideMenu() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { pathname } = useLocation();
  const { isAdmin } = useAuth();

  const items = ITEMS.filter((item) => isAdmin || !item.adminOnly);

  // item ativo = rota mais específica que é prefixo da URL atual
  const selected = items
    .map((i) => i.key)
    .filter((key) => (key === '/' ? pathname === '/' : pathname.startsWith(key)))
    .sort((a, b) => b.length - a.length)[0];

  return (
    <Menu
      mode="inline"
      selectedKeys={selected ? [selected] : []}
      items={items.map(({ key, icon, label }) => ({ key, icon, label: t(label) }))}
      onClick={({ key }) => navigate(key)}
    />
  );
}