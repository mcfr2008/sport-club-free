// Checks the texts of the user interface (copied from the ecosystem's Shared.Web/tools, without
// the shared texts: this web has only its own). Run from SportClub.Web before opening a PR:
//
//   node tools/check-texts.mjs                  check
//   node tools/check-texts.mjs --write-pending  rewrite tools/texts-pending.txt from the files as they are
//
// It fails when:
//   - th.json and en.json don't have the same keys, or a text's {placeholders} differ
//   - a view (T["key"]) or a script (t('key')) uses a key the files don't have
//   - a view, script or controller has Thai text in it and isn't listed in tools/texts-pending.txt
//     (text belongs in Locales/), or is listed there but has no Thai text left
// Keys of the folder's own Locales/ that nothing refers to are listed as a warning: some are built
// at run time (T[$"language.name.{x}"]).
import { existsSync, readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { join, sep } from 'node:path';

const ROOT = process.cwd();
const PENDING_FILE = 'tools/texts-pending.txt';
const LANGUAGES = ['th', 'en'];
// Where text for people may appear; third-party code is left out.
const SOURCES = [
  { dir: 'Views', extension: '.cshtml' },
  { dir: 'Controllers', extension: '.cs' },
  { dir: 'wwwroot/js', extension: '.js' },
];
const THAI = /[฀-๿]/;
const PLURAL_FORM = /\.#(zero|one|two|few|many|other)$/;

const problems = [];
const warnings = [];

function flatten(node, prefix, out) {
  for (const [name, value] of Object.entries(node)) {
    const key = prefix ? `${prefix}.${name}` : name;
    if (value && typeof value === 'object') flatten(value, key, out);
    else out.set(key, String(value));
  }
  return out;
}

function listFiles(dir, extension) {
  const found = [];
  if (!existsSync(join(ROOT, dir))) return found;
  for (const name of readdirSync(join(ROOT, dir))) {
    const path = join(dir, name);
    if (statSync(join(ROOT, path)).isDirectory()) found.push(...listFiles(path, extension));
    else if (name.endsWith(extension)) found.push(path.split(sep).join('/'));
  }
  return found;
}

// Comments are for developers and stay in English or Thai as written; only the rest is checked.
function withoutComments(text, path) {
  if (path.endsWith('.cshtml')) return text.replace(/@\*[\s\S]*?\*@/g, '').replace(/<!--[\s\S]*?-->/g, '');
  return text.replace(/\/\*[\s\S]*?\*\//g, '').replace(/(^|\s)\/\/.*$/gm, '$1');
}

const placeholders = (text) => [...text.matchAll(/\{(\w+)\}/g)].map((match) => match[1]).sort().join(',');
const baseKey = (key) => key.replace(PLURAL_FORM, '');

// ---- the two files against each other
const readLocale = (root, language) => {
  const path = join(root, `Locales/${language}.json`);
  return existsSync(path) ? flatten(JSON.parse(readFileSync(path, 'utf8')), '', new Map()) : new Map();
};
const catalogs = Object.fromEntries(LANGUAGES.map((language) => [language, readLocale(ROOT, language)]));
const [reference, ...others] = LANGUAGES;
const bases = (catalog) => new Set([...catalog.keys()].map(baseKey));
for (const other of others) {
  for (const key of bases(catalogs[reference])) {
    if (!bases(catalogs[other]).has(key)) problems.push(`Locales/${other}.json has no "${key}"`);
  }
  for (const key of bases(catalogs[other])) {
    if (!bases(catalogs[reference]).has(key)) problems.push(`Locales/${reference}.json has no "${key}"`);
  }
  for (const [key, text] of catalogs[other]) {
    // A language may have plural forms the reference doesn't: compare with any form of the key.
    const counterpart = catalogs[reference].get(key) ?? [...catalogs[reference]].find(([k]) => baseKey(k) === baseKey(key))?.[1];
    // A plural form may leave a placeholder out ("the leg" for one), but not add one.
    const subset = (part, whole) => part.split(',').every((name) => name === '' || whole.split(',').includes(name));
    const same = PLURAL_FORM.test(key) ? subset(placeholders(text), placeholders(counterpart)) : placeholders(counterpart) === placeholders(text);
    if (counterpart !== undefined && !same) {
      problems.push(`"${key}": placeholders differ between ${reference} ({${placeholders(counterpart)}}) and ${other} ({${placeholders(text)}})`);
    }
  }
}
for (const language of LANGUAGES) {
  for (const key of catalogs[language].keys()) {
    if (PLURAL_FORM.test(key) && !catalogs[language].has(`${baseKey(key)}.#other`)) {
      problems.push(`Locales/${language}.json: "${baseKey(key)}" has plural forms but no "#other"`);
    }
  }
}

// ---- the files that show text
const files = SOURCES.flatMap(({ dir, extension }) => listFiles(dir, extension));
const hasThai = new Set();
const used = new Set();
const known = bases(catalogs[reference]);
for (const path of files) {
  const text = withoutComments(readFileSync(join(ROOT, path), 'utf8'), path);
  if (THAI.test(text)) hasThai.add(path);
  const pattern = path.endsWith('.cshtml') ? /\bT\["([^"]+)"\]/g : /\bt\(\s*'([^']+)'/g;
  for (const [, key] of text.matchAll(pattern)) {
    used.add(key);
    if (!known.has(key)) problems.push(`${path}: uses "${key}", which Locales/ doesn't have`);
  }
}

if (process.argv.includes('--write-pending')) {
  const lines = [
    '# Files that still have Thai text in them, waiting to be moved to Locales/ (one path per line).',
    '# tools/check-texts.mjs fails for Thai text in any file not listed here. Remove a file when it is done.',
    ...[...hasThai].sort(),
  ];
  writeFileSync(join(ROOT, PENDING_FILE), `${lines.join('\n')}\n`);
  console.log(`Wrote ${PENDING_FILE}: ${hasThai.size} files.`);
  process.exit(0);
}

// A folder without the file has nothing waiting.
const pending = new Set(
  (existsSync(join(ROOT, PENDING_FILE)) ? readFileSync(join(ROOT, PENDING_FILE), 'utf8') : '')
    .split('\n')
    .map((line) => line.trim())
    .filter((line) => line && !line.startsWith('#')),
);
for (const path of hasThai) {
  if (!pending.has(path)) problems.push(`${path}: has Thai text; move it to Locales/ (or list the file in ${PENDING_FILE})`);
}
for (const path of pending) {
  if (!hasThai.has(path)) problems.push(`${PENDING_FILE}: "${path}" has no Thai text left (or no longer exists); remove the line`);
}
for (const key of known) {
  if (!used.has(key)) warnings.push(key);
}

if (warnings.length > 0) console.log(`Keys no file refers to directly (${warnings.length}): ${warnings.join(', ')}`);
console.log(`${known.size} keys, ${files.length} files, ${pending.size} still to translate.`);
if (problems.length > 0) {
  console.error(`\n${problems.length} problem(s):`);
  for (const problem of problems) console.error(`  - ${problem}`);
  process.exit(1);
}
console.log('Texts are consistent.');
