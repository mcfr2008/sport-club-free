import { http, idempotencyKey, ifMatch } from '../http.js';

// { name, address, phone, minBookingMinutes, maxAdvanceDays, customerPayAtVenueLimit, brandColor }.
// A new branch (A65, an owner): { code, name, timeZone }; the rest is set on the settings pages.
export async function createVenue(request) {
  const { data } = await http.post('/venues', request);
  return data;
}

// Close a branch or open it again (A68, an owner): the venue back.
export async function setVenueOpen(venue, open) {
  const action = open ? 'activate' : 'deactivate';
  const { data } = await http.post(`/venues/${encodeURIComponent(venue.id)}/${action}`, null, { headers: ifMatch(venue.version) });
  return data;
}

export async function updateVenue(id, version, request) {
  const { data } = await http.put(`/venues/${encodeURIComponent(id)}`, request, { headers: ifMatch(version) });
  return data;
}

// The public web's logo (A52), or with kind 'admin-logo' the back office's (A54): a PNG, JPEG or
// WebP of at most 1 MB (the API reads the type from the file).
export async function uploadVenueLogo(venue, file, kind = 'logo') {
  const form = new FormData();
  form.append('file', file);
  const { data } = await http.put(`/venues/${encodeURIComponent(venue.id)}/${kind}`, form, { headers: ifMatch(venue.version) });
  return data;
}

export async function removeVenueLogo(venue, kind = 'logo') {
  const { data } = await http.delete(`/venues/${encodeURIComponent(venue.id)}/${kind}`, { headers: ifMatch(venue.version) });
  return data;
}

// The whole set of lines; If-Match is the venue's version (the policy is part of the venue).
export async function setCancellationPolicies(venueId, venueVersion, lines) {
  const { data } = await http.put(`/venues/${encodeURIComponent(venueId)}/cancellation-policies`, { lines }, { headers: ifMatch(venueVersion) });
  return data;
}

// { venueId, parentFieldId, code, name, fieldType, surface, isIndoor, sortOrder }.
export async function createField(request) {
  const { data } = await http.post('/fields', request, { headers: idempotencyKey() });
  return data;
}

export async function updateField(id, version, request) {
  const { data } = await http.put(`/fields/${encodeURIComponent(id)}`, request, { headers: ifMatch(version) });
  return data;
}

// Refused while the field has bookings ahead (FIELD_HAS_FUTURE_BOOKINGS).
export async function deactivateField(id) {
  await http.delete(`/fields/${encodeURIComponent(id)}`);
  return true;
}

// All seven days: [{ dayOfWeek, openTime, closeTime, isClosed }] (a close of 00:00 is midnight).
export async function setOpeningHours(id, version, days) {
  const { data } = await http.put(`/fields/${encodeURIComponent(id)}/opening-hours`, { days }, { headers: ifMatch(version) });
  return data;
}

// { name, dayType, startTime, endTime, pricePerHour, priority, effectiveFrom, effectiveTo }.
export async function addPriceRule(fieldId, request) {
  const { data } = await http.post(`/fields/${encodeURIComponent(fieldId)}/price-rules`, request, { headers: idempotencyKey() });
  return data;
}

// The same with a reason, kept in the audit log.
export async function updatePriceRule(id, version, request) {
  const { data } = await http.put(`/price-rules/${encodeURIComponent(id)}`, request, { headers: ifMatch(version) });
  return data;
}

export async function deactivatePriceRule(id, reason) {
  await http.delete(`/price-rules/${encodeURIComponent(id)}`, { params: { reason } });
  return true;
}

export async function addHoliday(venueId, date, name) {
  const { data } = await http.post(`/venues/${encodeURIComponent(venueId)}/holidays`, { date, name });
  return data;
}

export async function deleteHoliday(id) {
  await http.delete(`/holidays/${encodeURIComponent(id)}`);
  return true;
}
