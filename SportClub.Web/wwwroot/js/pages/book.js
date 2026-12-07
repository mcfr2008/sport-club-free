import { fromTemplate, setText } from '../components/template.js';
import { getSession, loginUrl, requireLogin } from '../services/auth/index.js';
import {
  addDays, canReschedule, createBooking, dateIn, formatMoney, getAvailability, getBooking, getPolicy, getQuote, getReschedulePreview, getVenueSettings,
  rescheduleBooking, today,
} from '../services/booking/index.js';
import { errorMessage } from '../services/errors/index.js';
import { setFlash } from '../services/flash.js';
import { locale, t } from '../services/i18n/index.js';
import { formatDay, formatTime, getVenue, venueById } from '../services/venue/index.js';

// Booking a field (docs/SPEC.md A37). The starts offered are the field's free 30-minute units from
// which the venue's shortest booking fits; the lengths, the runs of free units from the start (at
// most 6 hours). The API checks everything again when booking. The choice is kept in the address,
// so logging in comes back to it. ?reschedule=<id> moves one of the customer's bookings instead (A39).
const UNIT = 30;
const LONGEST = 6 * 60;
const DAYS_SHOWN = 14;

const $ = (id) => document.getElementById(id);
const params = new URLSearchParams(window.location.search);
let venue;
let settings;
let availability = null;
let loading;
// The booking being moved (?reschedule=), or null for a new booking.
let moving = null;

function fail(message) {
  $('book-error').querySelector('[data-field="message"]').textContent = message;
  $('book-error').classList.toggle('d-none', !message);
  if (message) $('book-error').scrollIntoView({ block: 'center' });
}

const checked = (name) => document.querySelector(`input[name="${name}"]:checked`)?.value ?? '';
// The fields that hold the field (its parent, the parent's parent, ...).
function ancestorsOf(fieldId) {
  const parentOf = new Map(availability.fields.map((f) => [f.fieldId, f.parentFieldId]));
  const found = [];
  for (let id = parentOf.get(fieldId); id && !found.includes(id); id = parentOf.get(id)) found.push(id);
  return found;
}
// A booking being moved may overlap its own time: its units count as free on its field and the
// fields inside it, and on a field holding it when nothing else inside that field is taken then
// (a field is taken where any field inside it is: docs/ERD.md §2). The API checks the move again.
function ownUnit(fieldId, unit) {
  if (!moving || new Date(unit.startAt) < new Date(moving.startAt) || new Date(unit.startAt) >= new Date(moving.endAt)) return false;
  const own = moving.field.id;
  if (fieldId === own || ancestorsOf(fieldId).includes(own)) return true;
  const above = ancestorsOf(own);
  if (!above.includes(fieldId)) return false;
  return availability.fields
    .filter((f) => ancestorsOf(f.fieldId).includes(fieldId) && f.fieldId !== own && !above.includes(f.fieldId) && !ancestorsOf(f.fieldId).includes(own))
    .every((f) => f.units.find((u) => u.startAt === unit.startAt)?.status === 'AVAILABLE');
}
const unitsOf = (f) => f.units.map((u) => (ownUnit(f.fieldId, u) ? { ...u, status: 'AVAILABLE' } : u));
const fieldUnits = () => {
  const f = availability?.fields.find((x) => x.fieldId === checked('book-field'));
  return f ? unitsOf(f) : [];
};

// How many free units run on from unit i (counting it), stopping at the longest booking.
function freeRun(units, i) {
  let n = 0;
  while (i + n < units.length && units[i + n].status === 'AVAILABLE' && (n + 1) * UNIT <= LONGEST) n++;
  return n;
}
// The starts that can be booked: free, not begun, with the shortest booking free from there.
function startsOf(units) {
  const now = Date.now();
  return units.map((u, i) => ({ unit: u, i })).filter(({ unit, i }) => new Date(unit.startAt).getTime() > now && freeRun(units, i) * UNIT >= settings.minBookingMinutes);
}

function pill(name, value, label, isChecked) {
  const item = fromTemplate('tpl-pill');
  const input = item.querySelector('input');
  input.name = name;
  input.value = value;
  input.checked = isChecked;
  setText(item, 'label', label);
  return item;
}

