// A customer's login (A37): the session (access + refresh token and who it is) lives in
// localStorage, apart from the back office's. The access token lasts 15 minutes; http.js trades
// the refresh token for a new pair when the API answers 401 (each refresh token works once).
const SESSION_KEY = 'sportclub.web.session';

export const LOGIN_PATH = '/Account/Login';
export const RETURN_URL_PARAM = 'returnUrl';

// localStorage throws in some private modes and when site data is blocked.
export function getSession() {
  try {
    return JSON.parse(window.localStorage.getItem(SESSION_KEY) ?? 'null');
  } catch {
    return null;
  }
}

// The API's login / refresh answer: { accessToken, refreshToken, user: { id, displayName, roles, avatarSeed }, ... }.
export function setSession(answer) {
  try {
    window.localStorage.setItem(SESSION_KEY, JSON.stringify(answer));
    return true;
  } catch {
    return false;
  }
}

export function clearSession() {
  try {
    window.localStorage.removeItem(SESSION_KEY);
  } catch {
    // Nothing stored, nothing to clear.
  }
}

// The login page, coming back to `path` afterwards.
export function loginUrl(path = window.location.pathname + window.location.search) {
  return path && path !== '/' && !path.startsWith('/Account/') ? `${LOGIN_PATH}?${RETURN_URL_PARAM}=${encodeURIComponent(path)}` : LOGIN_PATH;
}

// Where a login goes back to: a path of this site only (never another site from the address).
export function returnUrl() {
  const target = new URLSearchParams(window.location.search).get(RETURN_URL_PARAM) ?? '';
  // Resolved as the browser would: "/\\evil.com" or "/<tab>/evil.com" start with one slash but lead
  // to another site, so only the origin of the result tells.
  try {
    const url = new URL(target, window.location.origin);
    if (target.startsWith('/') && url.origin === window.location.origin) return url.pathname + url.search + url.hash;
  } catch {
    // Not a URL at all: the default below.
  }
  return '/Bookings';
}

// For a page of one's own (my bookings): the session, or null after sending the visitor to log in.
export function requireLogin() {
  const session = getSession();
  if (!session) window.location.replace(loginUrl());
  return session;
}
