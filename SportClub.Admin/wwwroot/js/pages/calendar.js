import { openActionModal } from '../components/actionModal.js';
import { dayFromAddress, initDayNav } from '../components/dayNav.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { getSession, isAdmin, requireStaff } from '../services/auth/index.js';
import { createBlock, getCalendar, releaseBlock } from '../services/calendar/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { dayRange, formatDay, formatTime, localToUtc, minutesInto } from '../services/time/index.js';
import { getFields, getVenue } from '../services/venue/index.js';

// One row of the grid is 30 minutes (a booking's unit, A3); the day shows 08:00-24:00 and stretches
// to take in anything earlier.
const UNIT = 30;
const ROW_PX = 28;
const DAY_START = 8 * 60;
const DAY_END = 24 * 60;

const errorBox = document.getElementById('calendar-error');
const BLOCKS = ['MAINTENANCE', 'EVENT_BLOCK'];
// Bookings and blocks share the calendar; each usage type has one colour.
// Tabler's light colours, as the legend: a booking blue, a match the primary, an event purple, upkeep orange.
const COLORS = { BOOKING: 'blue', MATCH: 'primary', EVENT_BLOCK: 'purple', MAINTENANCE: 'orange' };
const colorClass = (item) => COLORS[item.color === 'LEAGUE' || item.color === 'CUP' ? 'MATCH' : item.color] ?? 'secondary';
let venue;
let fields = [];
let date;

function minutes(time) {
  const [h, m] = time.split(':').map(Number);
  return h * 60 + m;
}

// The block the modal describes, in UTC.
function blockRequest(body, dryRun) {
  const value = (id) => body.querySelector(`#${id}`).value;
  return {
    usageType: value('block-type'), title: value('block-title').trim(), dryRun,
    startAt: localToUtc(value('block-start-date'), minutes(value('block-start-time')), venue.timeZone),
    endAt: localToUtc(value('block-end-date'), minutes(value('block-end-time')) || 24 * 60, venue.timeZone),
  };
}

async function closeField() {
  const done = await openActionModal({
    title: t('block.button'), bodyTemplateId: 'tpl-block-body', submitLabel: t('block.submit'), submitClass: 'btn-danger',
    prepare: (body) => {
      const select = body.querySelector('#block-field');
      for (const f of fields) select.add(new Option(`${f.code} · ${f.name}`, f.id));
      body.querySelector('#block-start-date').value = date;
      body.querySelector('#block-end-date').value = date;
      body.querySelector('#block-check').addEventListener('click', async () => {
        const result = body.querySelector('#block-result');
        const list = body.querySelector('#block-conflicts');
        try {
          const { conflicts } = await createBlock(select.value, blockRequest(body, true));
          result.textContent = conflicts.length === 0 ? t('block.noConflicts') : t('block.conflicts', { count: conflicts.length });
          result.className = `small mt-2 mb-1 ${conflicts.length === 0 ? 'text-success' : 'text-danger'}`;
          list.replaceChildren(
            ...conflicts.map((c) => Object.assign(document.createElement('li'), {
              textContent: `${formatDay(c.startAt, venue.timeZone)} ${formatTime(c.startAt, venue.timeZone)}–${formatTime(c.endAt, venue.timeZone)} · ${
                c.bookingNo ? `${c.bookingNo} ${c.customerName ?? ''}` : (c.title ?? c.type)}`,
            })),
          );
        } catch (error) {
          result.textContent = await errorMessage(error);
          result.className = 'small mt-2 mb-1 text-danger';
          list.replaceChildren();
        }
      });
    },
    run: (body) => createBlock(body.querySelector('#block-field').value, blockRequest(body, false)),
  });
  if (done) window.location.reload();
}

async function openAgain(item) {
  const done = await openActionModal({
    title: t('block.release'), bodyTemplateId: 'tpl-release-body', submitLabel: t('block.release'),
    prepare: (body) => {
      field(body, 'text').textContent = t('block.releaseText', {
        title: item.title ?? '', field: item.fieldCode,
        when: `${formatDay(item.startAt, venue.timeZone)} ${formatTime(item.startAt, venue.timeZone)}–${formatTime(item.endAt, venue.timeZone)}`,
      });
    },
    run: () => releaseBlock(item.slotId),
  });
  if (done) window.location.reload();
}