// ---- day: the next two weeks as buttons, any other within the venue's horizon by date
function drawDays(chosen) {
  const first = today(venue.timeZone);
  const weekday = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
  const date = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', timeZone: 'UTC' });
  $('book-days').replaceChildren(
    ...Array.from({ length: Math.min(DAYS_SHOWN, settings.maxAdvanceDays + 1) }, (_, n) => {
      const day = addDays(first, n);
      const item = fromTemplate('tpl-day');
      const input = item.querySelector('input');
      input.value = day;
      input.checked = day === chosen;
      const at = new Date(`${day}T12:00:00Z`);
      setText(item, 'weekday', n === 0 ? t('book.today') : weekday.format(at));
      setText(item, 'date', date.format(at));
      input.addEventListener('change', () => chooseDay(day));
      return item;
    }),
  );
  $('book-date').min = first;
  $('book-date').max = addDays(first, settings.maxAdvanceDays);
  $('book-date').value = chosen;
  // The day chosen in view (it may be past the edge of the row on a phone).
  $('book-days').querySelector('input:checked')?.closest('label').scrollIntoView({ inline: 'center', block: 'nearest' });
}

async function chooseDay(day) {
  $('book-date').value = day;
  for (const input of document.querySelectorAll('input[name="book-day"]')) input.checked = input.value === day;
  loading?.abort();
  loading = new AbortController();
  try {
    availability = await getAvailability(venue.id, day, { signal: loading.signal });
  } catch (error) {
    if (error?.name !== 'CanceledError') fail(await errorMessage(error));
    return;
  }
  drawFields();
}

// ---- field: each with its type and how many starts are free that day (none = full, can't be chosen)
function drawFields() {
  const keep = checked('book-field') || params.get('fieldId');
  params.delete('fieldId');
  $('book-fields').replaceChildren(
    ...availability.fields.map((f) => {
      const item = fromTemplate('tpl-field-choice');
      const input = item.querySelector('input');
      const free = startsOf(unitsOf(f)).length;
      input.value = f.fieldId;
      input.disabled = free === 0;
      input.checked = f.fieldId === keep && free > 0;
      setText(item, 'name', `${f.code} · ${f.name}`);
      setText(item, 'meta', `${free > 0 ? t('book.freeStarts', { count: free }) : t('book.full')}`);
      input.addEventListener('change', drawStarts);
      return item;
    }),
  );
  if (!checked('book-field')) {
    const first = $('book-fields').querySelector('input:not(:disabled)');
    if (first) first.checked = true;
  }
  drawStarts();
}

function drawStarts() {
  const units = fieldUnits();
  const starts = startsOf(units);
  const keep = checked('book-start') || params.get('start');
  params.delete('start');
  $('book-starts').replaceChildren(
    ...starts.map(({ unit }) => {
      const time = formatTime(unit.startAt, venue.timeZone);
      const item = pill('book-start', unit.startAt, time, unit.startAt === keep || time === keep);
      item.querySelector('input').addEventListener('change', drawLengths);
      return item;
    }),
  );
  $('book-starts-note').textContent = availability.fields.length === 0 ? t('book.noFields') : starts.length === 0 ? t('book.noStarts') : '';
  drawLengths();
}

function drawLengths() {
  const units = fieldUnits();
  const i = units.findIndex((u) => u.startAt === checked('book-start'));
  const keep = checked('book-length') || params.get('minutes');
  params.delete('minutes');
  const run = i >= 0 ? freeRun(units, i) * UNIT : 0;
  const lengths = [];
  for (let minutes = settings.minBookingMinutes; minutes <= run; minutes += UNIT) lengths.push(minutes);
  $('book-lengths').replaceChildren(
    ...lengths.map((minutes) => {
      const item = pill('book-length', String(minutes), t('book.hours', { hours: formatMoney(minutes / 60) }), String(minutes) === keep);
      item.querySelector('input').addEventListener('change', quote);
      return item;
    }),
  );
  if (lengths.length && !checked('book-length')) $('book-lengths').querySelector('input').checked = true;
  quote();
}

// The chosen range: { fieldId, startAt, endAt, minutes } or null.
function range() {
  const startAt = checked('book-start');
  const minutes = Number(checked('book-length'));
  if (!checked('book-field') || !startAt || !minutes) return null;
  return { fieldId: checked('book-field'), startAt, endAt: new Date(new Date(startAt).getTime() + minutes * 60000).toISOString(), minutes };
}

