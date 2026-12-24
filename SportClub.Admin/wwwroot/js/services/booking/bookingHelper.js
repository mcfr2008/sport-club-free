import { t } from '../i18n/index.js';

// The label and Tabler colour of a booking's status.
const STATUS = {
  CONFIRMED: { label: t('bookingStatus.CONFIRMED'), color: 'blue' },
  COMPLETED: { label: t('bookingStatus.COMPLETED'), color: 'green' },
  CANCELLED: { label: t('bookingStatus.CANCELLED'), color: 'secondary' },
  NO_SHOW: { label: t('bookingStatus.NO_SHOW'), color: 'red' },
};
export const bookingStatus = (status) => STATUS[status] ?? { label: status, color: 'secondary' };

export const owed = (booking) => Math.max(0, booking.totalAmount - booking.paidAmount);

// What the counter can do now (the API decides in the end: these only offer the button).
// Check-in opens 30 minutes before the start and closes at the end (docs/API.md §5).
const CHECK_IN_OPENS_MINUTES = 30;
export const canCheckIn = (booking, now = Date.now()) =>
  booking.status === 'CONFIRMED' && new Date(booking.startAt).getTime() - CHECK_IN_OPENS_MINUTES * 60000 <= now && now < new Date(booking.endAt).getTime();
export const canTakeCash = (booking) => ['CONFIRMED', 'COMPLETED'].includes(booking.status) && owed(booking) > 0;
export const canUndoNoShow = (booking) => booking.status === 'NO_SHOW';
export const canMarkNoShow = (booking, now = Date.now()) => booking.status === 'CONFIRMED' && new Date(booking.startAt).getTime() <= now;
// Staff may move a CONFIRMED booking until it starts (docs/API.md §5).
export const canReschedule = (booking, now = Date.now()) => booking.status === 'CONFIRMED' && new Date(booking.startAt).getTime() > now;
export const canCancel = (booking, now = Date.now()) => booking.status === 'CONFIRMED' && new Date(booking.endAt).getTime() > now;

export const CANCEL_REASONS = ['CUSTOMER_REQUEST', 'WEATHER', 'FIELD_UNAVAILABLE', 'ADMIN'];
export const cancelReason = (reason) =>
  ({
    CUSTOMER_REQUEST: t('cancelReason.CUSTOMER_REQUEST'),
    WEATHER: t('cancelReason.WEATHER'),
    FIELD_UNAVAILABLE: t('cancelReason.FIELD_UNAVAILABLE'),
    ADMIN: t('cancelReason.ADMIN'),
    RESCHEDULED: t('cancelReason.RESCHEDULED'),
  })[reason] ?? reason;
