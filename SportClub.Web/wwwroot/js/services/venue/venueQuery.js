import { http } from '../http.js';

const code = () => document.querySelector('meta[name="venue-code"]')?.content?.trim();
const storedVenue = () => {
  try { return localStorage.getItem('sport-club-venue-id'); } catch { return null; }
};

export async function getVenues() {
  const { data } = await http.get('/venues', { skipAuth: true });
  return data;
}

export async function getVenue() {
  const venues = await getVenues();
  const fixedCode = code();
  if (fixedCode) return venues.find((venue) => venue.code.toLowerCase() === fixedCode.toLowerCase()) ?? null;
  const chosen = storedVenue();
  return venues.find((venue) => venue.id === chosen) ?? venues[0] ?? null;
}

export async function venueById(id) {
  const venues = await getVenues();
  return venues.find((venue) => venue.id === id) ?? null;
}

export function canChooseVenue() {
  return !code();
}

export function chooseVenue(id) {
  try { localStorage.setItem('sport-club-venue-id', id); } catch { }
}
