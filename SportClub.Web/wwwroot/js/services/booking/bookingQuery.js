import { http } from '../http.js';

export async function getVenueSettings(venueId) {
  const { data } = await http.get(`/venues/${encodeURIComponent(venueId)}`, { skipAuth: true });
  return data;
}

export async function getAvailability(venueId, date, { signal } = {}) {
  const { data } = await http.get('/availability', { params: { venueId, date }, signal, skipAuth: true });
  return data;
}

export async function getQuote(fieldId, startAt, endAt, { signal } = {}) {
  const { data } = await http.get(`/fields/${encodeURIComponent(fieldId)}/quote`, {
    params: { startAt, endAt }, signal,
  });
  return data;
}

export async function getPolicy(venueId) {
  const { data } = await http.get(`/venues/${encodeURIComponent(venueId)}/cancellation-policies`, { skipAuth: true });
  return data;
}

async function allPages(path) {
  const items = [];
  for (let page = 1; ; page += 1) {
    const { data } = await http.get(path, { params: { page, pageSize: 100 } });
    items.push(...data.items);
    if (data.items.length === 0 || items.length >= data.totalCount) return items;
  }
}

export async function getMyBookings() {
  return { items: await allPages('/bookings') };
}

export async function getBooking(id) {
  const { data } = await http.get(`/bookings/${encodeURIComponent(id)}`);
  return data;
}

export async function getReschedulePreview(id, range, { signal } = {}) {
  const { data } = await http.get(`/bookings/${encodeURIComponent(id)}/reschedule-preview`, { params: range ?? {}, signal });
  return data;
}

export async function getCancelPreview(id) {
  const { data } = await http.get(`/bookings/${encodeURIComponent(id)}/cancel-preview`);
  return data;
}
