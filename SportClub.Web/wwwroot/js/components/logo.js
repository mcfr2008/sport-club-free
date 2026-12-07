import { fileUrl } from '../services/http.js';

// A logo box (`<span class="team-logo"><img><i></span>` in the views): the uploaded logo, or the
// icon beside it when there is none (A43). The logo's path is on the API.
export function showLogo(box, logoUrl) {
  const img = box.querySelector('img');
  const icon = box.querySelector('i');
  if (logoUrl) img.src = fileUrl(logoUrl);
  else img.removeAttribute('src');
  img.hidden = !logoUrl;
  icon.hidden = Boolean(logoUrl);
  box.classList.toggle('has-logo', Boolean(logoUrl));
}

// A team's small logo beside its name (fixtures, tables, scoreboards, the TV): the template's
// [data-field="<name>"] box, shown only when the team has a logo (no icon in its place there).
export function showSideLogo(root, name, logoUrl) {
  const box = root.querySelector(`[data-field="${name}"]`);
  if (!box) return;
  box.hidden = !logoUrl;
  box.classList.toggle('has-logo', Boolean(logoUrl));
  if (logoUrl) box.querySelector('img').src = fileUrl(logoUrl);
}
