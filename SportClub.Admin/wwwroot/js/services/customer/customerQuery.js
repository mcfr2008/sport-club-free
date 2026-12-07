import { http } from '../http.js';

// Active customers by part of the name or phone (at least 2 characters): [{ id, displayName, phone, username }], at most 20.
export async function searchCustomers(search, { signal } = {}) {
  const { data } = await http.get('/customers', { params: { search }, signal });
  return data;
}
