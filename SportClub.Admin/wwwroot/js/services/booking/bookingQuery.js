import { http } from '../http.js';

// One venue's bookings that start in [from, to) (UTC), every customer's (STAFF): { items: [{ id, bookingNo, status, field,
// customerName, startAt, endAt, totalAmount, paidAmount, version }], totalCount }. Every page is read (the API gives at
// most 100 a page), so a busy day is never cut short.
export async function getBookings({ venueId, from, to, status } = {}) {
  const items = [];
  for (let page = 1; ; page += 1) {
    const { data } = await http.get('/bookings', { params: { venueId, from, to, status, page, pageSize: 100 } });
    items.push(...data.items);
    if (data.items.length === 0 || items.length >= data.totalCount) return { items, totalCount: data.totalCount };
  }
}

// One booking with its customer, price lines and money: BookingResponse.
export async function getBooking(id) {
  const { data } = await http.get(`/bookings/${encodeURIComponent(id)}`);
  return data;
}

// By the number the customer reads out (BK261021-7K3QD); 404 when there is none.
export async function getBookingByNo(bookingNo) {
  const { data } = await http.get(`/bookings/by-no/${encodeURIComponent(bookingNo.trim())}`);
  return data;
}

// Every payment of the booking with its refunds.
export async function getBookingPayments(id) {
  const { data } = await http.get(`/bookings/${encodeURIComponent(id)}/payments`);
  return data;
}

// What cancelling now would give back: { refundPercent, paidAmount, refundAmount, allowed }.
export async function getCancelPreview(id) {
  const { data } = await http.get(`/bookings/${encodeURIComponent(id)}/cancel-preview`);
  return data;
}

// The venue's day in 30-minute units per field: { fields: [{ fieldId, code, name, units: [{ startAt, status, pricePerHour }] }] }.
export async function getAvailability(venueId, date) {
  const { data } = await http.get('/availability', { params: { venueId, date } });
  return data;
}

// What a booking would cost: { available, lines, totalAmount }.
export async function getQuote(fieldId, startAt, endAt, { signal } = {}) {
  const { data } = await http.get(`/fields/${encodeURIComponent(fieldId)}/quote`, {
    params: { startAt, endAt }, signal,
  });
  return data;
}