document.getElementById('calendar-block').addEventListener('click', closeField);

// Where an entry leads: a booking's page, a match's console; a block has no page here.
function href(item) {
  if (item.ref?.type === 'BOOKING') return `/Bookings/Details/${encodeURIComponent(item.ref.id)}`;
  if (item.ref?.type === 'MATCH') return `/Matches/Details/${encodeURIComponent(item.ref.id)}`;
  return null;
}

async function start() {
  if (!requireStaff()) return;
  venue = await getVenue();
  const timeZone = venue?.timeZone;
  date = dayFromAddress(timeZone);
  initDayNav(date, timeZone);
  document.getElementById('calendar-date').textContent = formatDay(`${date}T12:00:00Z`, timeZone);

  const { from, to } = dayRange(date, timeZone);
  const [loadedFields, { items }] = await Promise.all([getFields(venue.id), getCalendar(venue.id, from, to)]);
  fields = loadedFields;
  const admin = isAdmin(getSession());
  const active = items.filter((item) => item.status !== 'RELEASED');
  const earliest = Math.min(DAY_START, ...active.map((item) => Math.max(0, minutesInto(date, item.startAt, timeZone))));
  const first = Math.floor(earliest / 60) * 60;
  const rows = (DAY_END - first) / UNIT;
  const grid = document.getElementById('calendar-grid');
  grid.style.setProperty('--cal-rows', String(rows));
  grid.style.setProperty('--cal-row', `${ROW_PX}px`);
  grid.style.setProperty('--cal-columns', String(fields.length));

  const axis = document.getElementById('calendar-axis');
  for (let minute = first; minute < DAY_END; minute += 60) {
    const hour = fromTemplate('tpl-cal-hour');
    hour.textContent = `${String(minute / 60).padStart(2, '0')}:00`;
    hour.style.top = `${((minute - first) / UNIT) * ROW_PX}px`;
    axis.append(hour);
  }

  for (const f of fields) {
    const column = fromTemplate('tpl-cal-column');
    setText(column, 'code', f.code);
    setText(column, 'name', f.name);
    const body = field(column, 'body');
    for (const item of active.filter((i) => i.fieldId === f.id)) {
      const start = Math.max(first, minutesInto(date, item.startAt, timeZone));
      const end = Math.min(DAY_END, minutesInto(date, item.endAt, timeZone));
      if (end <= start) continue;
      const entry = fromTemplate('tpl-cal-item');
      entry.classList.add(`bg-${colorClass(item)}-lt`, 'border', `border-${colorClass(item)}`);
      if (item.status === 'HELD') entry.classList.add('cal-held');
      entry.style.top = `${((start - first) / UNIT) * ROW_PX}px`;
      entry.style.height = `${((end - start) / UNIT) * ROW_PX - 2}px`;
      setText(entry, 'time', `${formatTime(item.startAt, timeZone)}–${formatTime(item.endAt, timeZone)}`);
      setText(entry, 'title', item.title ?? (item.color === 'BOOKING' ? t('calendar.legend.BOOKING') : t('calendar.legend.BLOCK')));
      const target = href(item);
      if (target) entry.href = target;
      else if (admin && BLOCKS.includes(item.usageType)) {
        // An ADMIN opens a block again by clicking it.
        entry.href = '#';
        entry.addEventListener('click', (event) => {
          event.preventDefault();
          openAgain(item);
        });
      } else entry.setAttribute('aria-disabled', 'true');
      entry.title = `${entry.querySelector('[data-field="time"]').textContent} ${entry.querySelector('[data-field="title"]').textContent}`;
      body.append(entry);
    }
    // A click on a free part of the column opens a new booking there, at the half hour clicked.
    body.addEventListener('click', (event) => {
      if (event.target.closest('.cal-item')) return;
      const minute = first + Math.floor(event.offsetY / ROW_PX) * UNIT;
      const start = `${String(Math.floor(minute / 60)).padStart(2, '0')}:${String(minute % 60).padStart(2, '0')}`;
      window.location.assign(`/Bookings/Create?date=${date}&fieldId=${encodeURIComponent(f.id)}&start=${start}`);
    });
    body.title = t('calendar.clickToBook');
    grid.append(column);
  }
}

start().catch(async (error) => {
  field(errorBox, 'message').textContent = await errorMessage(error);
  errorBox.classList.remove('d-none');
});
