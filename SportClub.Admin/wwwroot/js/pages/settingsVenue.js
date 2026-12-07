import { applyBrand } from '../components/brand.js';
import { field, fromTemplate } from '../components/template.js';
import { getSession, isAdmin, requireStaff } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { fileUrl } from '../services/http.js';
import {
  getCancellationPolicies, removeVenueLogo, setCancellationPolicies, updateVenue, uploadVenueLogo,
} from '../services/settings/index.js';
import { formatMoney } from '../services/time/index.js';
import { getVenue, getVenueSettings } from '../services/venue/index.js';

const $ = (id) => document.getElementById(id);
let venue;

function say(message, ok = false) {
  for (const box of [$('settings-error'), $('settings-done')]) box.classList.add('d-none');
  if (!message) return;
  const box = ok ? $('settings-done') : $('settings-error');
  field(box, 'message').textContent = message;
  box.classList.remove('d-none');
  box.scrollIntoView({ block: 'center' });
}

function fillVenue() {
  $('venue-name').value = venue.name;
  $('venue-address').value = venue.address ?? '';
  $('venue-phone').value = venue.phone ?? '';
  $('venue-advance').value = venue.maxAdvanceDays;
  $('venue-pay-at-venue').value = venue.customerPayAtVenueLimit;
  const select = $('venue-min');
  select.replaceChildren();
  for (let minutes = 30; minutes <= 480; minutes += 30) {
    select.add(new Option(t('create.minutes', { hours: formatMoney(minutes / 60) }), String(minutes)));
  }
  select.value = String(venue.minBookingMinutes);
}

const venueRequest = (changes) => ({
  name: venue.name, address: venue.address, phone: venue.phone, minBookingMinutes: venue.minBookingMinutes,
  maxAdvanceDays: venue.maxAdvanceDays, customerPayAtVenueLimit: venue.customerPayAtVenueLimit,
  brandColor: venue.brandColor, ...changes,
});

$('venue-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  say('');
  if (!$('venue-form').checkValidity()) return say(t('settings.checkFields'));
  try {
    venue = await updateVenue(venue.id, venue.version, venueRequest({
      name: $('venue-name').value.trim(), address: $('venue-address').value.trim() || null,
      phone: $('venue-phone').value.trim() || null, minBookingMinutes: Number($('venue-min').value),
      maxAdvanceDays: Number($('venue-advance').value), customerPayAtVenueLimit: Number($('venue-pay-at-venue').value),
    }));
    fillVenue();
    say(t('settings.venueSaved'), true);
  } catch (error) {
    say(await errorMessage(error));
  }
});

function policyRow(line = { minHoursBefore: 0, refundPercent: 0, allowReschedule: false }) {
  const tr = fromTemplate('tpl-policy-row');
  field(tr, 'hours').value = line.minHoursBefore;
  field(tr, 'percent').value = line.refundPercent;
  field(tr, 'reschedule').checked = line.allowReschedule;
  tr.querySelector('[data-action="remove"]').addEventListener('click', () => {
    tr.remove();
    readPolicy();
  });
  tr.addEventListener('input', readPolicy);
  return tr;
}

const policyLines = () => [...$('policy-rows').querySelectorAll('tr')].map((tr) => ({
  minHoursBefore: Number(field(tr, 'hours').value), refundPercent: Number(field(tr, 'percent').value),
  allowReschedule: field(tr, 'reschedule').checked,
}));

function readPolicy() {
  const lines = policyLines().sort((a, b) => b.minHoursBefore - a.minHoursBefore);
  const parts = lines.map((line) => {
    const values = { hours: line.minHoursBefore, percent: line.refundPercent };
    if (line.minHoursBefore === 0) return line.allowReschedule ? t('settings.policyLineRestMove', values) : t('settings.policyLineRest', values);
    return line.allowReschedule ? t('settings.policyLineMove', values) : t('settings.policyLine', values);
  });
  if (!lines.some((line) => line.minHoursBefore === 0)) parts.push(t('settings.policyNoZero'));
  $('policy-reading').textContent = lines.length ? parts.join(' · ') : t('settings.policyEmpty');
}

$('policy-add').addEventListener('click', () => {
  $('policy-rows').append(policyRow());
  readPolicy();
});

$('policy-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  say('');
  if (!$('policy-form').checkValidity()) return say(t('settings.checkFields'));
  try {
    const lines = policyLines().sort((a, b) => b.minHoursBefore - a.minHoursBefore);
    const saved = await setCancellationPolicies(venue.id, venue.version, lines);
    venue.version = saved.venueVersion;
    $('policy-rows').replaceChildren(...saved.lines.map(policyRow));
    readPolicy();
    say(t('settings.policySaved'), true);
  } catch (error) {
    say(await errorMessage(error));
  }
});

