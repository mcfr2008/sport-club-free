import { doCash, doCheckIn, doNoShow } from '../components/bookingActions.js';
import { dayFromAddress, initDayNav } from '../components/dayNav.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { requireStaff } from '../services/auth/index.js';
import { bookingStatus, canCheckIn, canMarkNoShow, canTakeCash, getBookingByNo, getBookings, owed } from '../services/booking/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { dayRange, formatDay, formatMoney, formatTime } from '../services/time/index.js';
import { getVenue } from '../services/venue/index.js';

const errorBox = document.getElementById('today-error');
const doneBox = document.getElementById('today-done');

function say(box, message) {
  for (const other of [errorBox, doneBox]) other.classList.add('d-none');
  if (!message) return;
  field(box, 'message').textContent = message;
  box.classList.remove('d-none');
}

// Cancelled bookings are not the counter's business.
const shown = (b) => b.status !== 'EXPIRED';

let venueId;
let timeZone;
let date;

function row(booking) {
  const tr = fromTemplate('tpl-booking-row');
  setText(tr, 'time', `${formatTime(booking.startAt, timeZone)}–${formatTime(booking.endAt, timeZone)}`);
  setText(tr, 'field', booking.field.code);
  const link = field(tr, 'link');
  link.textContent = booking.customerName;
  link.href = `/Bookings/Details/${encodeURIComponent(booking.id)}`;
  setText(tr, 'no', booking.bookingNo);
  const status = bookingStatus(booking.status);
  const badge = field(tr, 'status');
  badge.textContent = status.label;
  badge.classList.add(`bg-${status.color}-lt`);
  setText(tr, 'paid', `${formatMoney(booking.paidAmount)} / ${formatMoney(booking.totalAmount)}`);
  const due = owed(booking);
  setText(tr, 'owed', due > 0 && booking.status !== 'CANCELLED' && booking.status !== 'NO_SHOW' ? t('booking.owed', { amount: formatMoney(due) }) : '');
  if (booking.status === 'CANCELLED' || booking.status === 'NO_SHOW') tr.classList.add('text-secondary');

  const actions = { 'check-in': [canCheckIn(booking), doCheckIn], cash: [canTakeCash(booking), doCash], 'no-show': [canMarkNoShow(booking), doNoShow] };
  for (const [name, [allowed, act]] of Object.entries(actions)) {
    const button = tr.querySelector(`[data-action="${name}"]`);
    button.hidden = !allowed;
    button.addEventListener('click', async () => {
      button.disabled = true;
      try {
        const done = await act(booking);
        if (done) {
          say(doneBox, done);
          await load();
        }
      } catch (error) {
        say(errorBox, await errorMessage(error));
      } finally {
        button.disabled = false;
      }
    });
  }
  return tr;
}

async function load() {
  const { from, to } = dayRange(date, timeZone);
  const { items } = await getBookings({ venueId, from, to });
  const bookings = items.filter(shown).sort((a, b) => a.startAt.localeCompare(b.startAt) || a.field.code.localeCompare(b.field.code));
  document.getElementById('today-rows').replaceChildren(...bookings.map(row));
  document.getElementById('today-empty').classList.toggle('d-none', bookings.length > 0);
  const live = bookings.filter((b) => b.status !== 'CANCELLED' && b.status !== 'NO_SHOW');
  const due = live.reduce((sum, b) => sum + owed(b), 0);
  document.getElementById('today-summary').textContent = t('today.summary', {
    count: live.length, checkedIn: live.filter((b) => b.status === 'COMPLETED').length, owed: formatMoney(due),
  });
}

// A booking number read out at the counter opens that booking.
document.getElementById('today-search').addEventListener('submit', async (event) => {
  event.preventDefault();
  const number = document.getElementById('today-search-input').value.trim();
  if (!number) return;
  try {
    const booking = await getBookingByNo(number);
    window.location.assign(`/Bookings/Details/${encodeURIComponent(booking.id)}`);
  } catch (error) {
    say(errorBox, error?.status === 404 ? t('today.notFound', { no: number }) : await errorMessage(error));
  }
});

async function start() {
  if (!requireStaff()) return;
  const venue = await getVenue();
  venueId = venue?.id;
  timeZone = venue?.timeZone;
  date = dayFromAddress(timeZone);
  initDayNav(date, timeZone);
  document.getElementById('today-new').href = `/Bookings/Create?date=${date}`;
  document.getElementById('today-date').textContent = formatDay(`${date}T12:00:00Z`, timeZone);
  await load();
}

start().catch(async (error) => {
  say(errorBox, await errorMessage(error));
  document.getElementById('today-rows').replaceChildren();
});
