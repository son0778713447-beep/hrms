// Build frontend first. Local geometry fixture only; never contacts an API/advertising host.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright-core');
const dist = path.resolve(__dirname, '../frontend/dist');
const output = process.env.HRMS_BROWSER_OUTPUT;
const server = http.createServer((req, res) => {
  const pathname = new URL(req.url, 'http://localhost').pathname;
  if (pathname === '/projects') {
    res.setHeader('Content-Type', 'text/html; charset=utf-8');
    // Reproduce a mandatory 65px fixed provider slot, without loading or altering real ads.
    res.end(fs.readFileSync(path.join(dist, 'index.html'), 'utf8') +
      '<aside style="position:fixed;inset:auto 0 0;height:65px;z-index:2147483647;background:#333;color:white">Advertising layout fixture</aside>');
    return;
  }
  const file = path.resolve(dist, '.' + pathname);
  if (!file.startsWith(dist + path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile()) {
    res.writeHead(404).end(); return;
  }
  res.setHeader('Content-Type', file.endsWith('.css') ? 'text/css' : file.endsWith('.js') ? 'text/javascript' : 'application/octet-stream');
  fs.createReadStream(file).pipe(res);
});

(async () => {
  let browser;
  try {
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    browser = await chromium.launch({ headless: true, ...(process.env.CHROME_PATH ? { executablePath: process.env.CHROME_PATH } : {}) });
    const context = await browser.newContext();
    // A local UI fixture token, not valid authentication; all API calls are intercepted below.
    const token = `fixture.${Buffer.from(JSON.stringify({ sub: 'fixture-admin', unique_name: 'Layout fixture', role: 'Admin', exp: Math.floor(Date.now() / 1000) + 3600 })).toString('base64url')}.fixture`;
    await context.addInitScript(token => localStorage.setItem('hrms.token', token), token);
    const writes = [];
    const manager = { id: 'fixture-manager', code: 'PM01', fullName: 'Fixture Manager', departmentName: 'Fixture', positionName: 'PM', isActive: true, joinedDate: '2026-01-01' };
    const user = { id: 'fixture-user', userName: 'fixture-pm', fullName: manager.fullName, email: 'fixture@example.test', isActive: true, employeeId: manager.id, roles: ['ProjectManager'], createdAt: '2026-01-01T00:00:00Z' };
    await context.route('**/api/**', route => {
      const request = route.request();
      if (request.method() !== 'GET') writes.push(request.method() + ' ' + new URL(request.url()).pathname);
      const pathname = new URL(request.url()).pathname;
      const bodies = { '/api/proj/projects': [], '/api/org/employees': [manager], '/api/auth/users': [user] };
      const body = bodies[pathname];
      return route.fulfill({ status: body ? 200 : 404, contentType: 'application/json', body: JSON.stringify(body ?? { title: 'Unexpected fixture API' }) });
    });
    const page = await context.newPage();
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    for (const [width, height] of [[1440, 1000], [768, 1000], [390, 667]]) {
      await page.setViewportSize({ width, height });
      await page.goto(`http://127.0.0.1:${server.address().port}/projects`);
      await page.evaluate(() => document.fonts.ready);
      await page.getByRole('button', { name: 'Tạo dự án', exact: true }).click();
      const modal = page.getByRole('dialog');
      const submit = modal.getByRole('button', { name: 'Lưu dự án', exact: true });
      await submit.click({ timeout: 5000 });
      await page.locator('.ant-form-item-explain-error').first().waitFor();
      await submit.scrollIntoViewIfNeeded();
      await submit.click({ trial: true, timeout: 5000 });
      const bounds = await submit.evaluate(button => {
        const rect = button.getBoundingClientRect();
        const hit = document.elementFromPoint(rect.x + rect.width / 2, rect.y + rect.height / 2);
        return { bottom: rect.bottom, safeBottom: innerHeight - 65, clickable: Boolean(hit && button.contains(hit)), scrollWidth: document.documentElement.scrollWidth };
      });
      assert.ok(bounds.bottom <= bounds.safeBottom, `Save button extends beneath provider slot at ${width}x${height}`);
      assert.ok(bounds.clickable, `Save button is covered at ${width}x${height}`);
      assert.ok(bounds.scrollWidth <= width, `Modal overflows at ${width}x${height}`);
      assert.deepEqual(writes, [], 'Required-field validation must not write');
      if (output) {
        fs.mkdirSync(output, { recursive: true });
        await page.screenshot({ path: path.join(output, `modal-required-${width}x${height}.png`), fullPage: true });
      }
      await page.keyboard.press('Escape');
      await modal.waitFor({ state: 'hidden' });
      console.log(`Modal save clickability, validation and Escape passed: ${width}x${height}`);
    }
    assert.deepEqual(errors, []);
  } finally {
    if (browser) await browser.close();
    await new Promise(resolve => server.close(resolve));
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
