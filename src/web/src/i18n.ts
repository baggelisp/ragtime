import i18next from 'i18next'
import { initReactI18next } from 'react-i18next'
import { DEFAULT_LANGUAGE } from '@/constants/language.constant'
import el from '@/locales/el.json'
import en from '@/locales/en.json'

void i18next.use(initReactI18next).init({
    resources: { en: { translation: en }, el: { translation: el } },
    lng: DEFAULT_LANGUAGE,
    fallbackLng: DEFAULT_LANGUAGE,
    interpolation: { escapeValue: false },
})

export default i18next
