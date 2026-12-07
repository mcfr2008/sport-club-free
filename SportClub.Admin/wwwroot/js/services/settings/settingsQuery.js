import { http } from '../http.js';

// docs/API.md §3 (ADMIN). Every field, closed ones too: [{ id, parentFieldId, code, name, fieldType, surface, isIndoor, sortOrder, isActive, openingHours, version }].
export async function getAllFields(venueId) {
  const { data } = await http.get('/fields', { params: { venueId, includeInactive: true } });
  return data;
}

// A field's price rules in effect or not yet: [{ id, name, dayType, startTime, endTime, pricePerHour, priority, effectiveFrom, effectiveTo, version }].
export async function getPriceRules(fieldId) {
  const { data } = await http.get(`/fields/${encodeURIComponent(fieldId)}/price-rules`);
  return data;
}

// The days priced as HOLIDAY of a year: [{ id, date, name }].
export async function getHolidays(venueId, year) {
  const { data } = await http.get(`/venues/${encodeURIComponent(venueId)}/holidays`, { params: { year } });
  return data;
}

// { lines: [{ minHoursBefore, refundPercent, allowReschedule }], venueVersion }.
export async function getCancellationPolicies(venueId) {
  const { data } = await http.get(`/venues/${encodeURIComponent(venueId)}/cancellation-policies`);
  return data;
}
