import { http } from '../http.js';
import { language, t } from '../i18n/index.js';

// What a failed request says, in the page's language: the API's catalog (GET /error-codes: a
// template per code in Thai and English with {args}), fetched once.
let catalog;

async function loadCatalog() {
  catalog ??= http
    .get('/error-codes', { skipAuth: true })
    .then(({ data }) => new Map(data.map((entry) => [entry.code, entry])))
    .catch(() => new Map());
  return catalog;
}

export async function errorMessage(error) {
  if (error?.code === 'NETWORK_ERROR' || error?.code === 'TIMEOUT') return t('error.network');
  const entry = (await loadCatalog()).get(error?.code);
  if (!entry) return t('error.generic');
  const template = entry[language] ?? entry.en;
  return template.replace(/\{(\w+)\}/g, (placeholder, name) => (error.args?.[name] !== undefined ? String(error.args[name]) : placeholder));
}
