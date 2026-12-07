import { openActionModal } from '../components/actionModal.js';
import { field, fromTemplate, setText } from '../components/template.js';
import { getSession, isAdmin, requireStaff } from '../services/auth/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import {
  createField, deactivateField, FIELD_TYPES, fieldTypeName, getAllFields, hoursSummary, setOpeningHours, surfaceName, surfacesOf,
  updateField, WEEK_ORDER,
} from '../services/settings/index.js';
import { getVenue } from '../services/venue/index.js';
import { weekdayName } from '../services/time/index.js';

const $ = (id) => document.getElementById(id);
let venue;
let fields = [];

function say(message, ok = false) {
  for (const box of [$('settings-error'), $('settings-done')]) box.classList.add('d-none');
  if (!message) return;
  const box = ok ? $('settings-done') : $('settings-error');
  field(box, 'message').textContent = message;
  box.classList.remove('d-none');
}

async function load() {
  fields = await getAllFields(venue.id);
  const code = (id) => fields.find((f) => f.id === id)?.code ?? '';
  $('field-rows').replaceChildren(
    ...fields.map((f) => {
      const tr = fromTemplate('tpl-field-row');
      setText(tr, 'code', f.code);
      setText(tr, 'name', f.name);
      field(tr, 'closed').hidden = f.isActive;
      setText(tr, 'type', fieldTypeName(f.fieldType));
      setText(tr, 'surface', `${surfaceName(f.surface)}${f.isIndoor ? ` · ${t('settings.indoor')}` : ''}`);
      setText(tr, 'parent', [f.parentFieldId ? t('settings.inside', { code: code(f.parentFieldId) }) : '', f.childFieldIds.length ? t('settings.contains', { codes: f.childFieldIds.map(code).join(', ') }) : ''].filter(Boolean).join(' · ') || '–');
      field(tr, 'hours').replaceChildren(
        ...hoursSummary(f.openingHours).map((line) => {
          const div = fromTemplate('tpl-hours-line');
          div.textContent = line;
          return div;
        }),
      );
      if (!f.isActive) {
        tr.classList.add('text-secondary');
        tr.querySelector('.btn-list').remove();
        return tr;
      }
      tr.querySelector('[data-action="edit"]').addEventListener('click', () => editField(f));
      tr.querySelector('[data-action="hours"]').addEventListener('click', () => editHours(f));
      tr.querySelector('[data-action="close"]').addEventListener('click', () => closeField(f));
      return tr;
    }),
  );
}

async function run(work, done) {
  try {
    const result = await work();
    if (result === null) return;
    say(done, true);
    await load();
  } catch (error) {
    say(await errorMessage(error));
  }
}

