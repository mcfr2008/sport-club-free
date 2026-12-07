import { getSession, homeAfterLogin, isStaff, login } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';

// The login page (Tabler's sign-in-illustration.html; the logo and language switch: authLayout.js): username or phone and password, to SportClub.Api.
const form = document.getElementById('signin-form');
const errorBox = document.getElementById('signin-error');
const submit = document.getElementById('signin-submit');

function fail(message) {
  errorBox.querySelector('[data-field="message"]').textContent = message;
  errorBox.classList.remove('d-none');
}

// Back from changing the password: say why the login is asked again.
if (new URLSearchParams(window.location.search).has('changed')) document.getElementById('signin-changed').classList.remove('d-none');

// Already logged in as staff: straight to the page asked for.
if (isStaff(getSession())) window.location.replace(homeAfterLogin(getSession()));

form.addEventListener('submit', async (event) => {
  event.preventDefault();
  errorBox.classList.add('d-none');
  const loginName = document.getElementById('signin-login').value.trim();
  const password = document.getElementById('signin-password').value;
  if (!loginName || !password) {
    fail(t('login.required'));
    return;
  }
  submit.disabled = true;
  try {
    const session = await login(loginName, password);
    window.location.assign(homeAfterLogin(session));
  } catch (error) {
    fail(await errorMessage(error));
    submit.disabled = false;
  }
});

