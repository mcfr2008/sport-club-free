import { openActionModal } from '../components/actionModal.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { getSession, isAdmin, isOwner, requireStaff } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { formatDay, formatTime } from '../services/time/index.js';
import {
  activateUser, createUser, deactivateUser, getUser, getUsers, randomPassword, roleName, ROLES, setPassword, setRoles, setVenues, STAFF_ROLES,
} from '../services/user/index.js';
import { getVenue, getVenues } from '../services/venue/index.js';

const $ = (id) => document.getElementById(id);
const PAGE_SIZE = 20;
let page = 1;
let timeZone;
let me;
// The branches the caller works at (A65), and the one worked on; with one, nothing about branches shows.
let venues = [];
let venue;
const branches = () => venues.length > 1;
// OWNER and ADMIN come from the owner only (the API refuses them too).
const OWNER_ROLES = ['OWNER', 'ADMIN'];
const WORK_ROLES = ['STAFF', 'ADMIN'];

function say(message, ok = false) {
  for (const box of [$('users-error'), $('users-done')]) box.classList.add('d-none');
  if (!message) return;
  const box = ok ? $('users-done') : $('users-error');
  field(box, 'message').textContent = message;
  box.classList.remove('d-none');
}

// Checkboxes of roles in a modal body's [data-field="roles"], ticked as given.
function roleChoices(body, choices, ticked) {
  field(body, 'roles').replaceChildren(
    ...choices.map((role) => {
      const choice = fromTemplate('tpl-role-choice');
      const input = choice.querySelector('input');
      input.value = role;
      input.checked = ticked.includes(role);
      input.disabled = OWNER_ROLES.includes(role) && !isOwner(me);
      setText(choice, 'label', roleName(role));
      return choice;
    }),
  );
}
// Checkboxes of the caller's venues in [data-field="venues"] (A65), ticked as given; the box goes
// when the caller has one venue.
function venueChoices(body, ticked) {
  field(body, 'venueBox').hidden = !branches();
  field(body, 'venues').replaceChildren(
    ...venues.map((v) => {
      const choice = fromTemplate('tpl-role-choice');
      const input = choice.querySelector('input');
      input.value = v.id;
      input.checked = ticked.includes(v.id);
      setText(choice, 'label', v.name);
      return choice;
    }),
  );
}
const tickedVenues = (body) => [...field(body, 'venues').querySelectorAll('input:checked')].map((i) => i.value);
// Where someone works, for the list: an owner every branch; others the caller's venues they have.
function venuesText(user) {
  // An owner's badge says every branch already.
  if (user.roles.includes('OWNER') || !user.roles.some((r) => WORK_ROLES.includes(r))) return '';
  const names = venues.filter((v) => user.venueIds.includes(v.id)).map((v) => v.name);
  if (names.length === 0) return t('users.noVenue');
  if (names.length === venues.length) return t('users.allVenues');
  return names.length > 3 ? t('users.someVenues', { names: names.slice(0, 3).join(', '), count: names.length - 3 }) : names.join(', ');
}

const tickedRoles = (body) => [...field(body, 'roles').querySelectorAll('input:checked')].map((i) => i.value);

async function load() {
  const result = await getUsers({ search: $('users-search').value.trim(), role: $('users-role').value, page, pageSize: PAGE_SIZE });
  $('users-rows').replaceChildren(
    ...result.items.map((user) => {
      const tr = fromTemplate('tpl-user-row');
      setText(tr, 'name', user.displayName);
      field(tr, 'inactive').hidden = user.isActive;
      if (!user.isActive) tr.classList.add('text-secondary');
      setText(tr, 'username', user.username);
      setText(tr, 'phone', user.phone ?? '–');
      field(tr, 'roles').append(
        ...user.roles.map((role) => {
          const badge = fromTemplate('tpl-role-badge');
          badge.textContent = roleName(role);
          return badge;
        }),
      );
      setText(tr, 'venues', branches() ? venuesText(user) : '');
      setText(tr, 'lastLogin', user.lastLoginAt ? `${formatDay(user.lastLoginAt, timeZone)} ${formatTime(user.lastLoginAt, timeZone)}` : t('users.never'));
      const rolesButton = tr.querySelector('[data-action="roles"]');
      const closeButton = tr.querySelector('[data-action="deactivate"]');
      const passwordButton = tr.querySelector('[data-action="password"]');
      const openButton = tr.querySelector('[data-action="activate"]');
      // An owner's account is the owner's to change (A65): an admin of a branch has nothing to do on its row.
      if (user.roles.includes('OWNER') && !isOwner(me)) {
        for (const button of tr.querySelectorAll('[data-action]')) button.hidden = true;
        return tr;
      }
      rolesButton.hidden = !user.isActive;
      // One's own password is changed on the account page, with the current one.
      passwordButton.hidden = !user.isActive || user.id === me.user.id;
      openButton.hidden = user.isActive;
      passwordButton.addEventListener('click', () => newPassword(user));
      openButton.addEventListener('click', () => run(() => activateUser(user.id), t('users.activated', { name: user.displayName })));
      // An administrator doesn't close their own account here (the API refuses it too).
      closeButton.hidden = !user.isActive || user.id === me.user.id;
      rolesButton.addEventListener('click', () => editRoles(user));
      closeButton.addEventListener('click', () => deactivate(user));
      return tr;
    }),
  );
  $('users-empty').classList.toggle('d-none', result.items.length > 0);
  const pages = Math.max(1, Math.ceil(result.totalCount / PAGE_SIZE));
  $('users-count').textContent = t('users.count', { count: result.totalCount, page, pages });
  $('users-page').textContent = `${page} / ${pages}`;
  for (const [id, off] of [['users-prev', page <= 1], ['users-next', page >= pages]]) {
    $(id).disabled = off;
    $(id).parentElement.classList.toggle('disabled', off);
  }
}

