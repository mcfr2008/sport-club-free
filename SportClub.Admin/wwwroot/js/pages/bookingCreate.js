import { customerPicker } from '../components/customerPicker.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { requireStaff } from '../services/auth/index.js';
import { createBooking, getAvailability, getBooking, getQuote, rescheduleBooking } from '../services/booking/index.js';
import { errorMessage } from '../services/errors/index.js';
import { setFlash } from '../services/flash.js';
import { t } from '../services/i18n/index.js';
import { dateIn, formatDay, formatMoney, formatTime, today } from '../services/time/index.js';
import { getVenue, getVenueSettings } from '../services/venue/index.js';

// A booking for a customer who phoned or walked in (docs/SPEC.md A26). The start times offered are
// the field's free 30-minute units of the day; the lengths, the runs of free units from the start
// that are at least the venue's shortest booking. The API checks everything again when booking.
const UNIT = 30;
const LONGEST = 6 * 60;

const params = new URLSearchParams(window.location.search);
const $ = (id) => document.getElementById(id);
let venue;
let settings;
let availability = null;
// The booking being moved (?reschedule=), or null for a new booking.
let moving = null;

function fail(message) {
  field($('create-error'), 'message').textContent = message;
  $('create-error').classList.toggle('d-none', !message);
  if (message) $('create-error').scrollIntoView({ block: 'center' });
}

// A booking being moved may overlap its own time: its own units count as free.
const ownUnit = (fieldId, unit) =>
  moving && moving.field.id === fieldId && unit.startAt >= moving.startAt && unit.startAt < moving.endAt;
const fieldUnits = () => {
  const fieldId = $('create-field').value;
  const units = availability?.fields.find((f) => f.fieldId === fieldId)?.units ?? [];
  return units.map((u) => (ownUnit(fieldId, u) ? { ...u, status: 'AVAILABLE' } : u));
};
// The chosen range: { startAt, endAt } in UTC, or null.
function range() {
  const start = $('create-start').value;
  const minutes = Number($('create-duration').value);
  if (!start || !minutes) return null;
  return { startAt: start, endAt: new Date(new Date(start).getTime() + minutes * 60000).toISOString() };
}

async function loadDay() {
  availability = await getAvailability(venue.id, $('create-date').value);
  const select = $('create-field');
  const keep = select.value || params.get('fieldId');
  select.replaceChildren(...availability.fields.map((f) => new Option(`${f.code} · ${f.name}`, f.fieldId)));
  if (availability.fields.some((f) => f.fieldId === keep)) select.value = keep;
  fillStarts();
}

function fillStarts() {
  const units = fieldUnits();
  const select = $('create-start');
  const keep = select.value;
  const wanted = params.get('start');
  select.replaceChildren(
    ...units.filter((u) => u.status === 'AVAILABLE').map((u) => new Option(`${formatTime(u.startAt, venue.timeZone)} · ${formatMoney(u.pricePerHour)}/${t('create.hour')}`, u.startAt)),
  );
  const match = [...select.options].find((o) => o.value === keep) ?? [...select.options].find((o) => formatTime(o.value, venue.timeZone) === wanted);
  if (match) select.value = match.value;
  params.delete('start');
  $('create-start-hint').textContent = select.options.length === 0 ? t('create.noFree') : '';
  fillDurations();
}

function fillDurations() {
  const units = fieldUnits();
  const start = units.findIndex((u) => u.startAt === $('create-start').value);
  const select = $('create-duration');
  const keep = select.value;
  select.replaceChildren();
  if (start >= 0) {
    let free = 0;
    while (start + free < units.length && units[start + free].status === 'AVAILABLE' && (free + 1) * UNIT <= LONGEST) free++;
    for (let minutes = settings.minBookingMinutes; minutes <= free * UNIT; minutes += UNIT) {
      select.add(new Option(t('create.minutes', { hours: formatMoney(minutes / 60) }), String(minutes)));
    }
  }
  if ([...select.options].some((o) => o.value === keep)) select.value = keep;
  quote();
}

