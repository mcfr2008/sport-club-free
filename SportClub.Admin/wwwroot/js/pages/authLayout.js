import { applyBrand } from '../components/brand.js';
import { setLanguage } from '../services/i18n/index.js';
import { getVenue } from '../services/venue/index.js';

// The pages without the sidebar that carry the logo (login, change password): the venue's name, logo and
// colour (A54), and the language switch.
for (const link of document.querySelectorAll('[data-language]')) {
  link.addEventListener('click', (event) => {
    event.preventDefault();
    setLanguage(link.dataset.language);
    window.location.reload();
  });
}

getVenue()
  .then((venue) => {
    applyBrand(venue);
    if (venue) for (const element of document.querySelectorAll('[data-venue-name]')) element.textContent = venue.name;
  })
  .catch(() => {});
