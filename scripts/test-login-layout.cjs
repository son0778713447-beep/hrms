// Build frontend first. Requires playwright-core (or PLAYWRIGHT_MODULE) and Chrome.
// Regression: a fixed-height root must not place provider credits over the form.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright-core');
const dist = path.resolve(__dirname, '../frontend/dist');
const server = http.createServer((req, res) => {
  const pathname = new URL(req.url, 'http://localhost').pathname;
  if (pathname === '/login') {
    res.setHeader('Content-Type', 'text/html; charset=utf-8');
    // Characterize Somee's normal-flow credit following the application root.
    res.end(fs.readFileSync(path.join(dist, 'index.html'), 'utf8') +
      '<center><a href="https://somee.com">Web hosting by Somee.com</a></center>');
    return;
  }
  const file = path.resolve(dist, '.' + pathname);
  if (!file.startsWith(dist + path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile()) {
    res.writeHead(404).end();
    return;
  }
  res.setHeader('Content-Type', file.endsWith('.css') ? 'text/css' : file.endsWith('.js') ? 'text/javascript' : 'application/octet-stream');
  fs.createReadStream(file).pipe(res);
});
(async () => {
  let browser;
  try {
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    browser = await chromium.launch({ headless: true, ...(process.env.CHROME_PATH ? { executablePath: process.env.CHROME_PATH } : {}) });
    const page = await browser.newPage();
    for (const [width, height] of [[390, 1000], [390, 667], [768, 1000], [1440, 1000]]) {
      await page.setViewportSize({ width, height });
      await page.goto(`http://127.0.0.1:${server.address().port}/login`);
      const submit = page.getByRole('button', { name: 'Đăng nhập', exact: true });
      await submit.waitFor();
      await page.evaluate(() => document.fonts.ready);
      const bounds = await page.evaluate(() => ({
        formBottom: document.querySelector('.login').getBoundingClientRect().bottom,
        creditTop: document.querySelector('center').getBoundingClientRect().top,
        width: innerWidth,
        scrollWidth: document.documentElement.scrollWidth,
      }));
      assert.ok(bounds.creditTop >= bounds.formBottom - 1, `Provider credit overlaps login content at ${width}x${height}: ${JSON.stringify(bounds)}`);
      assert.ok(bounds.scrollWidth <= bounds.width, `Page overflow at ${width}x${height}`);
      await submit.click({ trial: true });
      console.log(`Login content/credit separation and clickability passed: ${width}x${height}`);
    }
  } finally {
    if (browser) await browser.close();
    await new Promise(resolve => server.close(resolve));
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
