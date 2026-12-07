import { t } from '../i18n/index.js';

// Every retained role, in the order the pages list them (the API's names).
export const ROLES = ['OWNER', 'STAFF', 'ADMIN', 'CUSTOMER'];
export const STAFF_ROLES = ['STAFF', 'ADMIN'];

export const roleName = (role) =>
  ({
    OWNER: t('roles.OWNER'), STAFF: t('roles.STAFF'), ADMIN: t('roles.ADMIN'), CUSTOMER: t('roles.CUSTOMER'),
  })[role] ?? role;

// Ten letters and digits, without ones that read alike (0 O 1 l I), to read out to the person.
export function randomPassword() {
  const letters = 'abcdefghijkmnpqrstuvwxyz23456789';
  return [...crypto.getRandomValues(new Uint8Array(10))].map((n) => letters[n % letters.length]).join('');
}
