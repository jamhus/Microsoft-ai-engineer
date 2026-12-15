import type { LanguageAction } from './languageTypes';

export const LANGUAGE_SAMPLE_URL = '/api/language/sample';
export const LANGUAGE_PII_URL = '/api/language/pii';

export const LANGUAGE_ACTIONS: Record<
  LanguageAction,
  { url: string; button: string; busy: string; title: string; hint: string; icon: string }
> = {
  translate: {
    url: '/api/language/translate',
    button: 'Översätt till svenska',
    busy: 'Översätter…',
    title: 'Översättning',
    hint: 'Betydelsen på svenska (arabiska → svenska).',
    icon: 'bi-translate',
  },
  transliterate: {
    url: '/api/language/transliterate',
    button: 'Translitterera',
    busy: 'Translittererar…',
    title: 'Translitterering',
    hint: 'Samma ord, men med latinska tecken. Betydelsen översätts inte.',
    icon: 'bi-alphabet',
  },
};
