import { openCashRegister } from './cashRegister.js';
import { cancelBooking, cancelReason, CANCEL_REASONS, checkIn, completeRefund, getCancelPreview, markNoShow, owed, receiveCash, undoNoShow } from '../services/booking/index.js';
import { t } from '../services/i18n/index.js';
import { formatMoney } from '../services/time/index.js';
import { openActionModal } from './actionModal.js';
import { field } from './template.js';

// What the counter does to a booking, the same from the day's list and from a booking's page. Each
// resolves with a line saying what happened, or null when the staff member closed the modal.

// Check-in asks nothing: it is the customer at the counter. What is still owed is said after.
export async function doCheckIn(booking) {
  const done = await checkIn(booking.id);
  return done.outstandingAmount > 0
    ? t('booking.checkedInOwing', { no: done.bookingNo, amount: formatMoney(done.outstandingAmount) })
    : t('booking.checkedIn', { no: done.bookingNo });
}

// The counter's cash screen (components/cashRegister.js, A58): what is owed, the cash handed over,
// the change, then the receipt.
export async function doCash(booking) {
  const result = await openCashRegister({
    title: t('booking.cashTitle', { no: booking.bookingNo }),
    subtitle: [booking.customerName ?? booking.customer?.displayName, booking.field?.code].filter(Boolean).join(' · '),
    owed: owed(booking),
    receive: (amount, note) => receiveCash(booking.id, amount, note),
  });
  return result === null ? null : t('booking.cashDone', { amount: formatMoney(result.amount), no: booking.bookingNo });
}

export async function doNoShow(booking) {
  const result = await openActionModal({
    title: t('booking.noShowTitle', { no: booking.bookingNo }),
    bodyTemplateId: 'tpl-no-show-body',
    submitLabel: t('booking.noShow'),
    submitClass: 'btn-danger',
    prepare: (body) => {
      field(body, 'text').textContent = t('booking.noShowText');
    },
    run: () => markNoShow(booking.id, booking.version),
  });
  return result === null ? null : t('booking.noShowDone', { no: booking.bookingNo });
}

// A no-show recorded by mistake.
export async function doUndoNoShow(booking) {
  const result = await openActionModal({
    title: t('booking.undoNoShowTitle', { no: booking.bookingNo }),
    bodyTemplateId: 'tpl-no-show-body',
    submitLabel: t('booking.undoNoShow'),
    prepare: (body) => {
      field(body, 'text').textContent = t('booking.undoNoShowText');
    },
    run: () => undoNoShow(booking.id, booking.version),
  });
  return result === null ? null : t('booking.undoNoShowDone', { no: booking.bookingNo });
}

export async function doCompleteRefund(booking, refund) {
  const amount = formatMoney(refund.amount);
  const result = await openActionModal({
    title: t('payment.confirmRefundTitle', { no: booking.bookingNo }),
    bodyTemplateId: 'tpl-no-show-body',
    submitLabel: t('payment.confirmRefund'),
    prepare: (body) => {
      field(body, 'text').textContent = t('payment.confirmRefundText', { amount });
    },
    run: () => completeRefund(refund.id, refund.version),
  });
  return result === null ? null : t('payment.confirmRefundDone', { amount });
}

export async function doCancel(booking) {
  const preview = await getCancelPreview(booking.id);
  const result = await openActionModal({
    title: t('booking.cancelTitle', { no: booking.bookingNo }),
    bodyTemplateId: 'tpl-cancel-body',
    submitLabel: t('booking.cancel'),
    submitClass: 'btn-danger',
    prepare: (body) => {
      field(body, 'refund').textContent = t('booking.cancelRefund', {
        percent: formatMoney(preview.refundPercent), refund: formatMoney(preview.refundAmount), paid: formatMoney(preview.paidAmount),
      });
      const select = body.querySelector('#cancel-reason');
      for (const reason of CANCEL_REASONS) select.add(new Option(cancelReason(reason), reason));
    },
    run: (body) => cancelBooking(booking.id, booking.version, body.querySelector('#cancel-reason').value, body.querySelector('#cancel-note').value.trim()),
  });
  return result === null ? null : t('booking.cancelDone', { no: booking.bookingNo, refund: formatMoney(result.refundAmount) });
}
