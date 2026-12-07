import { getSession, register, RETURN_URL_PARAM, returnUrl } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';

const $ = (id) => document.getElementById(id);
const params = new URLSearchParams(window.location.search);

function fail(message) {
  $('register-error').textContent = message;
  $('register-error').classList.toggle('d-none', !message);
  if (message) $('register-error').scrollIntoView({ block: 'center' });
}

if (getSession()) window.location.replace(returnUrl());
if (params.has(RETURN_URL_PARAM)) $('register-login').href = `/Account/Login?${RETURN_URL_PARAM}=${encodeURIComponent(params.get(RETURN_URL_PARAM))}`;

$('register-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  fail('');
  const name = $('register-name').value.trim();
  const phone = $('register-phone').value.trim();
  const password = $('register-password').value;
  if (!name || !phone) return fail(t('account.fillAll'));
  if (password.length < 8) return fail(t('account.tooShort'));
  if (password !== $('register-again').value) return fail(t('account.different'));
  $('register-submit').disabled = true;
  try {
    await register(name, phone, password);
    window.location.assign(returnUrl());
  } catch (error) {
    // A phone with an account (made at the counter): the counter sets its password.
    fail(error?.code === 'PHONE_TAKEN' || error?.code === 'USERNAME_TAKEN' ? t('account.phoneTaken') : await errorMessage(error));
    $('register-submit').disabled = false;
  }
});
