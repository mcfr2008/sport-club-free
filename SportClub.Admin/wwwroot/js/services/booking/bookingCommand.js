import { http, idempotencyKey, ifMatch } from '../http.js';

// Check-in at the counter: the booking's own code (as its QR carries), then POST /check-ins.
// Answers { bookingId, bookingNo, status, outstandingAmount }.
export async function checkIn(id) {
  const { data: qr } = await http.get(`/bookings/${encodeURIComponent(id)}/check-in-qr`);
  const { data } = await http.post('/check-ins', { checkInCode: qr.checkInCode });
  return data;
}

// Cash at the counter, up to what is still owed.
export async function receiveCash(id, amount, note) {
  const { data } = await http.post(`/bookings/${encodeURIComponent(id)}/payments/cash`, { amount, note: note || null }, { headers: idempotencyKey() });
  return data;
}

// The cash of a pending refund has been handed to the customer.
export async function completeRefund(id, version) {
  const { data } = await http.post(`/refunds/${encodeURIComponent(id)}/complete`, null, { headers: ifMatch(version) });
  return data;
}

// Recorded by mistake: the booking is CONFIRMED again.
export async function undoNoShow(id, version) {
  const { data } = await http.post(`/bookings/${encodeURIComponent(id)}/undo-no-show`, null, { headers: ifMatch(version) });
  return data;
}

export async function markNoShow(id, version) {
  const { data } = await http.post(`/bookings/${encodeURIComponent(id)}/no-show`, null, { headers: ifMatch(version) });
  return data;
}

// Moves a CONFIRMED booking to another field or time (docs/API.md §5): a new booking takes the
// money; answers { booking (the new one), refundAmount, outstandingAmount }.
export async function rescheduleBooking(id, version, fieldId, startAt, endAt) {
  const { data } = await http.post(`/bookings/${encodeURIComponent(id)}/reschedule`, { fieldId, startAt, endAt }, {
    headers: { ...ifMatch(version), ...idempotencyKey() },
  });
  return data;
}

// reason: CUSTOMER_REQUEST, WEATHER, FIELD_UNAVAILABLE or ADMIN (the last three refund in full).
export async function cancelBooking(id, version, reason, note) {
  const { data } = await http.post(`/bookings/${encodeURIComponent(id)}/cancel`, { reason, note: note || null }, { headers: ifMatch(version) });
  return data;
}

// A booking for a customer (staff: customerId); PAY_AT_VENUE is CONFIRMED at once.
export async function createBooking(request) {
  const { data } = await http.post('/bookings', request, { headers: idempotencyKey() });
  return data;
}
