import { locale } from '../i18n/index.js';

// Times are UTC in the API and shown in the venue's time zone; a "day" is the venue's day.
const DEFAULT_TIME_ZONE = 'Asia/Bangkok';

export function formatTime(iso, timeZone = DEFAULT_TIME_ZONE) {
  return iso ? new Intl.DateTimeFormat(locale, { timeZone, hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }).format(new Date(iso)) : '';
}

export function formatDay(iso, timeZone = DEFAULT_TIME_ZONE) {
  return iso ? new Intl.DateTimeFormat(locale, { timeZone, weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' }).format(new Date(iso)) : '';
}

// "1 Nov 2026" / "1 พ.ย. 2569": a day in a table, where the long form makes it too wide.
export function formatShortDay(iso, timeZone = DEFAULT_TIME_ZONE) {
  return iso ? new Intl.DateTimeFormat(locale, { timeZone, day: 'numeric', month: 'short', year: 'numeric' }).format(new Date(iso)) : '';
}

export function formatMoney(amount) {
  return new Intl.NumberFormat(locale, { minimumFractionDigits: 0, maximumFractionDigits: 2 }).format(amount);
}

export function weekdayName(dayOfWeek) {
  return new Intl.DateTimeFormat(locale, { weekday: 'long', timeZone: 'UTC' })
    .format(new Date(Date.UTC(2026, 0, 4 + dayOfWeek)));
}

// The venue's date of an instant: "2026-10-22".
export function dateIn(iso, timeZone = DEFAULT_TIME_ZONE) {
  return new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date(iso));
}

export const today = (timeZone) => dateIn(new Date().toISOString(), timeZone);

// A date moved by whole days: "2026-10-22" + 1 = "2026-10-23".
export function addDays(date, days) {
  const [y, m, d] = date.split('-').map(Number);
  return new Date(Date.UTC(y, m - 1, d + days)).toISOString().slice(0, 10);
}

// How far the zone is ahead of UTC at an instant, in minutes.
function offsetMinutes(utcMillis, timeZone) {
  const parts = Object.fromEntries(
    new Intl.DateTimeFormat('en-US', { timeZone, hourCycle: 'h23', year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit' })
      .formatToParts(new Date(utcMillis)).map((p) => [p.type, p.value]),
  );
  const asUtc = Date.UTC(+parts.year, +parts.month - 1, +parts.day, +parts.hour, +parts.minute);
  return Math.round((asUtc - utcMillis) / 60000);
}

// The instant (UTC ISO) of a local time of the venue: ("2026-10-22", 0) is midnight there.
export function localToUtc(date, minutes, timeZone = DEFAULT_TIME_ZONE) {
  const [y, m, d] = date.split('-').map(Number);
  const guess = Date.UTC(y, m - 1, d) + minutes * 60000;
  return new Date(guess - offsetMinutes(guess, timeZone) * 60000).toISOString();
}

// The venue's day as [from, to) in UTC, for the API's queries.
export const dayRange = (date, timeZone) => ({ from: localToUtc(date, 0, timeZone), to: localToUtc(addDays(date, 1), 0, timeZone) });

// Minutes after the venue's midnight of `date` at an instant (may be < 0 or > 1440 at the edges).
export function minutesInto(date, iso, timeZone = DEFAULT_TIME_ZONE) {
  return (new Date(iso).getTime() - new Date(localToUtc(date, 0, timeZone)).getTime()) / 60000;
}
