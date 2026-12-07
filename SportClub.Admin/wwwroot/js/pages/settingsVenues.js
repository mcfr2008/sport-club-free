import { openActionModal } from '../components/actionModal.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { getSession, isOwner, requireStaff } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { setFlash, takeFlash } from '../services/flash.js';
import { t } from '../services/i18n/index.js';
import { createVenue, setVenueOpen } from '../services/settings/index.js';
import { chooseVenue, getVenue, getVenueList } from '../services/venue/index.js';

const $ = (id) => document.getElementById(id);

function say(message, ok = false, next = false) {
  for (const box of [$('settings-error'), $('settings-done')]) box.classList.add('d-none');
  if (!message) return;
  const box = ok ? $('settings-done') : $('settings-error');
  field(box, 'message').textContent = message;
  if (ok) field(box, 'next').hidden = !next;
  box.classList.remove('d-none');
}

// Work on that branch from now on in this browser: every page reads it again.
function workAt(venue) {
  chooseVenue(venue.id);
  setFlash({ venueWorkAt: venue.name });
  window.location.assign('/Settings/Venues');
}

// Close a branch or open it again (A68), asked first; the API says what is still to come.
async function setOpen(venue, open) {
  try {
    const done = await openActionModal({
      title: t(open ? 'venues.reopenTitle' : 'venues.closeTitle', { name: venue.name }),
      bodyTemplateId: open ? 'tpl-venue-reopen-body' : 'tpl-venue-close-body',
      submitLabel: t(open ? 'venues.reopen' : 'venues.close'),
      submitClass: open ? 'btn-primary' : 'btn-danger',
      run: () => setVenueOpen(venue, open),
    });
    if (!done) return;
    // The picker and the chosen branch follow on the next page.
    setFlash({ [open ? 'venueReopened' : 'venueClosed']: venue.name });
    window.location.assign('/Settings/Venues');
  } catch (error) {
    say(await errorMessage(error));
  }
}

async function load() {
  const [venues, current] = await Promise.all([getVenueList(), getVenue()]);
  $('venue-rows').replaceChildren(
    ...venues.map((venue) => {
      const tr = fromTemplate('tpl-venue-row');
      setText(tr, 'name', venue.name);
      setText(tr, 'code', venue.code);
      setText(tr, 'timeZone', venue.timeZone);
      const open = venue.isActive;
      const here = open && venue.id === current?.id;
      field(tr, 'current').hidden = !here;
      field(tr, 'closed').hidden = open;
      if (!open) tr.classList.add('text-secondary');
      const work = tr.querySelector('[data-action="work"]');
      work.hidden = here || !open;
      work.addEventListener('click', () => workAt(venue));
      const close = tr.querySelector('[data-action="close"]');
      close.hidden = !open;
      close.addEventListener('click', () => setOpen(venue, false));
      const reopen = tr.querySelector('[data-action="reopen"]');
      reopen.hidden = open;
      reopen.addEventListener('click', () => setOpen(venue, true));
      return tr;
    }),
  );
}

$('venue-new').addEventListener('click', async () => {
  try {
    const created = await openActionModal({
      title: t('venues.new'), bodyTemplateId: 'tpl-venue-body', submitLabel: t('venues.create'),
      run: (body) => {
        const value = (id) => body.querySelector(`#${id}`).value.trim();
        return createVenue({ name: value('venue-name'), code: value('venue-code').toUpperCase(), timeZone: value('venue-time-zone') });
      },
    });
    if (!created) return;
    // A new branch is set up next: the back office works on it from here.
    chooseVenue(created.id);
    setFlash({ venueCreated: created.name });
    window.location.assign('/Settings/Venues');
  } catch (error) {
    say(await errorMessage(error));
  }
});

async function start() {
  const session = requireStaff();
  if (!session) return;
  if (!isOwner(getSession())) {
    $('venues-owner-only').hidden = false;
    return;
  }
  const flash = takeFlash();
  if (flash?.venueCreated) say(t('venues.created', { name: flash.venueCreated }), true, true);
  else if (flash?.venueWorkAt) say(t('venues.workingAt', { name: flash.venueWorkAt }), true);
  else if (flash?.venueClosed) say(t('venues.closed', { name: flash.venueClosed }), true);
  else if (flash?.venueReopened) say(t('venues.reopened', { name: flash.venueReopened }), true);
  await load();
}

start().catch(async (error) => say(await errorMessage(error)));
