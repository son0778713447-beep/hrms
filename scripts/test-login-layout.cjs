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
    await page.route('**/api/auth/login', route => route.fulfill({ status: 401, contentType: 'application/problem+json', body: JSON.stringify({
      title: 'Đăng nhập không thành công', detail: 'Thông báo giả lập để kiểm tra bố cục khi đăng nhập thất bại. '.repeat(6),
    }) }));
    for (const [width, height] of [[390, 1000], [390, 667], [768, 1000], [1440, 1000]]) {
      await page.setViewportSize({ width, height });
      await page.goto(`http://127.0.0.1:${server.address().port}/login`);
      const submit = page.getByRole('button', { name: 'Đăng nhập', exact: true });
      await submit.waitFor();
      await page.evaluate(() => document.fonts.ready);
      await page.waitForFunction(() => !document.querySelector('.login__card').getAnimations().some(animation => animation.playState === 'running'));
      const composition = await page.evaluate(() => {
        const card = document.querySelector('.login__card').getBoundingClientRect();
        const art = document.querySelector('.login__brand').getBoundingClientRect();
        const button = document.querySelector('.login__submit').getBoundingClientRect();
        return { cardWidth: card.width, cardHeight: card.height, cardLeft: card.left,
          artHeight: art.height, artWidth: art.width, submitBottom: button.bottom,
          artBackground: getComputedStyle(document.querySelector('.login__brand')).backgroundImage };
      });
      if (width === 1440) {
        assert.ok(composition.cardWidth >= 940 && composition.cardWidth <= 980,
          `Reference login must use a centered 960px two-panel card, not the old isolated form: ${JSON.stringify(composition)}`);
        assert.ok(composition.cardHeight >= 560 && composition.cardHeight <= 680);
        assert.ok(Math.abs(composition.cardLeft - (width - composition.cardWidth) / 2) <= 1);
      }
      if (width === 390) {
        assert.ok(composition.artHeight <= 200, `Mobile login artwork must not bury the form: ${JSON.stringify(composition)}`);
        if (height === 667) assert.ok(composition.submitBottom <= height - 65, `Normal mobile submit must be reachable above the provider slot: ${JSON.stringify(composition)}`);
      }
      assert.match(composition.artBackground, /radial-gradient\(.*rgb\(21, 68, 83\).*linear-gradient\(155deg, rgb\(16, 44, 66\), rgb\(10, 32, 52\)/s, 'Use the selected navy 3D TrioFlow artwork, not the old bright-blue panel');
      await submit.hover();
      await page.mouse.down();
      const pressedTransform = await submit.evaluate(node => getComputedStyle(node).transform);
      await page.mouse.move(0, 0);
      await page.mouse.up();
      assert.equal(pressedTransform, 'none', `Login submit must not scale on press at ${width}x${height}`);
      const bounds = await page.evaluate(() => ({
        formBottom: document.querySelector('.login').getBoundingClientRect().bottom,
        creditTop: document.querySelector('center').getBoundingClientRect().top,
        width: innerWidth,
        scrollWidth: document.documentElement.scrollWidth,
      }));
      assert.ok(bounds.creditTop >= bounds.formBottom - 1, `Provider credit overlaps login content at ${width}x${height}: ${JSON.stringify(bounds)}`);
      assert.ok(bounds.scrollWidth <= bounds.width, `Page overflow at ${width}x${height}`);
      await submit.click({ trial: true });
      await submit.click();
      await page.getByText('Nhập tên đăng nhập', { exact: true }).waitFor();
      await page.getByText('Nhập mật khẩu', { exact: true }).waitFor();
      await page.getByLabel('Tên đăng nhập').fill('fictional-layout-check');
      await page.getByLabel('Mật khẩu', { exact: true }).fill('not-an-account-password');
      await submit.click();
      await page.getByRole('alert').waitFor();
      await page.getByRole('dialog').waitFor();
      const errorBounds = await page.evaluate(() => {
        const dialog = document.querySelector('dialog.auth-notice');
        const rect = dialog.getBoundingClientRect();
        return {
          formBottom: document.querySelector('.login').getBoundingClientRect().bottom,
          creditTop: document.querySelector('center').getBoundingClientRect().top,
          dialogBottom: rect.bottom,
          dialogTop: rect.top,
          dialogOpen: dialog.open,
          viewport: innerWidth,
          viewportHeight: innerHeight,
          scrollWidth: document.documentElement.scrollWidth,
        };
      });
      assert.ok(errorBounds.dialogOpen, `Auth notice must open at ${width}x${height}`);
      assert.ok(errorBounds.creditTop >= errorBounds.formBottom - 1, `Provider credit overlaps login error at ${width}x${height}`);
      assert.ok(errorBounds.dialogBottom <= errorBounds.viewportHeight - 65 + 1, `Auth notice extends beneath provider slot at ${width}x${height}: ${JSON.stringify(errorBounds)}`);
      assert.ok(errorBounds.scrollWidth <= width, `Login error overflows at ${width}x${height}`);
      if (process.env.HRMS_BROWSER_OUTPUT) {
        fs.mkdirSync(process.env.HRMS_BROWSER_OUTPUT, { recursive: true });
        await page.screenshot({ path: path.join(process.env.HRMS_BROWSER_OUTPUT, `login-error-${width}x${height}.png`), fullPage: true });
      }
      await page.getByRole('button', { name: 'Thử lại', exact: true }).click();
      await page.getByRole('dialog').waitFor({ state: 'hidden' });
      await submit.click({ trial: true });
      console.log(`Login content/credit separation and clickability passed: ${width}x${height}`);
    }
  } finally {
    if (browser) await browser.close();
    await new Promise(resolve => server.close(resolve));
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
