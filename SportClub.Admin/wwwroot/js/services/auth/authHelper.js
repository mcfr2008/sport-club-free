// The login session (access + refresh token and who it is) lives in localStorage so one login
// covers every tab of the back office. The API's access token lasts 15 minutes; http.js trades the
// refresh token for a new pair when the API answers 401 (rotation: each refresh token works once).
const SESSION_KEY = 'sportclub.admin.session';

export const LOGIN_PATH = '/Account/Login';
export const NO_ACCESS_PATH = '/Account/NoAccess';
export const RETURN_URL_PARAM = 'returnUrl';
// The roles that may use the back office (docs/SPEC.md A25).
const STAFF_ROLES = ['STAFF', 'ADMIN'];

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

export const isStaff = (session) => (session?.user?.roles ?? []).some((role) => STAFF_ROLES.includes(role));
// The owner of every branch (A65).
export const isOwner = (session) => (session?.user?.roles ?? []).includes('OWNER');
export const isAdmin = (session) => (session?.user?.roles ?? []).includes('ADMIN');
export const homeAfterLogin = (session) => (isStaff(session) ? returnUrl() : NO_ACCESS_PATH);

// The login page, coming back to `path` afterwards.
export function loginUrl(path = window.location.pathname + window.location.search) {
  return path && path !== '/' && !path.startsWith(LOGIN_PATH) ? `${LOGIN_PATH}?${RETURN_URL_PARAM}=${encodeURIComponent(path)}` : LOGIN_PATH;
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
  return '/';
}

// For a page with the sidebar: the session, or null after sending the visitor to login or no access.
export function requireStaff() {
  const session = getSession();
  if (!session) {
    window.location.replace(loginUrl());
    return null;
  }
  if (!isStaff(session)) {
    window.location.replace(NO_ACCESS_PATH);
    return null;
  }
  return session;
}
