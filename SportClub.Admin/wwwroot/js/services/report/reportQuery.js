import { http } from '../http.js';

// docs/API.md §8.2 (ADMIN). from / to: the venue's local dates, both included; groupBy: day or field.
// Revenue (at most 366 days): { rows: [{ key, label, payments, gross, refunds, net }], total }.
export async function getRevenue(venueId, from, to, groupBy) {
  const { data } = await http.get('/reports/revenue', { params: { venueId, from, to, groupBy } });
  return data;
}

// Use of the fields (at most 92 days): { rows: [{ key, label, openMinutes, bookedMinutes, blockedMinutes, rate }], total }.
export async function getUtilization(venueId, from, to, groupBy) {
  const { data } = await http.get('/reports/utilization', { params: { venueId, from, to, groupBy } });
  return data;
}

// OWNER (A71): every branch side by side, at most 92 days: { from, to, previousFrom, previousTo, rows: [{ venueId, code, name,
// isClosed, reportsOff, net, previousNet, change, bookings, cancelled, openMinutes, bookedMinutes, rate }], total }.
export async function getBranches(from, to) {
  const { data } = await http.get('/reports/branches', { params: { from, to } });
  return data;
}
