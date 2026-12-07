import { getSession, loginUrl, logout } from '../services/auth/index.js';
import { setLanguage } from '../services/i18n/index.js';
import { applyBrand } from '../components/brand.js';
import { fromTemplate, setText } from '../components/template.js';
import { canChooseVenue, chooseVenue, getVenue, getVenues } from '../services/venue/index.js';

for (const link of document.querySelectorAll('[data-set-theme]')) {
  link.addEventListener('click', (event) => {
    event.preventDefault();
    const theme = link.dataset.setTheme;
    try { localStorage.setItem('tabler-theme', theme); } catch { }
    document.documentElement.setAttribute('data-bs-theme', theme);
  });
}

for (const link of document.querySelectorAll('[data-language]')) {
  link.addEventListener('click', (event) => {
    event.preventDefault();
    setLanguage(link.dataset.language);
    window.location.reload();
  });
}

const session = getSession();
for (const element of document.querySelectorAll(session ? '[data-guest]' : '[data-member]')) element.remove();
for (const element of document.querySelectorAll('[data-member]')) element.hidden = false;
for (const element of document.querySelectorAll('[data-member-name]')) element.textContent = session?.user?.displayName ?? '';
if (session) import('../components/avatar.js').then(({ drawAvatars }) => drawAvatars(session.user)).catch(() => {});
for (const link of document.querySelectorAll('[data-login-link]')) link.href = loginUrl();
for (const link of document.querySelectorAll('[data-logout]')) {
  link.addEventListener('click', async (event) => {
    event.preventDefault();
    await logout();
    window.location.assign('/');
  });
}

function drawVenue(venue) {
  if (!venue) return;
  applyBrand(venue);
  for (const element of document.querySelectorAll('[data-venue-name]')) element.textContent = venue.name;
  for (const element of document.querySelectorAll('[data-venue-address]')) element.textContent = venue.address ? `· ${venue.address}` : '';
}

async function drawVenueSwitch(current) {
  const box = document.querySelector('[data-venue-switch]');
  if (!box || !(await canChooseVenue())) return;
  box.querySelector('[data-field="list"]').replaceChildren(
    ...(await getVenues()).map((venue) => {
      const item = fromTemplate('tpl-venue-switch-item');
      setText(item, 'name', venue.name);
      setText(item, 'address', venue.address ?? '');
      const here = venue.id === current?.id;
      item.querySelector('[data-field="current"]').hidden = !here;
      if (here) item.setAttribute('aria-current', 'true');
      item.addEventListener('click', (event) => {
        event.preventDefault();
        chooseVenue(venue.id);
        window.location.assign('/');
      });
      return item;
    }),
  );
  box.hidden = false;
}

try {
  const venue = await getVenue();
  drawVenue(venue);
  await drawVenueSwitch(venue);
} catch {
  // Individual pages report API errors; the brand remains the configured app name.
}
