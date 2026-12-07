import { http } from '../http.js';

// GET /auth/me: one's own account (name, phone, email, avatar seed) with its version for If-Match.
export async function getMe() {
  const { data } = await http.get('/auth/me');
  return data;
}
