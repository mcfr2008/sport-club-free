// The markup is in the views (<template id="tpl-...">), never built in scripts: a script clones
// a template and fills its [data-field] elements (the ecosystem's rule).
export function fromTemplate(id) {
  return document.getElementById(id).content.firstElementChild.cloneNode(true);
}

export function field(root, name) {
  return root.querySelector(`[data-field="${name}"]`);
}

// Sets a field's text; a missing field is skipped (a template may leave it out).
export function setText(root, name, text) {
  const element = field(root, name);
  if (element) element.textContent = text ?? '';
  return element;
}

// A team's name, each word kept whole: the browser's Thai dictionary doesn't know transliterated
// names ("เรนเจอร์ส") and would cut them mid-word; the name breaks only at its spaces.
export function setName(root, name, text) {
  const element = field(root, name);
  if (!element) return element;
  const words = (text ?? '').split(' ').filter(Boolean);
  element.replaceChildren(
    ...words.flatMap((word, i) => {
      const part = document.createElement('span');
      part.className = 'name-part';
      part.textContent = word;
      return i === 0 ? [part] : [document.createTextNode(' '), part];
    }),
  );
  return element;
}

export function show(element, visible = true) {
  if (element) element.hidden = !visible;
}
