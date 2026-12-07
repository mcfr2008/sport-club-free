import { locale, t } from '../i18n/index.js';

// Times are UTC in the API; a "day" and the times offered are the venue's (as the back office's time helpers).
const DEFAULT_TIME_ZONE = 'Asia/Bangkok';

export function formatMoney(amount) {
  return new Intl.NumberFormat(locale, { minimumFractionDigits: 0, maximumFractionDigits: 2 }).format(amount);
}

// The venue's date of an instant: "2026-10-22".
export function dateIn(iso, timeZone = DEFAULT_TIME_ZONE) {
  return new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date(iso));
}

export const today = (timeZone) => dateIn(new Date().toISOString(), timeZone);

export function addDays(date, days) {
  const [y, m, d] = date.split('-').map(Number);
  return new Date(Date.UTC(y, m - 1, d + days)).toISOString().slice(0, 10);
}

const STATUS = {
  CONFIRMED: { label: t('bookingStatus.CONFIRMED'), color: 'green' },
  COMPLETED: { label: t('bookingStatus.COMPLETED'), color: 'secondary' },
  EXPIRED: { label: t('bookingStatus.EXPIRED'), color: 'secondary' },
  CANCELLED: { label: t('bookingStatus.CANCELLED'), color: 'secondary' },
  NO_SHOW: { label: t('bookingStatus.NO_SHOW'), color: 'red' },
};
export const bookingStatus = (status) => STATUS[status] ?? { label: status, color: 'secondary' };
// A booking's badge: one cancelled to move it reads "moved".
export const statusOf = (booking) =>
  booking.status === 'CANCELLED' && booking.cancelReason === 'RESCHEDULED' ? { label: t('mine.statusMoved'), color: 'secondary' } : bookingStatus(booking.status);

export const owed = (booking) => Math.max(0, booking.totalAmount - booking.paidAmount);
// Moving: confirmed and not begun; the policy decides the rest (getReschedulePreview).
export const canReschedule = (booking, now = Date.now()) => booking.status === 'CONFIRMED' && new Date(booking.startAt).getTime() > now;
export const canCancel = (booking, now = Date.now()) => booking.status === 'CONFIRMED' && new Date(booking.startAt).getTime() > now;