// The address carries the choice (back from logging in, or shared).
function remember() {
  const chosen = range();
  const query = new URLSearchParams(moving ? { reschedule: moving.id } : {});
  query.set('date', $('book-date').value);
  if (chosen) {
    query.set('fieldId', chosen.fieldId);
    query.set('start', formatTime(chosen.startAt, venue.timeZone));
    query.set('minutes', String(chosen.minutes));
  }
  window.history.replaceState(null, '', `/Book?${query}`);
}

let quoting;
async function quote() {
  quoting?.abort();
  remember();
  const chosen = range();
  $('book-lines').replaceChildren();
  $('book-totals').hidden = true;
  $('book-required').textContent = '';
  $('book-move-money').hidden = true;
  $('book-submit').disabled = !chosen;
  if (!chosen) {
    $('book-chosen').textContent = t('book.chooseFirst');
    return;
  }
  const field = availability.fields.find((f) => f.fieldId === chosen.fieldId);
  $('book-chosen').textContent = t('book.chosen', {
    field: `${field.code} · ${field.name}`, day: new Intl.DateTimeFormat(locale, { weekday: 'long', day: 'numeric', month: 'long', timeZone: venue.timeZone }).format(new Date(chosen.startAt)),
    start: formatTime(chosen.startAt, venue.timeZone), end: formatTime(chosen.endAt, venue.timeZone),
  });
  quoting = new AbortController();
  if (moving) return quoteMove(chosen);
  try {
    const q = await getQuote(chosen.fieldId, chosen.startAt, chosen.endAt, { signal: quoting.signal });
    drawPrice(q);
    $('book-required').textContent = t('book.requiredVenue', { amount: formatMoney(q.totalAmount) });
    fail('');
  } catch (error) {
    if (error?.name !== 'CanceledError') fail(await errorMessage(error));
  }
}

function drawPrice(q) {
  $('book-lines').replaceChildren(
    ...q.lines.map((line) => {
      const tr = fromTemplate('tpl-line');
      setText(tr, 'description', line.description);
      setText(tr, 'amount', formatMoney(line.amount));
      return tr;
    }),
  );
  const totals = $('book-totals');
  setText(totals, 'total', t('book.baht', { amount: formatMoney(q.totalAmount) }));
  totals.hidden = false;
}

const sameTime = (chosen) => chosen.fieldId === moving.field.id
  && new Date(chosen.startAt).getTime() === new Date(moving.startAt).getTime() && new Date(chosen.endAt).getTime() === new Date(moving.endAt).getTime();

// Moving: the new time's price under the current booking terms,
// and where the money already paid goes.
async function quoteMove(chosen) {
  if (sameTime(chosen)) {
    $('book-submit').disabled = true;
    $('book-move-money').textContent = t('book.moveSame');
    $('book-move-money').hidden = false;
    return;
  }
  try {
    const { quote: q, paidAmount } = await getReschedulePreview(moving.id, { fieldId: chosen.fieldId, startAt: chosen.startAt, endAt: chosen.endAt }, { signal: quoting.signal });
    drawPrice(q);
    const values = { paid: formatMoney(paidAmount) };
    $('book-move-money').textContent = !q.available ? t('book.moveTaken')
      : q.shortAmount > 0 ? t('book.moveShort', { ...values, amount: formatMoney(q.shortAmount) })
      : q.refundAmount > 0 ? t('book.moveRefund', { ...values, amount: formatMoney(q.refundAmount) })
        : q.outstandingAmount > 0 ? t('book.moveOwing', { ...values, amount: formatMoney(q.outstandingAmount) })
          : t('book.moveEven', values);
    $('book-move-money').hidden = false;
    $('book-submit').disabled = !q.available || q.shortAmount > 0;
    fail('');
  } catch (error) {
    if (error?.name !== 'CanceledError') fail(await errorMessage(error));
  }
}

