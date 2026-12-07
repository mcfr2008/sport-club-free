import { applyBrand } from '../components/brand.js';
import { isAdmin, isOwner, logout, requireStaff } from '../services/auth/index.js';
import { fromTemplate, setText } from '../components/template.js';
import { setLanguage, t } from '../services/i18n/index.js';
import { chooseVenue, getVenue, getVenues } from '../services/venue/index.js';

// Every page with the sidebar: staff access, user menu, theme/language switches, and venue identity.
const session = requireStaff();

if (session) {
  // What only an ADMIN may use carries data-admin; css/site.css hides it for anyone else (rows drawn
  // later follow too). Display only: the API refuses the rest.
  document.documentElement.classList.toggle('is-admin', isAdmin(session));
  // What only the owner of every branch may use carries data-owner (A65).
  document.documentElement.classList.toggle('is-owner', isOwner(session));
  const user = document.getElementById('sidebar-user');
  const name = session.user.displayName ?? '';
  // Their avatar (A60): DiceBear loads apart, not to hold the rest of the page up.
  import('../components/avatar.js').then(({ drawAvatars }) => drawAvatars(session.user)).catch(() => {});
  user.querySelector('[data-field="name"]').textContent = name;
  user.querySelector('[data-field="role"]').textContent = isOwner(session) ? t('role.OWNER') : session.user.roles.includes('ADMIN') ? t('role.ADMIN')
    : t('role.STAFF');
  user.hidden = false;
}

document.getElementById('sidebar-logout')?.addEventListener('click', async (event) => {
  event.preventDefault();
  await logout();
  window.location.assign('/Account/Login');
});

// data-set-theme, not data-theme: Tabler's CSS reads data-theme on any element as a themed area.
for (const link of document.querySelectorAll('[data-set-theme]')) {
  link.addEventListener('click', (event) => {
    event.preventDefault();
    try {
      localStorage.setItem('tabler-theme', link.dataset.setTheme);
    } catch {
      // Not stored: this page only.
    }
    document.documentElement.setAttribute('data-bs-theme', link.dataset.setTheme);
  });
}

for (const link of document.querySelectorAll('[data-language]')) {
  link.addEventListener('click', (event) => {
    event.preventDefault();
    setLanguage(link.dataset.language);
    window.location.reload();
  });
}

getVenue()
  .then((venue) => {
    // No open branch to work at (A68: theirs closed, or none given): every page here needs one.
    if (session && !venue) {
      window.location.replace('/Account/NoVenue');
      return undefined;
    }
    applyBrand(venue);
    for (const element of document.querySelectorAll('[data-venue-name]')) element.textContent = venue?.name ?? '';
    return drawVenueSwitch(venue);
  })
  .catch(() => {});

// More than one branch (A65): the user menu lists them, the one worked on ticked, and the venue
// shows under the name; choosing another reloads the page for it.
async function drawVenueSwitch(current) {
  const venues = await getVenues();
  const box = document.querySelector('[data-venue-switch]');
  if (!session || !box || venues.length < 2) return;
  box.querySelector('[data-field="list"]').replaceChildren(
    ...venues.map((venue) => {
      const item = fromTemplate('tpl-venue-switch-item');
      setText(item, 'name', venue.name);
      const here = venue.id === current?.id;
      item.querySelector('[data-field="current"]').hidden = !here;
      if (here) item.setAttribute('aria-current', 'true');
      item.addEventListener('click', (event) => {
        event.preventDefault();
        if (here) return;
        chooseVenue(venue.id);
        window.location.reload();
      });
      return item;
    }),
  );
  box.hidden = false;
  const role = document.querySelector('#sidebar-user [data-field="role"]');
  role.textContent = `${role.textContent} · ${current?.name ?? ''}`;
}
