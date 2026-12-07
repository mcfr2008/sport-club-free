import { fromTemplate, setText } from '../components/template.js';
import { requireLogin } from '../services/auth/index.js';
import { formatMoney, getMyBookings, owed, statusOf } from '../services/booking/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { formatDay, formatTime, getVenue, getVenues } from '../services/venue/index.js';

const $ = (id) => document.getElementById(id);

function row(booking, venues, multiple) {
  const venue = venues.get(booking.field.venueId);
  const item = fromTemplate('tpl-booking-row');
  item.href = `/Bookings/Details/${encodeURIComponent(booking.id)}`;
  setText(item, 'when', `${formatDay(booking.startAt, venue?.timeZone)} ${formatTime(booking.startAt, venue?.timeZone)}–${formatTime(booking.endAt, venue?.timeZone)}`);
  setText(item, 'field', `${multiple && venue ? `${venue.name} · ` : ''}${booking.field.code}`);
  setText(item, 'no', booking.bookingNo);
  const status = statusOf(booking);
  const badge = item.querySelector('[data-field="status"]');
  badge.textContent = status.label;
  badge.classList.add(`bg-${status.color}-lt`);
  const due = owed(booking);
  setText(item, 'money', booking.status === 'CONFIRMED' && due > 0
    ? t('mine.owed', { amount: formatMoney(due) })
    : t('mine.total', { amount: formatMoney(booking.totalAmount) }));
  return item;
}

async function start() {
  if (!requireLogin()) return;
  const [venue, { items }, list] = await Promise.all([getVenue(), getMyBookings(), getVenues()]);
  const venues = new Map(list.map((item) => [item.id, item]));
  const multiple = new Set(items.map((booking) => booking.field.venueId)).size > 1;
  const now = Date.now();
  const upcoming = items.filter((booking) => booking.status === 'CONFIRMED' && new Date(booking.endAt).getTime() > now)
    .sort((a, b) => a.startAt.localeCompare(b.startAt));
  const past = items.filter((booking) => !upcoming.includes(booking)).sort((a, b) => b.startAt.localeCompare(a.startAt));
  $('upcoming-rows').replaceChildren(...upcoming.map((booking) => row(booking, venues, multiple)));
  $('past-rows').replaceChildren(...past.map((booking) => row(booking, venues, multiple)));
  $('upcoming-empty').classList.toggle('d-none', upcoming.length > 0);
  $('past-empty').classList.toggle('d-none', past.length > 0);
}

start().catch(async (error) => {
  $('bookings-error').textContent = await errorMessage(error);
  $('bookings-error').classList.remove('d-none');
});
