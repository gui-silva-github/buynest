import { LogoutOutlined, ShopOutlined } from '@ant-design/icons';
import { Avatar, Button, Flex, Layout, Segmented, Spin, Tooltip, Typography } from 'antd';
import { Suspense, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, Outlet } from 'react-router-dom';
import { useAuth } from '@/contexts/AuthContext';
import { RealtimeBridge } from '@/realtime/RealtimeBridge';
import { brand } from '@/theme';
import { BrandLogo } from './BrandLogo';
import { SideMenu } from './SideMenu';

/** Layout das telas autenticadas. O <Outlet/> é o "Template Method": o miolo muda, a moldura não. */
export function AppLayout() {
  const { user, logout } = useAuth();
  const { t, i18n } = useTranslation();
  const [collapsed, setCollapsed] = useState(false);

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <RealtimeBridge />
      <Layout.Sider
        className="bn-sider"
        collapsible
        collapsed={collapsed}
        onCollapse={setCollapsed}
        breakpoint="lg"
        width={240}
        style={{ position: 'sticky', top: 0, height: '100vh', overflow: 'auto' }}
      >
        <Link
          to="/"
          style={{
            display: 'flex',
            justifyContent: collapsed ? 'center' : 'flex-start',
            padding: collapsed ? '20px 0 24px' : '20px 24px 24px',
          }}
        >
          <BrandLogo compact={collapsed} />
        </Link>
        <SideMenu />
      </Layout.Sider>

      <Layout>
        <Layout.Header className="bn-header">
          <Flex justify="space-between" align="center" style={{ height: '100%' }}>
            <Flex
              align="center"
              gap={8}
              className="bn-tenant-pill"
              style={{
                padding: '4px 12px',
                borderRadius: 999,
                background: brand.tealSoft,
                color: brand.tealDark,
                lineHeight: 1.6,
              }}
            >
              <ShopOutlined />
              <Typography.Text style={{ color: 'inherit', fontWeight: 600 }}>
                {user?.tenantName}
              </Typography.Text>
            </Flex>

            <Flex align="center" gap={16}>
              <Segmented
                size="small"
                value={i18n.resolvedLanguage}
                options={[
                  { label: 'PT', value: 'pt-BR' },
                  { label: 'EN', value: 'en-US' },
                ]}
                onChange={(lng) => void i18n.changeLanguage(String(lng))}
              />
              <Flex align="center" gap={10}>
                <Avatar
                  style={{
                    background: `linear-gradient(135deg, ${brand.navy}, ${brand.teal})`,
                    fontWeight: 600,
                  }}
                >
                  {user?.name.charAt(0).toUpperCase()}
                </Avatar>
                <div className="bn-header-user-text" style={{ lineHeight: 1.25 }}>
                  <div style={{ fontWeight: 600, color: brand.navy }}>{user?.name}</div>
                  <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                    {t(`roles.${user?.role}`)}
                  </Typography.Text>
                </div>
              </Flex>
              <Tooltip title={t('layout.logout')}>
                <Button
                  type="text"
                  shape="circle"
                  icon={<LogoutOutlined />}
                  onClick={logout}
                  aria-label={t('layout.logout')}
                />
              </Tooltip>
            </Flex>
          </Flex>
        </Layout.Header>

        <Layout.Content className="bn-content">
          <Suspense fallback={<Spin size="large" style={{ display: 'block', marginTop: 80 }} />}>
            <Outlet />
          </Suspense>
        </Layout.Content>
      </Layout>
    </Layout>
  );
}