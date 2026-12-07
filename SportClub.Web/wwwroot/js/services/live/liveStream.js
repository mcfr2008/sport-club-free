import { API_ROOT } from '../http.js';

const RETRY_MS = 30000;

// Live scores pushed by the API as server-sent events (docs/API.md §8.9): "match" (one match),
// "live" (every match being played), then "end" when a match is over and the stream closes.
// The browser reconnects by itself after a drop and gets the latest at once.
// onState: 'open', 'reconnecting' or 'ended'. Returns a function that closes the stream.
export function openStream(path, { onMatch, onLive, onState } = {}) {
  let source;
  let retry;

  function connect() {
    source = new EventSource(`${API_ROOT}${path}`);
    if (onMatch) source.addEventListener('match', (e) => onMatch(JSON.parse(e.data)));
    if (onLive) source.addEventListener('live', (e) => onLive(JSON.parse(e.data)));
    source.addEventListener('end', () => {
      source.close();
      onState?.('ended');
    });
    source.addEventListener('open', () => onState?.('open'));
    source.addEventListener('error', () => {
      onState?.('reconnecting');
      // The browser gives up on an answer that isn't a stream, as when the API is full (429).
      if (source.readyState === EventSource.CLOSED) retry = setTimeout(connect, RETRY_MS);
    });
  }

  connect();
  return () => {
    clearTimeout(retry);
    source.close();
  };
}

export const streamMatch = (id, handlers) => openStream(`/public/matches/${encodeURIComponent(id)}/stream`, handlers);
export const streamLive = (venueId, handlers) =>
  openStream(`/public/matches/live/stream${venueId ? `?venueId=${encodeURIComponent(venueId)}` : ''}`, handlers);
