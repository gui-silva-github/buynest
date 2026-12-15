import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import enUS from './locales/en-US.json';
import ptBR from './locales/pt-BR.json';

const STORAGE_KEY = 'buynest.lang';

const savedLanguage = (() => {
  try {
    return localStorage.getItem(STORAGE_KEY) ?? 'pt-BR';
  } catch {
    return 'pt-BR';
  }
})();

void i18n.use(initReactI18next).init({
  resources: { 'pt-BR': { translation: ptBR }, 'en-US': { translation: enUS } },
  lng: savedLanguage,
  fallbackLng: 'pt-BR',
  interpolation: { escapeValue: false },
});

i18n.on('languageChanged', (lng) => {
  try {
    localStorage.setItem(STORAGE_KEY, lng);
  } catch {
    /* sem persistência */
  }
});

export default i18n;
