import { http, idempotencyKey, ifMatch } from '../http.js';

// A customer who phoned or walked in: name and phone (PHONE_TAKEN when the phone has an account: search it).
export async function createCustomer(displayName, phone) {
  const { data } = await http.post('/customers', { displayName, phone }, { headers: idempotencyKey() });
  return data;
}

// A password for a customer's account (A37), to sign in on the web; their devices are signed out.
export async function setCustomerPassword(id, version, newPassword) {
  const { data } = await http.put(`/customers/${encodeURIComponent(id)}/password`, { newPassword }, { headers: ifMatch(version) });
  return data;
}
