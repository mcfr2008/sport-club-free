import { http, idempotencyKey } from '../http.js';

// ADMIN: closes a field (and the fields inside it) for a time (docs/API.md §7). dryRun true = only
// what it would hit: { conflicts: [{ type, id, startAt, endAt, bookingNo, customerName, title }], block }.
export async function createBlock(fieldId, request) {
  const { data } = await http.post(`/fields/${encodeURIComponent(fieldId)}/blocks`, request, { headers: request.dryRun ? {} : idempotencyKey() });
  return data;
}

// Opens a closed time again (the slot is kept as history).
export async function releaseBlock(slotId) {
  await http.delete(`/blocks/${encodeURIComponent(slotId)}`);
  return true;
}
