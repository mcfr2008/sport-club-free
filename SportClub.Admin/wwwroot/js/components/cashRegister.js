import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { formatMoney } from '../services/time/index.js';
import { field } from './template.js';

// The counter's cash screen (Views/Shared/_CashRegister.cshtml, A58). The cash handed over may be
// more than is owed: what is owed is taken and the rest is the change; less is taken as part
// payment, said in a warning first. receive(amount, note) records the payment. Resolves with
// { payment, amount, change } once taken, or null when closed without taking anything.
export function openCashRegister({ title, subtitle = '', owed, receive }) {
  const element = document.getElementById('cash-register');
  const modal = window.tabler.bootstrap.Modal.getOrCreateInstance(element);
  const $ = (name) => field(element, name);
  const input = element.querySelector('#register-received');
  const note = element.querySelector('#register-note');
  const baht = (amount) => `${formatMoney(amount)} ${t('common.baht')}`;

  $('title').textContent = title;
  $('subtitle').textContent = subtitle;
  $('owed').textContent = formatMoney(owed);
  input.value = '';
  note.value = '';
  for (const name of ['take', 'takeFooter']) $(name).classList.remove('d-none');
  for (const name of ['done', 'doneFooter', 'error']) $(name).classList.add('d-none');

  const received = () => Math.max(0, Number(input.value) || 0);
  const amount = () => Math.min(received(), owed);
  const change = () => Math.max(0, received() - owed);

  function update() {
    const short = received() > 0 && received() < owed;
    $('change').textContent = formatMoney(short ? owed - received() : change());
    $('changeLabel').textContent = short ? t('register.stillOwed') : t('register.change');
    $('changeCard').classList.toggle('bg-green-lt', change() > 0);
    $('changeCard').classList.toggle('bg-orange-lt', short);
    $('short').classList.toggle('d-none', !short);
    $('short').textContent = short ? t('register.short', { amount: formatMoney(owed - received()) }) : '';
    $('confirm').disabled = received() <= 0;
    $('confirm').textContent = received() <= 0 ? t('register.enterAmount')
      : t(short ? 'register.confirmPart' : 'register.confirm', { amount: baht(amount()) });
  }

  return new Promise((resolve) => {
    let result = null;
    const add = (event) => {
      const note100 = Number(event.currentTarget.dataset.add);
      input.value = String(received() + note100);
      update();
    };
    const exact = () => { input.value = String(owed); update(); };
    const clear = () => { input.value = ''; update(); input.focus(); };
    const confirm = async () => {
      if (received() <= 0) return;
      $('confirm').disabled = true;
      $('error').classList.add('d-none');
      const taken = amount();
      const given = change();
      const text = t('register.autoNote', { received: formatMoney(received()), change: formatMoney(given) });
      try {
        const payment = await receive(taken, [text, note.value.trim()].filter(Boolean).join(' · '));
        result = { payment, amount: taken, change: given };
        $('recorded').textContent = t('register.recorded', { amount: baht(taken) });
        $('give').textContent = given > 0 ? baht(given) : t('register.noChange');
        $('giveLabel').hidden = given <= 0;
        for (const name of ['take', 'takeFooter']) $(name).classList.add('d-none');
        for (const name of ['done', 'doneFooter']) $(name).classList.remove('d-none');
      } catch (failure) {
        $('error').textContent = failure?.code ? await errorMessage(failure) : failure?.message ?? String(failure);
        $('error').classList.remove('d-none');
        $('confirm').disabled = false;
      }
    };
    const onKey = (event) => {
      if (event.key === 'Enter') {
        event.preventDefault();
        confirm();
      }
    };
    const buttons = [...element.querySelectorAll('[data-add]')];
    const onShown = () => input.focus();
    const onHidden = () => {
      for (const button of buttons) button.removeEventListener('click', add);
      $('exact').removeEventListener('click', exact);
      $('clear').removeEventListener('click', clear);
      $('confirm').removeEventListener('click', confirm);
      input.removeEventListener('input', update);
      input.removeEventListener('keydown', onKey);
      element.removeEventListener('shown.bs.modal', onShown);
      element.removeEventListener('hidden.bs.modal', onHidden);
      resolve(result);
    };
    for (const button of buttons) button.addEventListener('click', add);
    $('exact').addEventListener('click', exact);
    $('clear').addEventListener('click', clear);
    $('confirm').addEventListener('click', confirm);
    input.addEventListener('input', update);
    input.addEventListener('keydown', onKey);
    element.addEventListener('shown.bs.modal', onShown);
    element.addEventListener('hidden.bs.modal', onHidden);
    update();
    modal.show();
  });
}
