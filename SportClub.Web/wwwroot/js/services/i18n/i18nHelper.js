// The texts of the user interface in the page's language (from the ecosystem's Shared.Web). The
// server picks the language (cookie set by setLanguage, else the browser's) and puts it on
// <html lang>; the texts come from Locales/<language>.json as a module whose address is in
// <meta name="text-catalog-url">.
export const LANGUAGES = ['th', 'en'];
export const DEFAULT_LANGUAGE = 'th';

// Also in Localization/TextCatalog.cs.
const LANGUAGE_COOKIE = 'sportclub.lang';
// How dates and numbers are written in each language.
const LOCALES = { th: 'th-TH', en: 'en-GB' };

export const language = LANGUAGES.includes(document.documentElement.lang) ? document.documentElement.lang : DEFAULT_LANGUAGE;
export const locale = LOCALES[language];

async function loadCatalog() {
  const url = document.querySelector('meta[name="text-catalog-url"]')?.content;
  if (!url) return {};
  try {
    return (await import(url)).default;
  } catch {
    // The texts couldn't be loaded: t() then shows the keys rather than nothing.
    return {};
  }
}

// Loaded before any module that imports this one runs, so t() works at the top of a module.
const catalog = await loadCatalog();
const pluralRules = new Intl.PluralRules(locale);

// Fills {placeholder}s from params. A missing value keeps the placeholder.
function fill(template, params) {
  return template.replace(/\{(\w+)\}/g, (placeholder, name) => {
    const value = params[name];
    return value === undefined || value === null ? placeholder : String(value);
  });
}

// The text for a key, with {placeholder}s filled from params. When params has a numeric `count`
// and the catalog has plural forms of the key ("key.#one", "key.#other"), the form for that count
// is used. A key the catalog doesn't have is returned as is.
export function t(key, params) {
  let template;
  if (typeof params?.count === 'number') {
    template = catalog[`${key}.#${pluralRules.select(params.count)}`] ?? catalog[`${key}.#other`];
  }
  template ??= catalog[key];
  if (template === undefined) return key;
  return params ? fill(template, params) : template;
}

// Stores the choice for a year. The page has to be loaded again to show it: the server writes
// the texts of the views.
export function setLanguage(choice) {
  if (!LANGUAGES.includes(choice)) return;
  document.cookie = `${LANGUAGE_COOKIE}=${choice}; path=/; max-age=31536000; samesite=lax`;
}
