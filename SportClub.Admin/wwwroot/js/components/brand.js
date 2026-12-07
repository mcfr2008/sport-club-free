import { fileUrl } from '../services/http.js';

// The back office's logo (A54): its own, else the venue's public one (A52), else the trophy icon (A62).
// [data-venue-logo] images take it and their [data-venue-icon] sibling (the trophy) is hidden; the
// tab's icon (<link rel="icon">) takes it too. The path is kept in sessionStorage so the next page
// sets it before the venue has been read again.
const BRAND_KEY = 'sportclub.admin.logo';

function draw(logoUrl) {
  for (const img of document.querySelectorAll('[data-venue-logo]')) {
    const icon = img.parentElement.querySelector('[data-venue-icon]');
    if (logoUrl) img.src = fileUrl(logoUrl);
    img.hidden = !logoUrl;
    if (icon) icon.hidden = Boolean(logoUrl);
  }
  const link = document.querySelector('link[rel="icon"]');
  if (link) {
    link.dataset.defaultHref ??= link.getAttribute('href');
    link.dataset.defaultType ??= link.getAttribute('type') ?? '';
    // The type goes with the ball's SVG: a logo is PNG, JPEG or WebP and the browser reads which.
    if (logoUrl) {
      link.href = fileUrl(logoUrl);
      link.removeAttribute('type');
    } else {
      link.href = link.dataset.defaultHref;
      if (link.dataset.defaultType) link.type = link.dataset.defaultType;
    }
  }
}

function cached() {
  try {
    return sessionStorage.getItem(BRAND_KEY);
  } catch {
    return null;
  }
}

export function applyBrand(venue) {
  if (!venue) return;
  const logoUrl = venue.adminLogoUrl ?? venue.logoUrl ?? null;
  draw(logoUrl);
  try {
    if (logoUrl) sessionStorage.setItem(BRAND_KEY, logoUrl);
    else sessionStorage.removeItem(BRAND_KEY);
  } catch {
    // Not kept: the next page shows the trophy until it has read the venue.
  }
}

// What the page before knew, until the venue is read.
const known = cached();
if (known) draw(known);
