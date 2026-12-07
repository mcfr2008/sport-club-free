import { http, ifMatch } from '../http.js';
import { clearSession, getSession, setSession } from './authHelper.js';

// POST /auth/login with a phone (or username); keeps the session. Rejects with an ApiError
// (INVALID_CREDENTIALS, ACCOUNT_LOCKED, ...).
export async function login(loginName, password) {
  const { data } = await http.post('/auth/login', { login: loginName, password }, { skipAuth: true });
  setSession(data);
  return data;
}

// A customer's own account (role CUSTOMER), then logged in. The username comes from the phone, as
// one made at the counter: "c" + its digits with the country code (0812345678 → c66812345678);
// customers log in with the phone itself.
export async function register(displayName, phone, password) {
  const digits = phone.replace(/\D/g, '');
  const username = `c${digits.startsWith('0') ? `66${digits.slice(1)}` : digits}`;
  await http.post('/auth/register', { username, password, displayName, phone }, { skipAuth: true });
  return login(phone, password);
}

// One's own password, with the current one; the API signs out every device after it.
export async function changePassword(currentPassword, newPassword) {
  await http.put('/auth/me/password', { currentPassword, newPassword });
  clearSession();
}

// One's own name, phone, email and avatar (PUT /auth/me, A60); the session's name and avatar follow, so
// the top bar shows them at once.
export async function updateMe(version, request) {
  const { data } = await http.put('/auth/me', request, { headers: ifMatch(version) });
  const session = getSession();
  if (session) setSession({ ...session, user: { ...session.user, displayName: data.displayName, avatarSeed: data.avatarSeed } });
  return data;
}

// Ends the refresh token on the API (best effort) and forgets the session here.
export async function logout() {
  const session = getSession();
  try {
    if (session) await http.post('/auth/logout', { refreshToken: session.refreshToken });
  } catch {
    // Already invalid: forgetting it here is enough.
  }
  clearSession();
}
