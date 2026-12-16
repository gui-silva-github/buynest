import { Button, Form as AntForm, Typography } from 'antd';
import { Form, Formik } from 'formik';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, Navigate, useNavigate } from 'react-router-dom';
import * as yup from 'yup';
import { ApiError } from '@/api/httpClient';
import { TextInput } from '@/components/inputs';
import { useAuth } from '@/contexts/AuthContext';
import { applyApiErrorsToForm } from '@/hooks/useFormApiErrors';
import type { RegisterRequest } from '@/types/auth';
import { EMAIL_REGEX, STRONG_PASSWORD_REGEX } from '@/utils/regex';
import { AuthCard } from './AuthCard';

/** Cadastro de uma nova empresa (tenant): quem se cadastra vira o administrador dela. */
export default function RegisterPage() {
  const { t } = useTranslation();
  const { register, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);

  if (isAuthenticated) return <Navigate to="/" replace />;

  // mesmas regras do RegisterTenantRequestValidator (backend)
  const schema = yup.object({
    companyName: yup
      .string()
      .trim()
      .required(t('validation.required'))
      .max(150, t('validation.max', { max: 150 })),
    name: yup
      .string()
      .trim()
      .required(t('validation.required'))
      .max(150, t('validation.max', { max: 150 })),
    email: yup.string().required(t('validation.required')).matches(EMAIL_REGEX, t('validation.email')),
    password: yup
      .string()
      .required(t('validation.required'))
      .matches(STRONG_PASSWORD_REGEX, t('register.passwordRule')),
    confirmPassword: yup
      .string()
      .required(t('validation.required'))
      .oneOf([yup.ref('password')], t('register.passwordMismatch')),
  });

  return (
    <AuthCard
      title={t('register.title')}
      subtitle={t('register.subtitle')}
      error={error}
      footer={
        <Typography.Text type="secondary">
          {t('register.hasAccount')} <Link to="/login">{t('register.signIn')}</Link>
        </Typography.Text>
      }
    >
      <Formik
        initialValues={{ companyName: '', name: '', email: '', password: '', confirmPassword: '' }}
        validationSchema={schema}
        onSubmit={async ({ confirmPassword: _, ...values }, helpers) => {
          setError(null);
          const dto: RegisterRequest = {
            ...values,
            companyName: values.companyName.trim(),
            name: values.name.trim(),
          };
          try {
            await register(dto);
            navigate('/', { replace: true });
          } catch (e) {
            if (e instanceof ApiError && e.isValidation) applyApiErrorsToForm(e, helpers);
            else if (e instanceof ApiError && e.code === 'email_in_use')
              helpers.setFieldError('email', e.message);
            else setError((e as Error).message);
          }
        }}
      >
        {({ isSubmitting }) => (
          <AntForm layout="vertical" component={false}>
            <Form noValidate>
              <TextInput name="companyName" label={t('register.companyName')} autoFocus />
              <TextInput name="name" label={t('register.name')} />
              <TextInput name="email" label={t('login.email')} type="email" />
              <TextInput name="password" label={t('login.password')} type="password" />
              <TextInput name="confirmPassword" label={t('register.confirmPassword')} type="password" />
              <Button type="primary" htmlType="submit" size="large" block loading={isSubmitting}>
                {t('register.submit')}
              </Button>
            </Form>
          </AntForm>
        )}
      </Formik>
    </AuthCard>
  );
}