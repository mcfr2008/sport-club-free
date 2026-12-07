import { getMe, updateMe } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { avatarUrl, drawAvatars, newSeed, seedOf } from '../components/avatar.js';

// One's own profile (A60): a new face at each press of shuffle, kept with the name, phone and email
// when saved (PUT /auth/me with the version read). layout.js has checked the login.
const $ = (id) => document.getElementById(id);
let me = null;
let seed = '';

function say(id, message) {
  $(id).querySelector('[data-field="message"]').textContent = message;
  $(id).classList.toggle('d-none', !message);
}

function drawFace() {
  $('profile-avatar').src = avatarUrl(seed);
  const changed = seed !== seedOf(me);
  $('profile-undo').classList.toggle('d-none', !changed);
  $('profile-unsaved').classList.toggle('d-none', !changed);
}

function draw() {
  seed = seedOf(me);
  $('profile-name').textContent = me.displayName;
  $('profile-roles').textContent = me.roles.filter((role) => ['OWNER', 'ADMIN', 'STAFF'].includes(role)).map((role) => t(`role.${role}`)).join(' · ');
  $('profile-username').value = me.username;
  $('profile-display-name').value = me.displayName;
  $('profile-phone').value = me.phone ?? '';
  $('profile-email').value = me.email ?? '';
  drawFace();
}

$('profile-shuffle').addEventListener('click', () => {
  seed = newSeed();
  drawFace();
});
$('profile-undo').addEventListener('click', () => {
  seed = seedOf(me);
  drawFace();
});

$('profile-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  say('profile-error', '');
  say('profile-done', '');
  const displayName = $('profile-display-name').value.trim();
  if (!displayName) return say('profile-error', t('profile.nameRequired'));
  $('profile-submit').disabled = true;
  try {
    me = await updateMe(me.version, {
      displayName,
      phone: $('profile-phone').value.trim() || null,
      email: $('profile-email').value.trim() || null,
      avatarSeed: seed,
    });
    draw();
    drawAvatars(me);
    const sidebarName = document.querySelector('#sidebar-user [data-field="name"]');
    if (sidebarName) sidebarName.textContent = me.displayName;
    say('profile-done', t('profile.saved'));
  } catch (error) {
    say('profile-error', await errorMessage(error));
  } finally {
    $('profile-submit').disabled = false;
  }
});

try {
  me = await getMe();
  draw();
} catch (error) {
  say('profile-error', await errorMessage(error));
  $('profile-submit').disabled = true;
}
