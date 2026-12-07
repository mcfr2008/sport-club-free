import { http } from '../http.js';

// Where the chosen branch is kept (A65): per browser, as staff at a counter work at one.
const CHOSEN_KEY = 'sportclub.admin.venue';

// GET /venues returns only the caller's assigned venues for staff, and all open venues otherwise.
// App:VenueCode (<meta name="venue-code">)
// locks the back office to one.
let venuesPromise;
export function getVenues() {
  venuesPromise ??= (async () => {
    const code = document.querySelector('meta[name="venue-code"]')?.content ?? '';
    const { data: venues } = await http.get('/venues');
    return code ? venues.filter((v) => v.code === code) : venues;
  })();
  return venuesPromise;
}

function chosenId() {
  try {
    return window.localStorage.getItem(CHOSEN_KEY);
  } catch {
    return null;
  }
}

// The venue to work on: the one chosen in this browser while the caller still works there, else the first.
let venuePromise;
export function getVenue() {
  venuePromise ??= getVenues().then((venues) => venues.find((v) => v.id === chosenId()) ?? venues[0] ?? null);
  return venuePromise;
}

// Work on another venue: every page reads it again (the caller reloads).
export function chooseVenue(id) {
  try {
    window.localStorage.setItem(CHOSEN_KEY, id);
    return true;
  } catch {
    return false;
  }
}

// Every venue with its settings, closed ones too (A68; GET /venues: an owner's page of branches).
export async function getVenueList() {
  const { data } = await http.get('/venues', { params: { includeClosed: true } });
  return data;
}

// The venue's fields in their order: [{ id, code, name, parentFieldId, childFieldIds, ... }].
export async function getFields(venueId) {
  const { data } = await http.get('/fields', { params: { venueId } });
  return data;
}

// The venue's booking settings and public details.
export async function getVenueSettings(id) {
  const { data } = await http.get(`/venues/${encodeURIComponent(id)}`);
  return data;
}
