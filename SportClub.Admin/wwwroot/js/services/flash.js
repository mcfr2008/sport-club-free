// A message for the next page, once. Not in the URL, where anyone could write one and send the link.
const KEY = 'sportclub.flash';

export function setFlash(value) {
  try {
    sessionStorage.setItem(KEY, JSON.stringify(value));
  } catch {
    // Storage blocked: the page just says nothing.
  }
}

export function takeFlash() {
  try {
    const value = sessionStorage.getItem(KEY);
    sessionStorage.removeItem(KEY);
    return value ? JSON.parse(value) : null;
  } catch {
    return null;
  }
}
