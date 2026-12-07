import { confirmDanger } from '../components/dangerModal.js';
import { fromTemplate, setText } from '../components/template.js';
import { requireLogin } from '../services/auth/index.js';
import {
  canCancel, canReschedule, cancelBooking, formatMoney, getBooking, getCancelPreview, getReschedulePreview, owed, statusOf,
} from '../services/booking/index.js';
import { errorMessage } from '../services/errors/index.js';
import { takeFlash } from '../services/flash.js';
import { t } from '../services/i18n/index.js';
import { formatDay, formatTime, getVenue, venueById } from '../services/venue/index.js';

const $ = (id) => document.getElementById(id);
const id = $('content').dataset.id;
const params = new URLSearchParams(window.location.search);
let venue;
let booking;

function show(boxId, message) {
  $(boxId).textContent = message;
  $(boxId).classList.toggle('d-none', !message);
}
const fail = (message) => show('booking-error', message);

function draw() {
  const tz = venue?.timeZone;
  $('booking-no').textContent = booking.bookingNo;
  document.title = `${booking.bookingNo} - ${document.title.split(' - ').at(-1)}`;
  const status = statusOf(booking);
  $('booking-status').className = `badge bg-${status.color}-lt`;
  $('booking-status').textContent = status.label;
  $('booking-when').textContent = `${booking.field.code} · ${booking.field.name} · ${formatDay(booking.startAt, tz)} ${formatTime(booking.startAt, tz)}–${formatTime(booking.endAt, tz)}`;
  $('booking-lines').replaceChildren(...booking.lines.map((line) => {
    const row = fromTemplate('tpl-line');
    setText(row, 'description', line.description);
    setText(row, 'amount', formatMoney(line.amount));
    return row;
  }));
  setText($('booking-money'), 'total', formatMoney(booking.totalAmount));
  setText($('booking-money'), 'paid', formatMoney(booking.paidAmount));
  setText($('booking-money'), 'owed', formatMoney(['CANCELLED', 'EXPIRED'].includes(booking.status) ? 0 : owed(booking)));
  const confirmed = booking.status === 'CONFIRMED';
  $('venue-card').classList.toggle('d-none', !confirmed);
  $('venue-no').textContent = booking.bookingNo;
  $('venue-owed').textContent = owed(booking) > 0
    ? t('mine.payAtVenue', { amount: formatMoney(owed(booking)) })
    : t('mine.paidInFull');
  $('cancel-card').classList.toggle('d-none', !canCancel(booking));
  drawMove();
}

async function drawMove() {
  const movable = canReschedule(booking);
  $('move-card').classList.toggle('d-none', !movable);
  if (!movable) return;
  $('move-link').href = `/Book?reschedule=${encodeURIComponent(booking.id)}`;
  try {
    const { allowed } = await getReschedulePreview(booking.id);
    $('move-link').hidden = !allowed;
    $('move-text').textContent = allowed ? t('mine.moveText') : t('mine.moveNotAllowed');
  } catch (error) {
    fail(await errorMessage(error));
  }
}

function movedMessage({ moved, refund, outstanding }) {
  const values = { from: moved, no: booking.bookingNo };
  return refund > 0 ? t('mine.movedRefund', { ...values, amount: formatMoney(refund) })
    : outstanding > 0 ? t('mine.movedOwing', { ...values, amount: formatMoney(outstanding) })
      : t('mine.moved', values);
}

async function load() {
  booking = await getBooking(id);
  if (booking.field.venueId !== venue?.id) venue = (await venueById(booking.field.venueId)) ?? venue;
  draw();
}

$('cancel-ask').addEventListener('click', async () => {
  fail('');
  try {
    const preview = await getCancelPreview(id);
    const text = !preview.allowed ? t('mine.cancelNotAllowed')
      : preview.paidAmount > 0 ? t('mine.cancelRefund', {
        refund: formatMoney(preview.refundAmount), paid: formatMoney(preview.paidAmount), percent: formatMoney(preview.refundPercent),
      })
        : t('mine.cancelNoMoney');
    const cancelled = await confirmDanger({
      title: t('mine.cancelTitle'), text, yes: t('mine.cancelYes'), no: t('mine.cancelNo'), allowed: preview.allowed,
      run: () => cancelBooking(id, booking.version),
    });
    if (!cancelled) return;
    await load();
    show('booking-done', t('mine.cancelled'));
  } catch (error) {
    fail(await errorMessage(error));
  }
});

async function start() {
  if (!requireLogin()) return;
  venue = await getVenue();
  await load();
  if (params.has('booked')) show('booking-done', t('mine.booked'));
  const flash = takeFlash();
  if (flash?.moved) show('booking-done', movedMessage(flash));
}

start().catch(async (error) => fail(error?.status === 404 ? t('mine.notFound') : await errorMessage(error)));
