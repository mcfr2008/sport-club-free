import { addDays, today } from '../services/time/index.js';

// The day of a page, kept in the address (?date=yyyy-mm-dd; none = today at the venue). The header's
// _DayNav links lead to the day before / after / today; the date input goes to the day picked.
export function dayFromAddress(timeZone) {
  const date = new URLSearchParams(window.location.search).get('date') ?? '';
  return /^\d{4}-\d{2}-\d{2}$/.test(date) ? date : today(timeZone);
}

export function initDayNav(date, timeZone) {
  const link = (day) => {
    const params = new URLSearchParams(window.location.search);
    if (day === today(timeZone)) params.delete('date');
    else params.set('date', day);
    const query = params.toString();
    return `${window.location.pathname}${query ? `?${query}` : ''}`;
  };
  for (const step of document.querySelectorAll('[data-day-step]')) step.href = link(addDays(date, Number(step.dataset.dayStep)));
  const todayLink = document.querySelector('[data-day-today]');
  if (todayLink) {
    todayLink.href = link(today(timeZone));
    todayLink.classList.toggle('active', date === today(timeZone));
  }
  const input = document.querySelector('[data-day-input]');
  if (input) {
    input.value = date;
    input.addEventListener('change', () => {
      if (input.value) window.location.assign(link(input.value));
    });
  }
}