async function run(work, done) {
  try {
    const result = await work();
    if (result === null) return;
    say(done, true);
    await load();
  } catch (error) {
    say(await errorMessage(error));
  }
}

function editRoles(user) {
  return run(async () => {
    const current = await getUser(user.id);
    return openActionModal({
      title: t(branches() ? 'users.editRolesVenuesOf' : 'users.editRolesOf', { name: user.displayName }), bodyTemplateId: 'tpl-roles-body', submitLabel: t('users.save'),
      prepare: (body) => {
        setText(body, 'who', `${user.username}${user.phone ? ` · ${user.phone}` : ''}`);
        roleChoices(body, ROLES, current.roles);
        venueChoices(body, current.venueIds);
      },
      run: async (body) => {
        const roles = tickedRoles(body);
        const same = (a, b) => a.length === b.length && a.every((x) => b.includes(x));
        let saved = current;
        if (!same(roles, current.roles)) saved = await setRoles(user.id, saved.version, roles);
        // Branches (A65): only the caller's are in the box; the API keeps the others.
        const wanted = tickedVenues(body);
        const had = current.venueIds.filter((id) => venues.some((v) => v.id === id));
        if (branches() && !same(wanted, had)) saved = await setVenues(user.id, saved.version, wanted);
        return saved;
      },
    });
  }, t('users.rolesSaved', { name: user.displayName }));
}

// The new password is said once on the page, for the administrator to give to the person.
async function newPassword(user) {
  try {
    const current = await getUser(user.id);
    let chosen = '';
    const done = await openActionModal({
      title: t('users.setPasswordOf', { name: user.displayName }), bodyTemplateId: 'tpl-password-body', submitLabel: t('users.setPassword'),
      prepare: (body) => {
        setText(body, 'who', `${user.username}${user.phone ? ` · ${user.phone}` : ''}`);
        const input = body.querySelector('#new-password');
        input.value = randomPassword();
        body.querySelector('#new-password-random').addEventListener('click', () => {
          input.value = randomPassword();
        });
      },
      run: (body) => {
        chosen = body.querySelector('#new-password').value;
        return setPassword(user.id, current.version, chosen);
      },
    });
    if (!done) return;
    say(t('users.passwordSet', { name: user.displayName, password: chosen }), true);
    await load();
  } catch (error) {
    say(await errorMessage(error));
  }
}

function deactivate(user) {
  return run(() => openActionModal({
    title: t('users.deactivateTitle', { name: user.displayName }), bodyTemplateId: 'tpl-confirm-body', submitLabel: t('users.deactivate'),
    submitClass: 'btn-danger',
    prepare: (body) => {
      setText(body, 'text', t('users.deactivateText'));
    },
    run: () => deactivateUser(user.id),
  }), t('users.deactivated', { name: user.displayName }));
}

$('user-new').addEventListener('click', () =>
  run(() => openActionModal({
    title: t('users.new'), bodyTemplateId: 'tpl-user-body', submitLabel: t('users.create'),
    prepare: (body) => {
      roleChoices(body, STAFF_ROLES, ['STAFF']);
      venueChoices(body, venue ? [venue.id] : []);
    },
    run: (body) => {
      const value = (id) => body.querySelector(`#${id}`).value.trim();
      return createUser({
        displayName: value('user-name'), username: value('user-username'), phone: value('user-phone') || null,
        password: body.querySelector('#user-password').value, roles: tickedRoles(body),
        // One branch: the API gives the caller's.
        venueIds: branches() ? tickedVenues(body) : undefined,
      });
    },
  }), t('users.created')));

let searchTimer;
$('users-search').addEventListener('input', () => {
  clearTimeout(searchTimer);
  searchTimer = setTimeout(() => {
    page = 1;
    load().catch(async (error) => say(await errorMessage(error)));
  }, 300);
});
$('users-role').addEventListener('change', () => {
  page = 1;
  load().catch(async (error) => say(await errorMessage(error)));
});
$('users-prev').addEventListener('click', () => {
  page -= 1;
  load().catch(async (error) => say(await errorMessage(error)));
});
$('users-next').addEventListener('click', () => {
  page += 1;
  load().catch(async (error) => say(await errorMessage(error)));
});

async function start() {
  me = requireStaff();
  if (!me || !isAdmin(getSession())) return;
  [venue, venues] = await Promise.all([getVenue(), getVenues()]);
  timeZone = venue?.timeZone;
  await load();
}

start().catch(async (error) => say(await errorMessage(error)));
