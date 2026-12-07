import { http } from '../http.js';

// Every slot of the venue overlapping [from, to) (UTC, at most 31 days): { items: [{ slotId, fieldId, fieldCode, startAt,
// endAt, usageType, status, title, color (BOOKING, MATCH, EVENT_BLOCK, MAINTENANCE), ref: { type, id } }] }.
export async function getCalendar(venueId, from, to) {
  const { data } = await http.get('/calendar', { params: { venueId, from, to } });
  return data;
}
