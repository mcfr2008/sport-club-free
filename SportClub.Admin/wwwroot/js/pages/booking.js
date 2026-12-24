import { doCancel, doCash, doCheckIn, doCompleteRefund, doNoShow, doUndoNoShow } from '../components/bookingActions.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { getSession, isOwner, requireStaff } from '../services/auth/index.js';
import {
  bookingStatus, canCancel, canCheckIn, canMarkNoShow, canReschedule, canTakeCash, canUndoNoShow, cancelReason, getBooking, getBookingPayments, owed,
} from '../services/booking/index.js';
import { errorMessage } from '../services/errors/index.js';
import { takeFlash } from '../services/flash.js';
import { t } from '../services/i18n/index.js';
import { formatDay, formatMoney, formatTime } from '../services/time/index.js';
import { getVenue } from '../services/venue/index.js';

const bookingId = document.querySelector('main[data-booking-id]').dataset.bookingId;
const errorBox = document.getElementById('booking-error');
const doneBox = document.getElementById('booking-done');
let timeZone;
let booking;

function say(box, message) {
  for (const other of [errorBox, doneBox]) other.classList.add('d-none');
  if (!message) return;
  field(box, 'message').textContent = message;
  box.classList.remove('d-none');
}

const METHOD = { CASH: t('payment.CASH'), Cash: t('payment.CASH') };
const PAYMENT_STATUS = {
  SUCCEEDED: ['green', t('paymentStatus.SUCCEEDED')], REFUNDED: ['secondary', t('paymentStatus.REFUNDED')],
  PARTIALLY_REFUNDED: ['orange', t('paymentStatus.PARTIALLY_REFUNDED')],
};

// A refund recorded but not yet handed over: confirmed by someone other than who asked (or an owner).
function pendingRefund(refund) {
  const row = fromTemplate('tpl-pending-refund');
  setText(row, 'text', t('payment.pendingRefund', { amount: formatMoney(refund.amount) }));
  const mine = refund.requestedByMe && !isOwner(getSession());
  field(row, 'other').hidden = !mine;
  const button = field(row, 'confirm');
  button.hidden = mine;
  button.addEventListener('click', () => run(button, () => doCompleteRefund(booking, refund)));
  return row;
}

function draw(payments) {
  document.getElementById('booking-no').textContent = booking.bookingNo;
  document.title = `${booking.bookingNo} - ${document.title.split(' - ').at(-1)}`;
  const status = bookingStatus(booking.status);
  const badge = document.getElementById('booking-status');
  badge.className = `badge bg-${status.color}-lt`;
  badge.textContent = booking.cancelReason ? `${status.label} · ${cancelReason(booking.cancelReason)}` : status.label;
  document.getElementById('booking-when').textContent =
    `${formatDay(booking.startAt, timeZone)} ${formatTime(booking.startAt, timeZone)}–${formatTime(booking.endAt, timeZone)}`;

  const info = document.getElementById('booking-info');
  setText(info, 'customer', booking.customer.displayName);
  setText(info, 'phone', booking.customer.phone ?? '–');
  setText(info, 'field', `${booking.field.code} · ${booking.field.name}`);
  setText(info, 'checkedIn', booking.checkedInAt ? formatTime(booking.checkedInAt, timeZone) : '–');
  setText(info, 'note', booking.note || '–');

  document.getElementById('booking-lines').replaceChildren(
    ...booking.lines.map((line) => {
      const tr = fromTemplate('tpl-line-row');
      setText(tr, 'description', line.description);
      setText(tr, 'amount', formatMoney(line.amount));
      return tr;
    }),
  );
  const totals = document.getElementById('booking-totals');
  setText(totals, 'total', formatMoney(booking.totalAmount));
  setText(totals, 'paid', formatMoney(booking.paidAmount));
  // A cancelled or lapsed booking owes nothing, whatever was paid back.
  setText(totals, 'owed', formatMoney(['CANCELLED', 'EXPIRED'].includes(booking.status) ? 0 : owed(booking)));

  document.getElementById('booking-payments').replaceChildren(
    ...payments.map((payment) => {
      const tr = fromTemplate('tpl-payment-row');
      setText(tr, 'no', payment.paymentNo);
      setText(tr, 'method', METHOD[payment.method] ?? payment.method);
      const [color, label] = PAYMENT_STATUS[payment.status] ?? ['secondary', payment.status];
      const statusBadge = field(tr, 'status');
      statusBadge.classList.add(`bg-${color}-lt`);
      statusBadge.textContent = label;
      setText(tr, 'paidAt', payment.paidAt ? `${formatDay(payment.paidAt, timeZone)} ${formatTime(payment.paidAt, timeZone)}` : '–');
      setText(tr, 'amount', formatMoney(payment.amount));
      const refunded = payment.refunds.filter((r) => r.status === 'SUCCEEDED').reduce((sum, r) => sum + r.amount, 0);
      setText(tr, 'refunds', refunded > 0 ? t('payment.refunded', { amount: formatMoney(refunded) }) : '');
      field(tr, 'pending').replaceChildren(...payment.refunds.filter((r) => r.status === 'PENDING').map(pendingRefund));
      return tr;
    }),
  );
  document.getElementById('booking-payments-empty').classList.toggle('d-none', payments.length > 0);

  const actions = {
    'check-in': canCheckIn(booking), cash: canTakeCash(booking), reschedule: canReschedule(booking), 'no-show': canMarkNoShow(booking), 'undo-no-show': canUndoNoShow(booking), cancel: canCancel(booking),
  };
  document.querySelector('[data-action="reschedule"]').href = `/Bookings/Create?reschedule=${encodeURIComponent(booking.id)}`;
  for (const [name, allowed] of Object.entries(actions)) document.querySelector(`[data-action="${name}"]`).hidden = !allowed;
}

async function load() {
  const [loaded, payments] = await Promise.all([getBooking(bookingId), getBookingPayments(bookingId)]);
  booking = loaded;
  draw(payments);
}

// (Moving opens the new booking page: a link, not an action here.)
for (const [name, act] of Object.entries({ 'check-in': doCheckIn, cash: doCash, 'no-show': doNoShow, 'undo-no-show': doUndoNoShow, cancel: doCancel })) {
  const button = document.querySelector(`[data-action="${name}"]`);
  button.addEventListener('click', () => run(button, () => act(booking)));
}

// One action from a button: its answer is said and the booking read again.
async function run(button, act) {
  button.disabled = true;
  try {
    const done = await act();
    if (done) {
      say(doneBox, done);
      await load();
    }
  } catch (error) {
    say(errorBox, await errorMessage(error));
  } finally {
    button.disabled = false;
  }
}

async function start() {
  if (!requireStaff()) return;
  timeZone = (await getVenue())?.timeZone;
  await load();
  // Just booked or moved (from the new booking page): say so once.
  const query = new URLSearchParams(window.location.search);
  if (query.has('created')) say(doneBox, doneBox.dataset.created.replace('{no}', booking.bookingNo));
  const moved = takeFlash();
  if (moved?.rescheduled) {
    const values = { from: moved.rescheduled, no: booking.bookingNo };
    say(doneBox, moved.refund > 0
      ? t('reschedule.doneRefund', { ...values, amount: formatMoney(moved.refund) })
      : moved.outstanding > 0
        ? t('reschedule.doneOwing', { ...values, amount: formatMoney(moved.outstanding) })
        : t('reschedule.done', values));
  }
  if (query.size > 0) history.replaceState(null, '', window.location.pathname);
}

start().catch(async (error) => say(errorBox, error?.status === 404 ? t('booking.notFound') : await errorMessage(error)));
