// Renders docs/logo/sheet.html (made by tools/logo/logos.py) to a PNG. Usage: node tools/logo/sheet.js [out.png]
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const path = require('path'); const { chromium } = require('playwright');
(async () => {
  const src = path.join(__dirname, '..', '..', 'docs', 'logo', 'sheet.html'), out = process.argv[2] || path.join(__dirname, '..', '..', 'docs', 'logo', 'sheet.png');
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1548, height: 900 }, deviceScaleFactor: 1 });
  await p.goto('file://' + src); await p.waitForTimeout(200); await p.screenshot({ path: out, fullPage: true }); await b.close(); console.log('wrote', out);
})();
