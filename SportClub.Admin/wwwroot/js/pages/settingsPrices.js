import { openActionModal } from '../components/actionModal.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { getSession, isAdmin, requireStaff } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { weekdayName } from '../services/time/index.js';
import {
  addHoliday, addPriceRule, DAY_TYPES, DAYS_OF, dayTypeName, deactivatePriceRule, deleteHoliday, getAllFields, getHolidays, getPriceRules,
  priceRuns, updatePriceRule, WEEK_ORDER,
} from '../services/settings/index.js';
import { formatDay, formatMoney, today } from '../services/time/index.js';
import { getVenue } from '../services/venue/index.js';

const $ = (id) => document.getElementById(id);
const params = new URLSearchParams(window.location.search);
let venue;
let fields = [];
let rules = [];

function say(message, ok = false) {
  for (const box of [$('settings-error'), $('settings-done')]) box.classList.add('d-none');
  if (!message) return;
  const box = ok ? $('settings-done') : $('settings-error');
  field(box, 'message').textContent = message;
  box.classList.remove('d-none');
}

const day = (date) => formatDay(`${date}T12:00:00Z`, venue.timeZone);
const chosenField = () => fields.find((f) => f.id === $('price-field').value);
// "18:00–22:00", a rule's 00:00–00:00 the whole day.
const span = (rule) => (rule.startTime.slice(0, 5) === '00:00' && rule.endTime.slice(0, 5) === '00:00'
  ? t('settings.wholeDay') : `${rule.startTime.slice(0, 5)}–${rule.endTime.slice(0, 5).replace('00:00', '24:00')}`);

// What the field costs on each kind of day, on the chosen date (rules not yet in effect left out).
function drawRuns() {
  const date = $('price-date').value || today(venue.timeZone);
  $('price-runs-hint').textContent = t('settings.priceTableHint', { date: day(date) });
  $('price-runs').replaceChildren(
    ...DAY_TYPES.map((dayType) => {
      const column = fromTemplate('tpl-day-runs');
      setText(column, 'title', dayTypeName(dayType));
      setText(column, 'days', dayType === 'HOLIDAY' ? t('settings.holidayDays') : WEEK_ORDER.filter((d) => DAYS_OF[dayType].includes(d)).map(weekdayName).join(', '));
      const runs = priceRuns(rules, chosenField().openingHours, dayType, date, DAYS_OF[dayType]);
      field(column, 'runs').replaceChildren(
        ...runs.map((run) => {
          const item = fromTemplate(run.rule ? 'tpl-run' : 'tpl-run-gap');
          setText(item, 'time', `${run.from}–${run.to.replace(/^00:00$/, '24:00')}`);
          if (run.rule) {
            setText(item, 'rule', run.rule.name);
            setText(item, 'price', t('settings.perHour', { price: formatMoney(run.rule.pricePerHour) }));
          }
          return item;
        }),
      );
      if (runs.length === 0) field(column, 'runs').textContent = t('settings.closedAll');
      return column;
    }),
  );
}

async function loadRules() {
  rules = await getPriceRules($('price-field').value);
  const order = (r) => DAY_TYPES.indexOf(r.dayType);
  rules.sort((a, b) => order(a) - order(b) || a.startTime.localeCompare(b.startTime) || b.priority - a.priority);
  $('rule-rows').replaceChildren(
    ...rules.map((rule) => {
      const tr = fromTemplate('tpl-rule-row');
      setText(tr, 'name', rule.name);
      setText(tr, 'dayType', dayTypeName(rule.dayType));
      setText(tr, 'time', span(rule));
      setText(tr, 'price', formatMoney(rule.pricePerHour));
      setText(tr, 'priority', String(rule.priority));
      setText(tr, 'effective', rule.effectiveTo ? `${day(rule.effectiveFrom)} – ${day(rule.effectiveTo)}` : t('settings.since', { date: day(rule.effectiveFrom) }));
      tr.querySelector('[data-action="edit"]').addEventListener('click', () => editRule(rule));
      tr.querySelector('[data-action="close"]').addEventListener('click', () => closeRule(rule));
      return tr;
    }),
  );
  $('rules-empty').classList.toggle('d-none', rules.length > 0);
  drawRuns();
}

async function loadHolidays() {
  const holidays = await getHolidays(venue.id, Number($('holiday-year').value));
  $('holiday-rows').replaceChildren(
    ...holidays.map((holiday) => {
      const item = fromTemplate('tpl-holiday-row');
      setText(item, 'name', holiday.name);
      setText(item, 'date', day(holiday.date));
      const remove = item.querySelector('[data-action="delete"]');
      remove.setAttribute('aria-label', t('settings.deleteHoliday', { name: holiday.name }));
      remove.addEventListener('click', () => run(() => openActionModal({
        title: t('settings.deleteHoliday', { name: holiday.name }), bodyTemplateId: 'tpl-confirm-body', submitLabel: t('settings.delete'), submitClass: 'btn-danger',
        prepare: (body) => setText(body, 'text', t('settings.deleteHolidayText', { date: day(holiday.date) })),
        run: () => deleteHoliday(holiday.id),
      }), t('settings.holidayDeleted', { name: holiday.name }), loadHolidays));
      return item;
    }),
  );
  $('holidays-empty').classList.toggle('d-none', holidays.length > 0);
}

