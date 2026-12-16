import { Button, Form as AntForm, Typography } from 'antd';
import { Form, Formik } from 'formik';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import * as yup from 'yup';
import { ApiError } from '@/api/httpClient';
import { TextInput } from '@/components/inputs';
import { useAuth } from '@/contexts/AuthContext';
import { EMAIL_REGEX } from '@/utils/regex';
import { AuthCard } from './AuthCard';

export default function LoginPage() {
  const { t } = useTranslation();
  const { login, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [error, setError] = useState<string | null>(null);

  const from = (location.state as { from?: string } | null)?.from ?? '/';
  if (isAuthenticated) return <Navigate to={from} replace />;

  const schema = yup.object({
    email: yup.string().required(t('validation.required')).matches(EMAIL_REGEX, t('validation.email')),
    password: yup.string().required(t('validation.required')),
  });

  return (
    <AuthCard
      title={t('login.title')}
      subtitle={t('login.subtitle')}
      error={error}
      footer={
        <Typography.Text type="secondary">
          {t('login.noAccount')} <Link to="/register">{t('login.createAccount')}</Link>
        </Typography.Text>
      }
    >
      <Formik
        initialValues={{ email: '', password: '' }}
        validationSchema={schema}
        onSubmit={async (values) => {
          setError(null);
          try {
            await login(values);
            navigate(from, { replace: true });
          } catch (e) {
            setError(e instanceof ApiError && e.status === 401 ? t('login.invalid') : (e as Error).message);
          }
        }}
      >
        {({ isSubmitting }) => (
          <AntForm layout="vertical" component={false}>
            <Form noValidate>
              <TextInput name="email" label={t('login.email')} type="email" autoFocus />
              <TextInput name="password" label={t('login.password')} type="password" />
              <Button type="primary" htmlType="submit" size="large" block loading={isSubmitting}>
                {t('login.submit')}
              </Button>
            </Form>
          </AntForm>
        )}
      </Formik>
    </AuthCard>
  );
}