async function move(chosen) {
  fail('');
  $('book-submit').disabled = true;
  try {
    const moved = await rescheduleBooking(moving.id, moving.version, chosen.fieldId, chosen.startAt, chosen.endAt);
    setFlash({ moved: moving.bookingNo, refund: moved.refundAmount, outstanding: moved.outstandingAmount });
    window.location.assign(`/Bookings/Details/${encodeURIComponent(moved.booking.id)}`);
  } catch (error) {
    fail(await errorMessage(error));
    $('book-submit').disabled = false;
    if (error?.code === 'SLOT_UNAVAILABLE') await chooseDay($('book-date').value);
  }
}

$('book-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  const chosen = range();
  if (!chosen) return;
  if (moving) return move(chosen);
  if (!getSession()) {
    window.location.assign(loginUrl(window.location.pathname + window.location.search));
    return;
  }
  fail('');
  $('book-submit').disabled = true;
  try {
    const booking = await createBooking({
      fieldId: chosen.fieldId, startAt: chosen.startAt, endAt: chosen.endAt,
    });
    window.location.assign(`/Bookings/Details/${encodeURIComponent(booking.id)}?booked=1`);
  } catch (error) {
    fail(await errorMessage(error));
    $('book-submit').disabled = false;
    // The time may have just gone: show the day as it is now.
    if (error?.code === 'SLOT_UNAVAILABLE') await chooseDay($('book-date').value);
  }
});

$('book-date').addEventListener('change', () => {
  if ($('book-date').value) chooseDay($('book-date').value);
});
function policyText(policy) {
  const lines = [...policy.lines].sort((a, b) => b.minHoursBefore - a.minHoursBefore);
  const full = lines.find((l) => l.refundPercent === 100);
  return full ? t('book.policyFull', { hours: full.minHoursBefore }) : t('book.policyNone');
}

// Moving one of theirs: what it was, and only what a move uses (no online payment).
async function startMove(id) {
  if (!requireLogin()) return false;
  moving = await getBooking(id);
  // A booking of another branch (A65) moves within its own branch: this page works on that one.
  if (moving.field.venueId !== venue.id) {
    venue = (await venueById(moving.field.venueId)) ?? venue;
    settings = await getVenueSettings(venue.id);
  }
  document.title = `${t('book.moveTitle')} - ${document.title.split(' - ').at(-1)}`;
  $('book-heading').textContent = t('book.moveTitle');
  $('book-hint').textContent = t('book.moveHint');
  $('book-from').textContent = t('book.moveFrom', {
    no: moving.bookingNo, field: `${moving.field.code} · ${moving.field.name}`,
    when: `${formatDay(moving.startAt, venue.timeZone)} ${formatTime(moving.startAt, venue.timeZone)}–${formatTime(moving.endAt, venue.timeZone)}`,
  });
  $('book-from').hidden = false;
  $('book-new-only').hidden = true;
  $('book-submit').querySelector('[data-field="label"]').textContent = t('book.moveSubmit');
  $('book-policy').textContent = t('book.moveNote');
  const { allowed } = canReschedule(moving) ? await getReschedulePreview(moving.id) : { allowed: false };
  if (!allowed) {
    fail(t('book.moveNotAllowed'));
    $('book-form').remove();
    $('book-back').hidden = false;
    return false;
  }
  if (!params.has('date')) params.set('date', dateIn(moving.startAt, venue.timeZone));
  if (!params.has('fieldId')) params.set('fieldId', moving.field.id);
  return true;
}

async function start() {
  venue = await getVenue();
  if (!venue) return fail(t('book.noVenue'));
  settings = await getVenueSettings(venue.id);
  if (params.get('reschedule')) {
    if (await startMove(params.get('reschedule'))) await openDay();
    return;
  }
  $('book-login-note').hidden = Boolean(getSession());
  if (!getSession()) $('book-submit').querySelector('[data-field="label"]').textContent = t('book.loginToBook');
  getPolicy(venue.id).then((policy) => {
    $('book-policy').textContent = policyText(policy);
  }).catch(() => {});
  await openDay();
}

// The day in the address when it can be booked, else today.
async function openDay() {
  const first = today(venue.timeZone);
  const wanted = params.get('date');
  const day = /^\d{4}-\d{2}-\d{2}$/.test(wanted ?? '') && wanted >= first && wanted <= addDays(first, settings.maxAdvanceDays) ? wanted : first;
  drawDays(day);
  await chooseDay(day);
}

start().catch(async (error) => fail(await errorMessage(error)));