const DEFAULT_COLOR = '#066fd1';

function contrastWithWhite(hex) {
  const [r, g, b] = [1, 3, 5].map((start) => {
    const c = parseInt(hex.slice(start, start + 2), 16) / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  });
  return 1.05 / (0.2126 * r + 0.7152 * g + 0.0722 * b + 0.05);
}

function drawThumb(logoUrl, thumb) {
  const img = thumb.querySelector('img');
  if (logoUrl) img.src = fileUrl(logoUrl);
  else img.removeAttribute('src');
  img.hidden = !logoUrl;
  thumb.querySelector('i').hidden = Boolean(logoUrl);
  thumb.classList.toggle('has-logo', Boolean(logoUrl));
}

function drawColor() {
  const own = $('brand-own-color').checked;
  const color = own ? $('brand-color').value : DEFAULT_COLOR;
  $('brand-color-box').hidden = !own;
  $('brand-color-code').textContent = color.toUpperCase();
  const preview = $('brand-preview');
  preview.style.setProperty('--tblr-primary', color);
  preview.style.setProperty('--tblr-primary-darken', color);
  const ratio = contrastWithWhite(color);
  const tooLight = own && ratio < 4.5;
  $('brand-color-hint').textContent = tooLight ? t('settings.colorTooLight', { ratio: ratio.toFixed(1) }) : t('settings.colorHint');
  $('brand-color-hint').classList.toggle('text-danger', tooLight);
  return !tooLight;
}

function fillBrand() {
  drawThumb(venue.logoUrl, $('brand-thumb'));
  $('brand-logo').value = '';
  $('brand-remove-logo').checked = false;
  $('brand-remove-box').hidden = !venue.logoUrl;
  $('brand-own-color').checked = Boolean(venue.brandColor);
  $('brand-color').value = (venue.brandColor ?? DEFAULT_COLOR).toLowerCase();
  drawColor();
}

$('brand-own-color').addEventListener('change', drawColor);
$('brand-color').addEventListener('input', drawColor);

$('brand-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  say('');
  if (!drawColor()) return say($('brand-color-hint').textContent);
  try {
    const brandColor = $('brand-own-color').checked ? $('brand-color').value.toUpperCase() : null;
    if (brandColor !== venue.brandColor) {
      venue = await updateVenue(venue.id, venue.version, venueRequest({ brandColor }));
    }
    const file = $('brand-logo').files[0];
    if ($('brand-remove-logo').checked && venue.logoUrl) venue = await removeVenueLogo(venue);
    else if (file) venue = await uploadVenueLogo(venue, file);
    fillVenue();
    fillBrand();
    fillAdminLogo();
    say(t('settings.brandSaved'), true);
  } catch (error) {
    fillBrand();
    say(await errorMessage(error));
  }
});

function fillAdminLogo() {
  drawThumb(venue.adminLogoUrl ?? venue.logoUrl, $('admin-logo-thumb'));
  $('admin-logo').value = '';
  $('admin-logo-remove').checked = false;
  $('admin-logo-remove-box').hidden = !venue.adminLogoUrl;
  $('admin-logo-state').textContent = venue.adminLogoUrl ? t('settings.adminLogoOwn')
    : venue.logoUrl ? t('settings.adminLogoVenue') : t('settings.adminLogoNone');
  applyBrand(venue);
}

$('admin-logo-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  say('');
  try {
    const file = $('admin-logo').files[0];
    if ($('admin-logo-remove').checked && venue.adminLogoUrl) venue = await removeVenueLogo(venue, 'admin-logo');
    else if (file) venue = await uploadVenueLogo(venue, file, 'admin-logo');
    else return;
    fillVenue();
    fillBrand();
    fillAdminLogo();
    say(t('settings.adminLogoSaved'), true);
  } catch (error) {
    say(await errorMessage(error));
  }
});

async function start() {
  if (!requireStaff() || !isAdmin(getSession())) return;
  const current = await getVenue();
  if (!current) return;
  venue = await getVenueSettings(current.id);
  fillVenue();
  fillBrand();
  fillAdminLogo();
  const policy = await getCancellationPolicies(venue.id);
  $('policy-rows').replaceChildren(...policy.lines.map(policyRow));
  readPolicy();
}

start().catch(async (error) => say(await errorMessage(error)));
