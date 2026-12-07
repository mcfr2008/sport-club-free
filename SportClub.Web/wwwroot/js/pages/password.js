import { changePassword, LOGIN_PATH, requireLogin } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';

const $ = (id) => document.getElementById(id);

function fail(message) {
  $('password-error').textContent = message;
  $('password-error').classList.toggle('d-none', !message);
}

requireLogin();

$('password-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  fail('');
  const current = $('password-current').value;
  const next = $('password-new').value;
  if (!current || next.length < 8) return fail(t('account.tooShort'));
  if (next !== $('password-again').value) return fail(t('account.different'));
  $('password-submit').disabled = true;
  try {
    await changePassword(current, next);
    // Every device is signed out, this one too.
    window.location.assign(`${LOGIN_PATH}?changed=1`);
  } catch (error) {
    fail(await errorMessage(error));
    $('password-submit').disabled = false;
  }
});
