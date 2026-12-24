'use strict';
// Serves the game folder to the window as app://localhost/... and nothing else: no path outside the folder, no other host, read only.
// The host name is "localhost" on purpose: js/kaijuModel.js reads it as "this server has the .glb files itself" (on claude.ai they are uploaded assets).
const fs = require('fs'), path = require('path'), crypto = require('crypto');

const ORIGIN = 'app://localhost';
const MIME = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.json': 'application/json', '.css': 'text/css', '.glb': 'model/gltf-binary', '.webp': 'image/webp', '.png': 'image/png', '.svg': 'image/svg+xml', '.mp3': 'audio/mpeg' };

/** the page's own inline scripts (the import map) are allowed by their hash; every other inline script is refused */
function csp(root) {
  const html = fs.readFileSync(path.join(root, 'index.html'), 'utf8'), h = [];
  for (const m of html.matchAll(/<script\b([^>]*)>([\s\S]*?)<\/script>/g)) if (!/\bsrc=/.test(m[1])) h.push(`'sha256-${crypto.createHash('sha256').update(m[2]).digest('base64')}'`);
  return ["default-src 'none'", `script-src 'self' ${h.join(' ')}`.trim(), "style-src 'self' 'unsafe-inline'", "img-src 'self' data: blob:", "connect-src 'self' data: blob:", "media-src 'self' data: blob:", "font-src 'self' data:", "base-uri 'none'", "form-action 'none'", "frame-ancestors 'none'"].join('; ');
}
/** URL -> file inside root, or null */
function resolve(root, url) {
  let u; try { u = new URL(url); if (u.host !== 'localhost') return null; u = decodeURIComponent(u.pathname); } catch (e) { return null; }
  if (u.includes('\0') || u.includes('\\')) return null;
  const f = path.join(root, u === '/' ? 'index.html' : u), rel = path.relative(root, f);
  return rel && !rel.startsWith('..') && !path.isAbsolute(rel) ? f : null;
}
function handler(root, log = () => {}) {
  const policy = csp(root), base = { 'x-content-type-options': 'nosniff', 'content-security-policy': policy, 'referrer-policy': 'no-referrer', 'cache-control': 'no-cache' };
  return async (req) => {
    const f = req.method === 'GET' || req.method === 'HEAD' ? resolve(root, req.url) : null;
    if (!f) { log('refused ' + req.method + ' ' + String(req.url).slice(0, 200)); return new Response('refused', { status: 403, headers: base }); }
    try { const body = await fs.promises.readFile(f); return new Response(req.method === 'HEAD' ? null : body, { status: 200, headers: { ...base, 'content-type': MIME[path.extname(f).toLowerCase()] || 'application/octet-stream', 'content-length': String(body.length) } }); }
    catch (e) { log('not found ' + path.relative(root, f)); return new Response('not found', { status: 404, headers: base }); }
  };
}
module.exports = { ORIGIN, handler, resolve, csp };
