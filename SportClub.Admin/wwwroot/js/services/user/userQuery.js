import { http } from '../http.js';

// ADMIN (docs/API.md §2 "Users"): { items: [{ id, username, displayName, phone, isActive, roles, lastLoginAt }], page, pageSize, totalCount }.
export async function getUsers({ search, role, page = 1, pageSize = 20 } = {}) {
  const { data } = await http.get('/users', { params: { search: search || undefined, role: role || undefined, page, pageSize } });
  return data;
}

// One account with its version (for the If-Match of a change of roles).
export async function getUser(id) {
  const { data } = await http.get(`/users/${encodeURIComponent(id)}`);
  return data;
}
