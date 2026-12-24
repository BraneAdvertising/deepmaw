'use strict';
// Packs the desktop app: node build/pack.js [win] [linux] [--zip]      (no name: both)
//   dist/DEEPMAW-win32-x64/DEEPMAW.exe, dist/DEEPMAW-linux-x64/deepmaw; --zip adds one .zip of each. Nothing is signed.
// The game itself is copied as it is to resources/game (same files as the web version, no build step), the app's own code goes into resources/app.asar.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const HERE = path.join(__dirname, '..'), ROOT = path.join(HERE, '..'), STAGE = path.join(HERE, '.stage'), DIST = path.join(HERE, 'dist'), pkg = require('../package.json');
const args = process.argv.slice(2), want = ['win', 'linux'].filter((x) => args.includes(x)), plats = want.length ? want : ['win', 'linux'];

/** what the game needs at run time; notes, the web upload maps and unused tools stay out */
const GAME = ['index.html', 'js', 'lib', 'kaiju', 'snd'], OUT = /(^|\/)(NOTES\.md|assets(\.main)?\.json|manifest\.json|batch\.js|channel\.beta\.js|_tmp|\.DS_Store)$/;
exports.copyGame = (to) => { fs.mkdirSync(to, { recursive: true }); for (const n of GAME) fs.cpSync(path.join(ROOT, n), path.join(to, n), { recursive: true, filter: (f) => !OUT.test(f.split(path.sep).join('/')) });
  /* the page's text for claude.ai's search has no reader in the app */ const h = path.join(to, 'index.html'), t = fs.readFileSync(h, 'utf8'), u = t.replace(/^<meta name="claude:[^\n]*\n/gm, ''); if (/claude:search/.test(u)) throw new Error('index.html: the search text could not be taken out'); fs.writeFileSync(h, u); };
const size = (d) => fs.readdirSync(d, { withFileTypes: true }).reduce((s, e) => s + (e.isDirectory() ? size(path.join(d, e.name)) : e.isSymbolicLink() ? 0 : fs.statSync(path.join(d, e.name)).size), 0), mb = (n) => (n / 1048576).toFixed(0) + ' MB';

async function main() {
  const { packager } = await import('@electron/packager'), { flipFuses, FuseVersion, FuseV1Options: F } = await import('@electron/fuses');
  fs.rmSync(STAGE, { recursive: true, force: true }); const app = path.join(STAGE, 'app'); fs.mkdirSync(app, { recursive: true });
  require('./icon').make(STAGE); fs.cpSync(path.join(HERE, 'src'), path.join(app, 'src'), { recursive: true }); fs.copyFileSync(path.join(STAGE, 'icon.png'), path.join(app, 'icon.png'));
  fs.writeFileSync(path.join(app, 'package.json'), JSON.stringify({ name: 'deepmaw', productName: pkg.productName, version: pkg.version, description: pkg.description, main: pkg.main }, null, 2));
  for (const p of plats) {
    const win = p === 'win';
    const [out] = await packager({ dir: app, out: DIST, overwrite: true, platform: win ? 'win32' : 'linux', arch: 'x64', name: 'DEEPMAW', executableName: win ? 'DEEPMAW' : 'deepmaw', electronVersion: pkg.devDependencies.electron, asar: true, prune: false, quiet: true,
      icon: win ? path.join(STAGE, 'icon.ico') : undefined, win32metadata: { CompanyName: 'DEEPMAW', FileDescription: 'DEEPMAW', ProductName: 'DEEPMAW', InternalName: 'DEEPMAW', OriginalFilename: 'DEEPMAW.exe' }, appCopyright: 'DEEPMAW' });
    exports.copyGame(path.join(out, 'resources', 'game')); fs.rmSync(path.join(out, 'resources', 'default_app.asar'), { force: true });
    const loc = path.join(out, 'locales'); if (fs.existsSync(loc)) for (const f of fs.readdirSync(loc)) if (!/^en-US\./.test(f)) fs.rmSync(path.join(loc, f));   // Chromium's own menus and messages: the game shows none
    /* the finished program cannot be used as a bare Node, take Node options or run code from outside its archive */
    await flipFuses(path.join(out, win ? 'DEEPMAW.exe' : 'deepmaw'), { version: FuseVersion.V1, [F.RunAsNode]: false, [F.EnableNodeOptionsEnvironmentVariable]: false, [F.EnableNodeCliInspectArguments]: false, [F.OnlyLoadAppFromAsar]: true, [F.GrantFileProtocolExtraPrivileges]: false });
    if (win) fs.writeFileSync(path.join(out, 'DEEPMAW with all chapters.cmd'), '@echo off\r\nrem Playtest start: every story chapter open, cheat panel in the pause menu.\r\nstart "" "%~dp0DEEPMAW.exe" --beta\r\n');
    fs.chmodSync(out, 0o755);
    console.log(`${path.relative(HERE, out)}  ${mb(size(out))}  (game ${mb(size(path.join(out, 'resources', 'game')))})`);
    if (args.includes('--zip')) { const z = out + '.zip'; fs.rmSync(z, { force: true }); if (process.platform === 'win32') execFileSync('tar', ['-a', '-cf', z, path.basename(out)], { cwd: DIST }); else execFileSync('zip', ['-qry', '-6', z, path.basename(out)], { cwd: DIST }); console.log(`${path.relative(HERE, z)}  ${mb(fs.statSync(z).size)}`); }
  }
  fs.rmSync(STAGE, { recursive: true, force: true });
}
if (require.main === module) main().catch((e) => { console.error('pack failed:', e); process.exit(1); });
