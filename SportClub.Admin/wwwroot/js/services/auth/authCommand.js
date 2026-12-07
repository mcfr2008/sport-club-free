import { http, ifMatch } from '../http.js';
import { clearSession, getSession, setSession } from './authHelper.js';

// POST /auth/login with a username or phone; keeps the session. Rejects with an ApiError
// (INVALID_CREDENTIALS, ACCOUNT_LOCKED, ...).
export async function login(loginName, password) {
  const { data } = await http.post('/auth/login', { login: loginName, password }, { skipAuth: true });
  setSession(data);
  return data;
}

// One's own password, with the current one; the API signs out every device after it.
export async function changePassword(currentPassword, newPassword) {
  await http.put('/auth/me/password', { currentPassword, newPassword });
  clearSession();
}

// One's own name, phone, email and avatar (PUT /auth/me, A60); the session's name and avatar follow, so
// the sidebar shows them at once.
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
