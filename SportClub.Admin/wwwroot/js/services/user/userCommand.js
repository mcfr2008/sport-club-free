import { http, idempotencyKey, ifMatch } from '../http.js';

// A staff member's account: { username, password, displayName, phone, email, roles }.
export async function createUser(request) {
  const { data } = await http.post('/users', request, { headers: idempotencyKey() });
  return data;
}

// Replaces the roles (at least one; an administrator can't take ADMIN from themselves).
export async function setRoles(id, version, roles) {
  const { data } = await http.put(`/users/${encodeURIComponent(id)}/roles`, { roles }, { headers: ifMatch(version) });
  return data;
}

// Where they work (A65): an owner sets the whole list; an admin of a branch, their own venues only.
export async function setVenues(id, version, venueIds) {
  const { data } = await http.put(`/users/${encodeURIComponent(id)}/venues`, { venueIds }, { headers: ifMatch(version) });
  return data;
}

// A new password for someone who forgot theirs: their lockout ends and every device is signed out.
export async function setPassword(id, version, newPassword) {
  const { data } = await http.put(`/users/${encodeURIComponent(id)}/password`, { newPassword }, { headers: ifMatch(version) });
  return data;
}

// Opens a closed account again.
export async function activateUser(id) {
  const { data } = await http.post(`/users/${encodeURIComponent(id)}/activate`);
  return data;
}

// Closes the account: no more logins, its refresh tokens end.
export async function deactivateUser(id) {
  await http.delete(`/users/${encodeURIComponent(id)}`);
  return true;
}
