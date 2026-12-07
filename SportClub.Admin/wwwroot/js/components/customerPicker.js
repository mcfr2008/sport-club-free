import { createCustomer, searchCustomers } from '../services/customer/index.js';
import { errorMessage } from '../services/errors/index.js';
import { t } from '../services/i18n/index.js';
import { fromTemplate, setText } from './template.js';

// The customer part of a form (Shared/_CustomerPicker.cshtml): a debounced search by part of the
// name or phone (one result is chosen by itself), or a new customer by name and phone.
// fail(message) shows a search's error on the page; onPick(customer), when given, hears of each
// customer chosen from the results ({ id, displayName, phone }).
export function customerPicker({ fail, onPick }) {
  const $ = (id) => document.getElementById(id);
  let chosen = null;
  let searchTimer;
  let searching;
  const adding = () => document.querySelector('input[name="customer-who"]:checked').value === 'new';

  async function search() {
    searching?.abort();
    const text = $('customer-search').value.trim();
    chosen = null;
    if (text.length < 2) {
      $('customer-results').replaceChildren();
      $('customer-results-note').textContent = '';
      return;
    }
    searching = new AbortController();
    try {
      const found = await searchCustomers(text, { signal: searching.signal });
      $('customer-results').replaceChildren(
        ...found.map((customer) => {
          const item = fromTemplate('tpl-customer-result');
          setText(item, 'name', customer.displayName);
          setText(item, 'phone', customer.phone ?? customer.username);
          const radio = item.querySelector('input');
          radio.value = customer.id;
          radio.addEventListener('change', () => {
            chosen = customer.id;
            onPick?.(customer);
          });
          if (found.length === 1) {
            radio.checked = true;
            chosen = customer.id;
            onPick?.(customer);
          }
          return item;
        }),
      );
      $('customer-results-note').textContent = found.length === 0 ? t('create.noneFound') : '';
    } catch (error) {
      if (error?.name !== 'CanceledError') fail(await errorMessage(error));
    }
  }

  $('customer-search').addEventListener('input', () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(search, 300);
  });
  for (const radio of document.querySelectorAll('input[name="customer-who"]')) {
    radio.addEventListener('change', () => {
      const add = adding();
      $('customer-find').hidden = add;
      $('customer-new').hidden = !add;
      // A phone typed in the search is most likely the new customer's.
      if (add && /\d{6,}/.test($('customer-search').value) && !$('customer-phone').value) $('customer-phone').value = $('customer-search').value.trim();
      (add ? $('customer-name') : $('customer-search')).focus();
    });
  }

  return {
    // What is missing before the form can be sent, or '' when nothing is.
    missing() {
      if (!adding()) return chosen ? '' : t('create.pickCustomer');
      return $('customer-name').value.trim() && $('customer-phone').value.trim() ? '' : t('create.nameAndPhone');
    },
    // The customer chosen from the search, or null (none yet, or a new one not added yet).
    chosenId() {
      return adding() ? null : chosen ?? null;
    },
    // The chosen customer's id; a new customer is added first. A customer added before the rest
    // failed stays: recover() turns back to the search, which finds them on the next try.
    async id() {
      if (!adding()) return chosen;
      chosen = (await createCustomer($('customer-name').value.trim(), $('customer-phone').value.trim())).id;
      return chosen;
    },
    async recover() {
      if (!adding() || !chosen) return;
      document.querySelector('input[name="customer-who"][value="find"]').click();
      $('customer-search').value = $('customer-phone').value;
      await search();
    },
  };
}
