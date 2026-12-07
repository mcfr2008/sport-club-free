import { getMe, requireLogin, updateMe } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { avatarUrl, drawAvatars, newSeed, seedOf } from '../components/avatar.js';

// One's own profile (A60): a new face at each press of shuffle, kept with the name, phone and email
// when saved (PUT /auth/me with the version read).
const $ = (id) => document.getElementById(id);
let me = null;
let seed = '';

function say(id, message) {
  $(id).textContent = message;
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
  $('profile-phone').textContent = me.phone ?? '';
  $('profile-display-name').value = me.displayName;
  $('profile-phone-input').value = me.phone ?? '';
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
  const phone = $('profile-phone-input').value.trim();
  // Customers log in with the phone: it is not left empty here.
  if (!displayName || !phone) return say('profile-error', t('account.fillAll'));
  $('profile-submit').disabled = true;
  try {
    me = await updateMe(me.version, { displayName, phone, email: $('profile-email').value.trim() || null, avatarSeed: seed });
    draw();
    drawAvatars(me);
    for (const element of document.querySelectorAll('[data-member-name]')) element.textContent = me.displayName;
    say('profile-done', t('profile.saved'));
  } catch (error) {
    say('profile-error', await errorMessage(error));
  } finally {
    $('profile-submit').disabled = false;
  }
});

if (requireLogin()) {
  try {
    me = await getMe();
    draw();
  } catch (error) {
    say('profile-error', await errorMessage(error));
    $('profile-submit').disabled = true;
  }
}
