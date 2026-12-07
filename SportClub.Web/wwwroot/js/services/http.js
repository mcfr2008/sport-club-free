import axios from '../../lib/axios/axios.min.js';
import { clearSession, getSession, loginUrl, setSession } from './auth/authHelper.js';

// The axios instance every service uses (from the ecosystem's Shared.Web/js/services/http.js, as
// the back office has it). The base URL comes from configuration (Api:BaseUrl) through
// <meta name="api-base-url">. The public pages need no login; a customer who logged in (A37) sends
// their access token, and a 401 trades the refresh token for a new pair once and repeats the
// request; when that fails too the login page opens.
const meta = (name) => document.querySelector(`meta[name="${name}"]`)?.content ?? '';

const API_BASE = meta('api-base-url').replace(/\/+$/, '');
export const API_ROOT = `${API_BASE}/api/v1`;

// A file the API serves (an uploaded logo, "/files/..."): its full address, or null.
export const fileUrl = (path) => (path ? `${API_BASE}${path}` : null);

// What every failed request rejects with. `code` is the API's stable error code (docs/API.md §9),
// or NETWORK_ERROR / TIMEOUT when no response arrived.
export function isCancel(error) {
  return axios.isCancel(error);
}

export class ApiError extends Error {
  constructor({ status = 0, code, args = {}, detail = '', fieldErrors = {} }) {
    super(detail || code);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.args = args;
    this.detail = detail;
    this.fieldErrors = fieldErrors;
  }
}

function toApiError(error) {
  const { response } = error;
  if (!response) return new ApiError({ code: error.code === 'ECONNABORTED' ? 'TIMEOUT' : 'NETWORK_ERROR' });
  const data = response.data && typeof response.data === 'object' ? response.data : {};
  return new ApiError({
    status: response.status, code: data.code ?? `HTTP_${response.status}`, args: data.args ?? {}, detail: data.detail ?? '', fieldErrors: data.errors ?? {},
  });
}

export const http = axios.create({ baseURL: API_ROOT, timeout: 15000, headers: { Accept: 'application/json' } });

http.interceptors.request.use((config) => {
  const session = getSession();
  if (session && !config.skipAuth) config.headers.set('Authorization', `Bearer ${session.accessToken}`);
  return config;
});

// One refresh at a time: requests that fail together wait for the same new token (a refresh token
// works once, and a second use would end the whole login).
let refreshing = null;

async function refresh(failedToken) {
  const session = getSession();
  if (!session) throw new Error('No session');
  // Another tab may have refreshed already: its token is the one to use.
  if (session.accessToken !== failedToken) return session;
  refreshing ??= axios
    .post(`${API_ROOT}/auth/refresh`, { refreshToken: session.refreshToken })
    .then(({ data }) => {
      setSession(data);
      return data;
    })
    .finally(() => {
      refreshing = null;
    });
  return refreshing;
}

http.interceptors.response.use(
  (response) => response,
  async (error) => {
    if (axios.isCancel(error)) return Promise.reject(error);
    const { config, response } = error;
    if (response?.status === 401 && !config.skipAuth && !config.retried) {
      try {
        const token = config.headers.get('Authorization')?.replace('Bearer ', '');
        const session = await refresh(token);
        config.retried = true;
        config.headers.set('Authorization', `Bearer ${session.accessToken}`);
        return http(config);
      } catch {
        clearSession();
        window.location.assign(loginUrl());
      }
    }
    return Promise.reject(toApiError(error));
  },
);

// A key for a POST the API may receive twice (docs/API.md: 🔁): the same key on a retry of the same press.
export const idempotencyKey = () => ({ 'Idempotency-Key': crypto.randomUUID() });

// The version an If-Match carries: "3".
export const ifMatch = (version) => ({ 'If-Match': `"${version}"` });
