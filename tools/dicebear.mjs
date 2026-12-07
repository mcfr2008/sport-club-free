// Bundles DiceBear's Adventurer Neutral avatars (the user's choice 2026-11-14, A60) into one ES module
// for both webs, as their CSP takes scripts from the web itself only. Run from the repository's root
// when the version below changes (needs npm and the network):
//
//   node tools/dicebear.mjs
//
// Writes wwwroot/lib/dicebear/dicebear.min.js (exports createAvatar and adventurerNeutral) and its
// LICENSE to each web. The code is MIT; the Adventurer Neutral pictures are Lisa Wischofsky's under
// CC BY 4.0, credited on each profile page.
import { execFileSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const VERSION = '9.4.2';
const WEBS = ['SportClub.Web', 'SportClub.Admin'];

const work = mkdtempSync(join(tmpdir(), 'dicebear-'));
try {
  writeFileSync(join(work, 'package.json'), '{"private":true}');
  execFileSync('npm', ['install', '--silent', '--no-audit', '--no-fund', `@dicebear/core@${VERSION}`, `@dicebear/adventurer-neutral@${VERSION}`, 'esbuild@0.25.0'], { cwd: work, stdio: 'inherit' });
  writeFileSync(join(work, 'entry.js'), "export { createAvatar } from '@dicebear/core';\nexport * as adventurerNeutral from '@dicebear/adventurer-neutral';\n");
  execFileSync(join(work, 'node_modules/.bin/esbuild'), ['entry.js', '--bundle', '--format=esm', '--minify', '--legal-comments=none', '--outfile=out.js'], { cwd: work, stdio: 'inherit' });
  const banner = `/* DiceBear ${VERSION} (@dicebear/core MIT, @dicebear/adventurer-neutral MIT + CC BY 4.0 by Lisa Wischofsky), bundled by tools/dicebear.mjs: don't edit. */\n`;
  const code = banner + readFileSync(join(work, 'out.js'), 'utf8');
  for (const web of WEBS) {
    const folder = join(web, 'wwwroot/lib/dicebear');
    mkdirSync(folder, { recursive: true });
    writeFileSync(join(folder, 'dicebear.min.js'), code);
    copyFileSync(join(work, 'node_modules/@dicebear/adventurer-neutral/LICENSE'), join(folder, 'LICENSE'));
    console.log(`${web}: ${Math.round(code.length / 1024)} KB`);
  }
} finally {
  rmSync(work, { recursive: true, force: true });
}