// The price of the chosen range. The API recalculates it when the booking is submitted.
let quoting;
async function quote() {
  quoting?.abort();
  const chosen = range();
  const lines = $('create-lines');
  $('create-totals').hidden = true;
  $('create-price-empty').hidden = false;
  lines.replaceChildren();
  summarize();
  if (!chosen) return;
  quoting = new AbortController();
  try {
    const q = await getQuote($('create-field').value, chosen.startAt, chosen.endAt, { signal: quoting.signal });
    lines.replaceChildren(
      ...q.lines.map((line) => {
        const tr = fromTemplate('tpl-quote-line');
        setText(tr, 'description', line.description);
        setText(tr, 'amount', formatMoney(line.amount));
        return tr;
      }),
    );
    const totals = $('create-totals');
    setText(totals, 'total', formatMoney(q.totalAmount));
    setText(totals, 'required', formatMoney(q.totalAmount));
    totals.hidden = false;
    $('create-price-empty').hidden = true;
    fail('');
  } catch (error) {
    if (error?.name !== 'CanceledError') fail(await errorMessage(error));
  }
}

function summarize() {
  const chosen = range();
  const fieldName = $('create-field').selectedOptions[0]?.textContent.split(' · ')[0] ?? '';
  if (moving) {
    $('create-summary').textContent = chosen
      ? t('reschedule.summary', { field: fieldName, start: formatTime(chosen.startAt, venue.timeZone), end: formatTime(chosen.endAt, venue.timeZone) })
      : '';
    return;
  }
  $('create-summary').textContent = chosen
    ? t('create.summary', { field: fieldName, start: formatTime(chosen.startAt, venue.timeZone), end: formatTime(chosen.endAt, venue.timeZone) })
    : '';
}

// The customer changes the price (membership, new customer, loyalty card): quoted again.
const customer = customerPicker({ fail, onPick: () => quote() });
for (const radio of document.querySelectorAll('input[name="customer-who"]')) radio.addEventListener('change', () => quote());

// ---- booking
$('create-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  fail('');
  const chosen = range();
  if (!chosen) return fail(t('create.pickTime'));
  if (moving) return move(chosen);
  const missing = customer.missing();
  if (missing) return fail(missing);

  const submit = $('create-submit');
  submit.disabled = true;
  try {
    const customerId = await customer.id();
    const booking = await createBooking({
      fieldId: $('create-field').value, startAt: chosen.startAt, endAt: chosen.endAt, customerId,
      note: $('create-note').value.trim() || null,
    });
    window.location.assign(`/Bookings/Details/${encodeURIComponent(booking.id)}?created=1`);
  } catch (error) {
    fail(await errorMessage(error));
    await customer.recover();
    submit.disabled = false;
  }
});

async function move(chosen) {
  const submit = $('create-submit');
  submit.disabled = true;
  try {
    const moved = await rescheduleBooking(moving.id, moving.version, $('create-field').value, chosen.startAt, chosen.endAt);
    setFlash({ rescheduled: moving.bookingNo, refund: moved.refundAmount, outstanding: moved.outstandingAmount });
    window.location.assign(`/Bookings/Details/${encodeURIComponent(moved.booking.id)}`);
  } catch (error) {
    fail(await errorMessage(error));
    submit.disabled = false;
  }
}

$('create-date').addEventListener('change', () => loadDay().catch(async (error) => fail(await errorMessage(error))));
$('create-field').addEventListener('change', fillStarts);
$('create-start').addEventListener('change', fillDurations);
$('create-duration').addEventListener('change', quote);
async function start() {
  if (!requireStaff()) return;
  venue = await getVenue();
  settings = await getVenueSettings(venue.id);
  const rescheduleId = params.get('reschedule');
  if (rescheduleId) {
    moving = await getBooking(rescheduleId);
    for (const element of document.querySelectorAll('[data-new-only]')) element.classList.add('d-none');
    $('create-heading').textContent = $('create-heading').dataset.rescheduleTitle;
    $('create-from').textContent = t('reschedule.from', {
      no: moving.bookingNo, customer: moving.customer.displayName, field: moving.field.code,
      when: `${formatDay(moving.startAt, venue.timeZone)} ${formatTime(moving.startAt, venue.timeZone)}–${formatTime(moving.endAt, venue.timeZone)}`,
    });
    $('create-submit').querySelector('span').textContent = $('create-submit').dataset.rescheduleLabel;
    params.set('date', dateIn(moving.startAt, venue.timeZone));
    params.set('fieldId', moving.field.id);
    params.set('start', formatTime(moving.startAt, venue.timeZone));
  }
  const date = params.get('date');
  $('create-date').value = /^\d{4}-\d{2}-\d{2}$/.test(date ?? '') ? date : today(venue.timeZone);
  $('create-date').min = today(venue.timeZone);
  await loadDay();
}

start().catch(async (error) => fail(await errorMessage(error)));
