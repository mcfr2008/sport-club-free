import { t } from '../i18n/index.js';

export const FIELD_TYPES = ['FIVE_A_SIDE', 'SEVEN_A_SIDE', 'ELEVEN_A_SIDE'];
export const SURFACES = ['ARTIFICIAL_TURF', 'NATURAL_GRASS', 'FUTSAL_COURT'];

export const surfacesOf = () => SURFACES;
export const DAY_TYPES = ['WEEKDAY', 'WEEKEND', 'HOLIDAY'];

export const fieldTypeName = (type) =>
  ({
    FIVE_A_SIDE: t('fieldType.FIVE_A_SIDE'), SEVEN_A_SIDE: t('fieldType.SEVEN_A_SIDE'), ELEVEN_A_SIDE: t('fieldType.ELEVEN_A_SIDE'),
  })[type] ?? type;
export const surfaceName = (surface) =>
  ({
    ARTIFICIAL_TURF: t('surface.ARTIFICIAL_TURF'), NATURAL_GRASS: t('surface.NATURAL_GRASS'), FUTSAL_COURT: t('surface.FUTSAL_COURT'),
  })[surface] ?? surface;
export const dayTypeName = (dayType) =>
  ({ WEEKDAY: t('dayType.WEEKDAY'), WEEKEND: t('dayType.WEEKEND'), HOLIDAY: t('dayType.HOLIDAY') })[dayType] ?? dayType;

const DAY = 24 * 60;
const minute = (time) => Number(time.slice(0, 2)) * 60 + Number(time.slice(3, 5));
// A close (or a rule's end) of 00:00 is midnight.
const closeMinute = (time) => minute(time) || DAY;
const clock = (m) => `${String(Math.floor(m / 60) % 24).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`;

// The rule for a 30-minute unit, as the API prices it (Domain/Pricing/PriceCalculator.RuleFor):
// of that kind of day, in effect on the date, covering the minute; the highest priority wins,
// then the newest (uuid v7 ids sort by creation).
function ruleFor(rules, date, dayType, at) {
  return rules
    .filter((r) => r.dayType === dayType && r.effectiveFrom <= date && (!r.effectiveTo || date <= r.effectiveTo))
    .filter((r) => at >= minute(r.startTime) && at < closeMinute(r.endTime))
    .sort((a, b) => b.priority - a.priority || (a.id < b.id ? 1 : -1))[0];
}

// What a field costs on a kind of day on a date: runs of [{ from, to, rule }] over the hours the
// field opens on any day of that kind (rule null = open but no price: such a time can't be booked).
// openingHours: the field's seven days; days: the days of the week of that kind (0 = Sunday).
export function priceRuns(rules, openingHours, dayType, date, days) {
  const open = new Set();
  for (const day of openingHours.filter((d) => days.includes(d.dayOfWeek) && !d.isClosed)) {
    for (let m = minute(day.openTime); m < closeMinute(day.closeTime); m += 30) open.add(m);
  }
  const runs = [];
  for (let m = 0; m < DAY; m += 30) {
    if (!open.has(m)) continue;
    const rule = ruleFor(rules, date, dayType, m) ?? null;
    const last = runs.at(-1);
    if (last && last.toMinute === m && last.rule?.id === rule?.id) {
      last.toMinute = m + 30;
    } else {
      runs.push({ fromMinute: m, toMinute: m + 30, rule });
    }
  }
  return runs.map((r) => ({ from: clock(r.fromMinute), to: clock(r.toMinute), rule: r.rule }));
}

// The days of the week of each kind of day (a holiday can be any day: every day the field opens).
export const DAYS_OF = { WEEKDAY: [1, 2, 3, 4, 5], WEEKEND: [0, 6], HOLIDAY: [0, 1, 2, 3, 4, 5, 6] };

const SHORT = () => [t('weekdayShort.0'), t('weekdayShort.1'), t('weekdayShort.2'), t('weekdayShort.3'), t('weekdayShort.4'), t('weekdayShort.5'), t('weekdayShort.6')];
// Monday first, as a week reads at the counter.
export const WEEK_ORDER = [1, 2, 3, 4, 5, 6, 0];

// A field's opening hours in a few lines: runs of days with the same hours, "Mon–Fri 16:00–24:00".
export function hoursSummary(openingHours) {
  const names = SHORT();
  const byDay = new Map(openingHours.map((d) => [d.dayOfWeek, d]));
  const label = (d) => (!d || d.isClosed ? t('settings.closedDay') : `${d.openTime.slice(0, 5)}–${clock(closeMinute(d.closeTime))}`.replace('–00:00', '–24:00'));
  const runs = [];
  for (const day of WEEK_ORDER) {
    const text = label(byDay.get(day));
    const last = runs.at(-1);
    if (last && last.text === text) last.to = day;
    else runs.push({ from: day, to: day, text });
  }
  return runs.map((r) => `${r.from === r.to ? names[r.from] : `${names[r.from]}–${names[r.to]}`} ${r.text}`);
}
