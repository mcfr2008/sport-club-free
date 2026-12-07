import { getSession, login, RETURN_URL_PARAM, returnUrl } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';

const $ = (id) => document.getElementById(id);
const params = new URLSearchParams(window.location.search);

function fail(message) {
  $('login-error').textContent = message;
  $('login-error').classList.toggle('d-none', !message);
}

// Already logged in: straight back.
if (getSession()) window.location.replace(returnUrl());

// Signing up keeps the page to come back to.
if (params.has(RETURN_URL_PARAM)) $('login-register').href = `/Account/Register?${RETURN_URL_PARAM}=${encodeURIComponent(params.get(RETURN_URL_PARAM))}`;
if (params.has('changed')) {
  $('login-note').textContent = t('account.changed');
  $('login-note').classList.remove('d-none');
}

$('login-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  fail('');
  const phone = $('login-phone').value.trim();
  const password = $('login-password').value;
  if (!phone || !password) return fail(t('account.fillBoth'));
  $('login-submit').disabled = true;
  try {
    await login(phone, password);
    window.location.assign(returnUrl());
  } catch (error) {
    fail(await errorMessage(error));
    $('login-submit').disabled = false;
  }
});
