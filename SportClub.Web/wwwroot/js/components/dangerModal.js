import { errorMessage } from '../services/errors/index.js';
import { field } from './template.js';

// Tabler's danger modal (Views/Shared/_DangerModal.cshtml): asks before a step that can't be undone.
// `run()` returns a promise; when it rejects the API's message shows and the modal stays. Resolves
// true once `run` succeeded, false when the modal is closed. allowed: false shows only the text and
// the way out (e.g. a booking the policy no longer lets the customer cancel).
export function confirmDanger({ title, text, yes, no, allowed = true, run }) {
  const element = document.getElementById('danger-modal');
  const modal = window.tabler.bootstrap.Modal.getOrCreateInstance(element);
  const yesButton = field(element, 'yes');
  const error = field(element, 'error');
  field(element, 'title').textContent = title;
  field(element, 'text').textContent = text;
  field(element, 'no').textContent = no;
  yesButton.textContent = yes;
  yesButton.parentElement.hidden = !allowed;
  error.classList.add('d-none');

  return new Promise((resolve) => {
    let done = false;
    const onYes = async () => {
      yesButton.disabled = true;
      error.classList.add('d-none');
      try {
        await run();
        done = true;
        modal.hide();
      } catch (failure) {
        error.textContent = await errorMessage(failure);
        error.classList.remove('d-none');
      } finally {
        yesButton.disabled = false;
      }
    };
    const onHidden = () => {
      yesButton.removeEventListener('click', onYes);
      element.removeEventListener('hidden.bs.modal', onHidden);
      resolve(done);
    };
    yesButton.addEventListener('click', onYes);
    element.addEventListener('hidden.bs.modal', onHidden);
    modal.show();
  });
}