// The form of a field (new: f is null). A field can't be inside itself or one of its own.
function editField(f) {
  return run(() => openActionModal({
    title: f ? t('settings.editField', { code: f.code }) : t('settings.newField'), bodyTemplateId: 'tpl-field-body',
    submitLabel: f ? t('users.save') : t('users.create'),
    prepare: (body) => {
      const select = (id, values, name) => body.querySelector(`#${id}`).replaceChildren(...values.map((v) => new Option(name(v), v)));
      const types = FIELD_TYPES;
      select('field-type', types, fieldTypeName);
      const inside = (candidate) => {
        for (let p = candidate; p; p = fields.find((x) => x.id === p.parentFieldId)) if (p.id === f?.id) return true;
        return false;
      };
      // The surfaces and the fields it can be inside follow the type's sport (A62): a court has a court's
      // floor, and is inside another court only.
      const follow = () => {
        const type = body.querySelector('#field-type').value;
        const surface = body.querySelector('#field-surface');
        const keptSurface = surface.value;
        select('field-surface', surfacesOf(type), surfaceName);
        if (surfacesOf(type).includes(keptSurface)) surface.value = keptSurface;
        const parent = body.querySelector('#field-parent');
        const keptParent = parent.value;
        const parents = fields.filter((x) => x.isActive && !inside(x));
        parent.replaceChildren(new Option(t('settings.noParent'), ''), ...parents.map((x) => new Option(`${x.code} · ${x.name}`, x.id)));
        parent.value = parents.some((x) => x.id === keptParent) ? keptParent : '';
      };
      body.querySelector('#field-code').value = f?.code ?? '';
      body.querySelector('#field-name').value = f?.name ?? '';
      body.querySelector('#field-type').value = f?.fieldType ?? (types.includes('SEVEN_A_SIDE') ? 'SEVEN_A_SIDE' : types[0]);
      follow();
      body.querySelector('#field-type').addEventListener('change', follow);
      body.querySelector('#field-surface').value = f?.surface ?? surfacesOf(body.querySelector('#field-type').value)[0];
      body.querySelector('#field-parent').value = f?.parentFieldId ?? '';
      body.querySelector('#field-order').value = f?.sortOrder ?? fields.length + 1;
      body.querySelector('#field-indoor').checked = f?.isIndoor ?? false;
    },
    run: (body) => {
      const value = (id) => body.querySelector(`#${id}`).value.trim();
      const request = {
        venueId: venue.id, code: value('field-code'), name: value('field-name'), fieldType: value('field-type'), surface: value('field-surface'),
        parentFieldId: value('field-parent') || null, sortOrder: Number(value('field-order') || 0), isIndoor: body.querySelector('#field-indoor').checked,
      };
      return f ? updateField(f.id, f.version, request) : createField(request);
    },
  }), f ? t('settings.fieldSaved', { code: f.code }) : t('settings.fieldCreated'));
}

// Seven days, Monday first; a close of 00:00 is midnight.
function editHours(f) {
  const byDay = new Map(f.openingHours.map((d) => [d.dayOfWeek, d]));
  return run(() => openActionModal({
    title: t('settings.hoursOf', { code: f.code }), bodyTemplateId: 'tpl-hours-body', submitLabel: t('users.save'),
    prepare: (body) => {
      const rows = WEEK_ORDER.map((day) => {
        const tr = fromTemplate('tpl-hours-day');
        const d = byDay.get(day) ?? { openTime: '16:00', closeTime: '00:00', isClosed: true };
        tr.dataset.day = String(day);
        setText(tr, 'day', weekdayName(day));
        field(tr, 'open').value = d.openTime.slice(0, 5);
        field(tr, 'close').value = d.closeTime.slice(0, 5);
        field(tr, 'closed').checked = d.isClosed;
        const toggle = () => {
          field(tr, 'open').disabled = field(tr, 'closed').checked;
          field(tr, 'close').disabled = field(tr, 'closed').checked;
        };
        field(tr, 'closed').addEventListener('change', toggle);
        toggle();
        return tr;
      });
      field(body, 'days').replaceChildren(...rows);
      field(body, 'copy').addEventListener('click', () => {
        const [monday, ...rest] = rows;
        for (const tr of rest) {
          for (const name of ['open', 'close']) field(tr, name).value = field(monday, name).value;
          field(tr, 'closed').checked = field(monday, 'closed').checked;
          field(tr, 'closed').dispatchEvent(new Event('change'));
        }
      });
    },
    run: (body) => setOpeningHours(f.id, f.version, [...field(body, 'days').querySelectorAll('tr')].map((tr) => ({
      dayOfWeek: Number(tr.dataset.day), openTime: field(tr, 'open').value, closeTime: field(tr, 'close').value, isClosed: field(tr, 'closed').checked,
    }))),
  }), t('settings.hoursSaved', { code: f.code }));
}

function closeField(f) {
  return run(() => openActionModal({
    title: t('settings.closeField', { code: f.code }), bodyTemplateId: 'tpl-confirm-body', submitLabel: t('users.deactivate'), submitClass: 'btn-danger',
    prepare: (body) => setText(body, 'text', t('settings.closeFieldText')),
    run: () => deactivateField(f.id),
  }), t('settings.fieldClosed', { code: f.code }));
}

$('field-new').addEventListener('click', () => editField(null));

async function start() {
  if (!requireStaff() || !isAdmin(getSession())) return;
  venue = await getVenue();
  await load();
}

start().catch(async (error) => say(await errorMessage(error)));
