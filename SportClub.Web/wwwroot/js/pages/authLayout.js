import { setLanguage } from '../services/i18n/index.js';
import { applyBrand } from '../components/brand.js';
import { getVenue } from '../services/venue/index.js';

// The login, sign-up and password pages (_LayoutAuth): the venue's name, logo and colour, and the language switch.

for (const link of document.querySelectorAll('[data-language]')) {
  link.addEventListener('click', (event) => {
    event.preventDefault();
    setLanguage(link.dataset.language);
    window.location.reload();
  });
}

function drawVenue(venue) {
  if (!venue) return;
  applyBrand(venue);
  for (const element of document.querySelectorAll('[data-venue-name]')) element.textContent = venue.name;
}

getVenue().then(drawVenue).catch(() => {
  // The page keeps App:Name and the web's colour.
});
