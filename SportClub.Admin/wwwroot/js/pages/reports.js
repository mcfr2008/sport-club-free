import { drawRevenueChart } from '../components/revenueChart.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { getSession, isAdmin, requireStaff } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { getRevenue, getUtilization } from '../services/report/index.js';
import { addDays, formatDay, formatMoney, today } from '../services/time/index.js';
import { getVenue } from '../services/venue/index.js';

const $ = (id) => document.getElementById(id);
let venue;

function fail(message) {
  field($('reports-error'), 'message').textContent = message;
  $('reports-error').classList.toggle('d-none', !message);
}

const hours = (minutes) => formatMoney(Math.round((minutes / 60) * 10) / 10);
const percent = (rate) => `${formatMoney(Math.round(rate * 10) / 10)}%`;
// "Thu 22" under a day's column; the tooltip says the whole date.
const shortDay = (date) => new Intl.DateTimeFormat(document.documentElement.lang === 'en' ? 'en-GB' : 'th-TH', { day: 'numeric', month: 'short', timeZone: 'UTC' })
  .format(new Date(`${date}T00:00:00Z`));
async function load() {
  fail('');
  const from = $('reports-from').value;
  const to = $('reports-to').value;
  if (!from || !to) return;
  // Use is limited to a shorter range than money (92 days against 366): a long range still shows
  // the money, and the use card says why it is empty.
  const [revenue, use] = await Promise.allSettled([
    Promise.all([getRevenue(venue.id, from, to, 'day'), getRevenue(venue.id, from, to, 'field')]),
    getUtilization(venue.id, from, to, 'field'),
  ]);
  if (revenue.status === 'rejected') throw revenue.reason;
  const [byDay, byField] = revenue.value;
  const total = $('revenue-total');
  setText(total, 'net', `${formatMoney(byDay.total.net)} ${t('common.baht')}`);
  setText(total, 'gross', formatMoney(byDay.total.gross));
  setText(total, 'refunds', formatMoney(byDay.total.refunds));
  setText(total, 'payments', String(byDay.total.payments));
  drawRevenueChart($('revenue-chart'), byDay.rows.map((row) => ({
    label: shortDay(row.key), value: row.net,
    tip: t('reports.dayTip', { day: formatDay(`${row.key}T12:00:00Z`, venue.timeZone), net: formatMoney(row.net), gross: formatMoney(row.gross), refunds: formatMoney(row.refunds) }),
  })), { format: formatMoney, label: t('reports.netByDay') });
  $('revenue-rows').replaceChildren(
    ...[...byField.rows, { ...byField.total, label: t('reports.total') }].map((row) => {
      const tr = fromTemplate('tpl-revenue-row');
      setText(tr, 'label', row.label);
      setText(tr, 'payments', String(row.payments));
      setText(tr, 'gross', formatMoney(row.gross));
      setText(tr, 'refunds', formatMoney(row.refunds));
      setText(tr, 'net', formatMoney(row.net));
      if (row.key === 'TOTAL') tr.classList.add('fw-bold');
      return tr;
    }),
  );

  if (use.status === 'rejected') {
    $('use-total').textContent = use.reason?.status === 400 ? t('reports.useTooLong') : await errorMessage(use.reason);
    $('use-rows').replaceChildren();
    return;
  }
  const useByField = use.value;
  $('use-total').textContent = t('reports.rateTotal', { rate: percent(useByField.total.rate) });
  $('use-rows').replaceChildren(
    ...[...useByField.rows, { ...useByField.total, label: t('reports.total') }].map((row) => {
      const tr = fromTemplate('tpl-use-row');
      setText(tr, 'label', row.label);
      // The bar's length through the CSSOM (allowed by the CSP, unlike a style attribute).
      const bar = field(tr, 'bar');
      bar.style.width = `${Math.min(100, Math.max(0, row.rate))}%`;
      bar.setAttribute('aria-valuenow', String(row.rate));
      bar.setAttribute('aria-label', percent(row.rate));
      setText(tr, 'open', hours(row.openMinutes));
      setText(tr, 'booked', hours(row.bookedMinutes));
      setText(tr, 'blocked', hours(row.blockedMinutes));
      setText(tr, 'rate', percent(row.rate));
      if (row.key === 'TOTAL') tr.classList.add('fw-bold');
      return tr;
    }),
  );
}

function setRange(from, to) {
  $('reports-from').value = from;
  $('reports-to').value = to;
  load().catch(async (error) => fail(await errorMessage(error)));
}

function presets() {
  const now = today(venue.timeZone);
  const monthStart = `${now.slice(0, 8)}01`;
  const previousStart = `${addDays(monthStart, -1).slice(0, 8)}01`;
  return { 7: [addDays(now, -6), now], month: [monthStart, now], previous: [previousStart, addDays(monthStart, -1)] };
}

for (const button of document.querySelectorAll('[data-preset]')) {
  button.addEventListener('click', () => setRange(...presets()[button.dataset.preset]));
}
for (const input of [$('reports-from'), $('reports-to')]) {
  input.addEventListener('change', () => load().catch(async (error) => fail(await errorMessage(error))));
}

async function start() {
  if (!requireStaff()) return;
  // Staff read that reports are the administrator's (the API refuses them anyway).
  if (!isAdmin(getSession())) return;
  venue = await getVenue();
  setRange(...presets()[7]);
}

start().catch(async (error) => fail(await errorMessage(error)));
