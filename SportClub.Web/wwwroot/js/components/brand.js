import { fileUrl } from '../services/http.js';

// The venue's own logo and colour (A52) over the web's ball icon and blue. The colour goes in as
// --brand-light-* and --brand-dark-* on <html>, which site.css gives to Tabler's primary and link
// colours of each theme; setting them through the CSSOM is allowed by the CSP (no inline style).
// The values are kept in sessionStorage for js/brand-early.js to set on the next page before it paints.
const BRAND_KEY = 'sportclub.brand';
const values = {};

const hexToRgb = (hex) => [1, 3, 5].map((start) => parseInt(hex.slice(start, start + 2), 16));
const rgbToHex = (rgb) => `#${rgb.map((c) => Math.round(c).toString(16).padStart(2, '0')).join('')}`;
// Part of the way to another colour: white lifts, black deepens.
const mix = (rgb, to, amount) => rgb.map((c, i) => c + (to[i] - c) * amount);
const WHITE = [255, 255, 255];
const BLACK = [0, 0, 0];

// WCAG contrast of two colours.
function luminance(rgb) {
  const [r, g, b] = rgb.map((c) => {
    const v = c / 255;
    return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}
const contrast = (a, b) => {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (hi + 0.05) / (lo + 0.05);
};

// A card on Tabler's dark theme, about the lightest ground a link sits on there.
const DARK_SURFACE = [42, 42, 42];

function setColour(prefix, rgb, link) {
  values[`--brand-${prefix}`] = rgbToHex(rgb);
  values[`--brand-${prefix}-rgb`] = rgb.map(Math.round).join(', ');
  values[`--brand-${prefix}-darken`] = rgbToHex(mix(rgb, BLACK, 0.15));
  values[`--brand-${prefix}-link`] = rgbToHex(link);
  values[`--brand-${prefix}-link-rgb`] = link.map(Math.round).join(', ');
  values[`--brand-${prefix}-link-hover`] = rgbToHex(prefix === 'light' ? mix(link, BLACK, 0.2) : mix(link, WHITE, 0.2));
}

// A venue without a colour (or one that took it off) goes back to the web's blue.
function applyColour(hex) {
  const style = document.documentElement.style;
  // Those js/brand-early.js set from the page before go too.
  for (const prefix of ['light', 'dark']) {
    for (const suffix of ['', '-rgb', '-darken', '-link', '-link-rgb', '-link-hover']) {
      style.removeProperty(`--brand-${prefix}${suffix}`);
      delete values[`--brand-${prefix}${suffix}`];
    }
  }
  if (/^#[0-9a-f]{6}$/i.test(hex ?? '')) paint(hexToRgb(hex));
  for (const [name, value] of Object.entries(values)) style.setProperty(name, value);
  try {
    sessionStorage.setItem(BRAND_KEY, JSON.stringify(values));
  } catch {
    // Not kept: the next page sets the colour once it has read the venue.
  }
}

function paint(rgb) {
  // Light: the colour itself (the API takes only colours white text reads on, so text in it reads
  // on white too). Dark: lifted a little, and links lifted until they read on a dark card.
  setColour('light', rgb, rgb);
  let link = mix(rgb, WHITE, 0.3);
  for (let amount = 0.4; contrast(link, DARK_SURFACE) < 4.5 && amount <= 1; amount += 0.1) link = mix(rgb, WHITE, amount);
  setColour('dark', mix(rgb, WHITE, 0.15), link);
}

// [data-venue-logo] images take the venue's logo and their [data-venue-icon] sibling (the trophy) is
// hidden; without a logo the trophy stays.
function applyLogo(logoUrl) {
  for (const img of document.querySelectorAll('[data-venue-logo]')) {
    const icon = img.parentElement.querySelector('[data-venue-icon]');
    if (logoUrl) img.src = fileUrl(logoUrl);
    img.hidden = !logoUrl;
    if (icon) icon.hidden = Boolean(logoUrl);
  }
  // The tab's icon takes the logo too (A54); the type goes with the ball's SVG, the browser reads a
  // logo's (PNG, JPEG or WebP) itself.
  const link = document.querySelector('link[rel="icon"]');
  if (link) {
    link.dataset.defaultHref ??= link.getAttribute('href');
    link.dataset.defaultType ??= link.getAttribute('type') ?? '';
    if (logoUrl) {
      link.href = fileUrl(logoUrl);
      link.removeAttribute('type');
    } else {
      link.href = link.dataset.defaultHref;
      if (link.dataset.defaultType) link.type = link.dataset.defaultType;
    }
  }
}

export function applyBrand(venue) {
  if (!venue) return;
  applyColour(venue.brandColor);
  applyLogo(venue.logoUrl);
}