async function run(work, done, reload = loadRules) {
  try {
    const result = await work();
    if (result === null) return;
    say(done, true);
    await reload();
  } catch (error) {
    say(await errorMessage(error));
  }
}

// A new rule (rule null) or a change, which asks why (the audit log keeps it).
function editRule(rule) {
  return run(() => openActionModal({
    title: rule ? t('settings.editRule', { name: rule.name }) : t('settings.newRuleFor', { code: chosenField().code }), bodyTemplateId: 'tpl-rule-body',
    submitLabel: rule ? t('users.save') : t('users.create'),
    prepare: (body) => {
      const set = (id, value) => {
        body.querySelector(`#${id}`).value = value;
      };
      body.querySelector('#rule-day').replaceChildren(...DAY_TYPES.map((d) => new Option(dayTypeName(d), d)));
      set('rule-name', rule?.name ?? '');
      set('rule-day', rule?.dayType ?? 'WEEKDAY');
      set('rule-start', rule?.startTime.slice(0, 5) ?? '16:00');
      set('rule-end', rule?.endTime.slice(0, 5) ?? '00:00');
      set('rule-price', rule?.pricePerHour ?? '');
      set('rule-priority', rule?.priority ?? 0);
      set('rule-from', rule?.effectiveFrom ?? today(venue.timeZone));
      set('rule-to', rule?.effectiveTo ?? '');
      field(body, 'reasonBox').hidden = !rule;
      body.querySelector('#rule-reason').required = Boolean(rule);
    },
    run: (body) => {
      const value = (id) => body.querySelector(`#${id}`).value.trim();
      if (!value('rule-name') || value('rule-price') === '' || !value('rule-from')) throw new Error(t('settings.checkFields'));
      if (rule && !value('rule-reason')) throw new Error(t('settings.reasonRequired'));
      const request = {
        name: value('rule-name'), dayType: value('rule-day'), startTime: value('rule-start'), endTime: value('rule-end'),
        pricePerHour: Number(value('rule-price')), priority: Number(value('rule-priority') || 0),
        effectiveFrom: value('rule-from'), effectiveTo: value('rule-to') || null,
      };
      return rule ? updatePriceRule(rule.id, rule.version, { ...request, reason: value('rule-reason') }) : addPriceRule($('price-field').value, request);
    },
  }), rule ? t('settings.ruleSaved', { name: rule.name }) : t('settings.ruleCreated'));
}

function closeRule(rule) {
  return run(() => openActionModal({
    title: t('settings.closeRule', { name: rule.name }), bodyTemplateId: 'tpl-reason-body', submitLabel: t('users.deactivate'), submitClass: 'btn-danger',
    prepare: (body) => setText(body, 'text', t('settings.closeRuleText')),
    run: (body) => {
      const reason = body.querySelector('#close-reason').value.trim();
      if (!reason) throw new Error(t('settings.reasonRequired'));
      return deactivatePriceRule(rule.id, reason);
    },
  }), t('settings.ruleClosed', { name: rule.name }));
}

$('rule-new').addEventListener('click', () => editRule(null));
$('price-field').addEventListener('change', () => {
  const url = new URL(window.location.href);
  url.searchParams.set('fieldId', $('price-field').value);
  window.history.replaceState(null, '', url);
  loadRules().catch(async (error) => say(await errorMessage(error)));
});
$('price-date').addEventListener('change', drawRuns);
$('holiday-year').addEventListener('change', () => loadHolidays().catch(async (error) => say(await errorMessage(error))));
$('holiday-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  const date = $('holiday-date').value;
  const name = $('holiday-name').value.trim();
  if (!date || !name) return say(t('settings.checkFields'));
  await run(() => addHoliday(venue.id, date, name), t('settings.holidayAdded', { name }), async () => {
    $('holiday-name').value = '';
    $('holiday-year').value = date.slice(0, 4);
    await loadHolidays();
  });
});

async function start() {
  if (!requireStaff() || !isAdmin(getSession())) return;
  venue = await getVenue();
  fields = (await getAllFields(venue.id)).filter((f) => f.isActive);
  $('price-field').replaceChildren(...fields.map((f) => new Option(`${f.code} · ${f.name}`, f.id)));
  if (fields.some((f) => f.id === params.get('fieldId'))) $('price-field').value = params.get('fieldId');
  const now = today(venue.timeZone);
  $('price-date').value = now;
  const year = Number(now.slice(0, 4));
  $('holiday-year').replaceChildren(...[year - 1, year, year + 1].map((y) => new Option(String(y), String(y))));
  $('holiday-year').value = String(year);
  await Promise.all([loadRules(), loadHolidays()]);
}

start().catch(async (error) => say(await errorMessage(error)));
