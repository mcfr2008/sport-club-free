import { errorMessage } from '../services/errors/index.js';
import { field } from './template.js';

// The one modal of the layout (_ActionModal.cshtml) for an action that asks something first: the
// title, a body cloned from the page's <template id>, the button's label, and what to do on submit.
// `run(form)` returns a promise; when it rejects, the API's message is shown and the modal stays.
// Resolves with what `run` returned once it succeeded, or null when the modal is closed.
export function openActionModal({ title, bodyTemplateId, submitLabel, submitClass = 'btn-primary', prepare, run }) {
  const element = document.getElementById('action-modal');
  const form = element.querySelector('form');
  const modal = window.tabler.bootstrap.Modal.getOrCreateInstance(element);
  const error = field(element, 'error');
  const submit = field(element, 'submit');
  field(element, 'title').textContent = title;
  const body = field(element, 'body');
  body.replaceChildren(bodyTemplateId ? document.getElementById(bodyTemplateId).content.cloneNode(true) : '');
  submit.textContent = submitLabel;
  submit.className = `btn ${submitClass}`;
  error.classList.add('d-none');
  prepare?.(body);

  return new Promise((resolve) => {
    let result = null;
    const onSubmit = async (event) => {
      event.preventDefault();
      submit.disabled = true;
      error.classList.add('d-none');
      try {
        result = await run(body);
        modal.hide();
      } catch (failure) {
        error.textContent = failure?.code ? await errorMessage(failure) : failure?.message ?? String(failure);
        error.classList.remove('d-none');
      } finally {
        submit.disabled = false;
      }
    };
    form.addEventListener('submit', onSubmit);
    element.addEventListener(
      'hidden.bs.modal',
      () => {
        form.removeEventListener('submit', onSubmit);
        resolve(result);
      },
      { once: true },
    );
    element.addEventListener('shown.bs.modal', () => body.querySelector('input, select, textarea')?.focus(), { once: true });
    modal.show();
  });
}
