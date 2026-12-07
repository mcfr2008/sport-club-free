import { http, idempotencyKey, ifMatch } from '../http.js';

export async function createBooking(request) {
  const { data } = await http.post('/bookings', request, { headers: idempotencyKey() });
  return data;
}

export async function cancelBooking(id, version) {
  const { data } = await http.post(`/bookings/${encodeURIComponent(id)}/cancel`, { reason: 'CUSTOMER_REQUEST' }, { headers: ifMatch(version) });
  return data;
}

export async function rescheduleBooking(id, version, fieldId, startAt, endAt) {
  const { data } = await http.post(`/bookings/${encodeURIComponent(id)}/reschedule`, { fieldId, startAt, endAt }, {
    headers: { ...ifMatch(version), ...idempotencyKey() },
  });
  return data;
}
