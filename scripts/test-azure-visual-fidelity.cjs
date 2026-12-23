// Built-SPA visual/motion fixtures only: no real account, API writes or ad code.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright-core');
const dist = path.resolve(__dirname, '../frontend/dist');
const output = path.resolve(process.env.HRMS_BROWSER_OUTPUT || 'artifacts/azure-visual-fidelity');
const reference = path.resolve(__dirname, '../.superpowers/brainstorm/1821-1797990079/content/azure-readable-workspaces.html');
const report = { login: [], transitions: [], charts: [], pageErrors: [] };
const token = `fixture.${Buffer.from(JSON.stringify({ sub: 'visual-fixture', unique_name: 'Visual fixture', role: 'Admin', exp: Math.floor(Date.now() / 1000) + 3600 })).toString('base64url')}.fixture`;
const departments = [['Nhân sự', 5], ['Kiểm thử', 20], ['Kế toán', 7], ['Phần mềm', 30], ['Kinh doanh', 9], ['Vận hành', 10], ['Thiết kế', 15], ['Hành chính', 4]];
const dashboard = {
  calculatedAt: '2026-12-23T10:00:00Z', range: { from: '2026-12-01', to: '2026-12-31' },
  kpis: { totalEmployees: 100, overloaded: 3, avgUtilization: 68.5, activeProjects: 12 },
  loadDistribution: { normal: 90, warning: 7, overload: 3 },
  byDepartment: departments.map(([departmentName, employees]) => ({ departmentName, employees, avgUtilization: 68.5 })),
  topOverloaded: [], projectsShortOfPeople: [],
};
const server = http.createServer((req, res) => {
  const pathname = new URL(req.url, 'http://localhost').pathname;
  if (pathname === '/reference' && fs.existsSync(reference)) {
    res.setHeader('Content-Type', 'text/html; charset=utf-8');
    res.end(fs.readFileSync(reference)); return;
  }
  const file = pathname.startsWith('/assets/') ? path.resolve(dist, '.' + pathname) : path.join(dist, 'index.html');
  if (!file.startsWith(dist + path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile()) {
    res.writeHead(404).end(); return;
  }
  res.setHeader('Content-Type', file.endsWith('.css') ? 'text/css' : file.endsWith('.js') ? 'text/javascript' : 'text/html; charset=utf-8');
  if (file.endsWith('index.html')) {
    res.end(fs.readFileSync(file, 'utf8') + '<center><a href="https://somee.com">Provider credit layout fixture</a></center>'
      + '<aside style="position:fixed;inset:auto 0 0;height:65px;z-index:2147483647;background:#333;color:#fff;text-align:center;padding:18px">Required provider slot — local layout fixture</aside>');
  } else fs.createReadStream(file).pipe(res);
});
async function settled(page) {
  await page.evaluate(() => document.fonts.ready);
  await page.waitForFunction(() => !document.getAnimations().some(animation => animation.playState === 'running' && animation.effect?.getTiming().iterations !== Infinity));
}
async function installFixture(context, { reduced = false, unsupported = false, duplicateAttempt = false } = {}) {
  await context.addInitScript(({ unsupported, duplicateAttempt }) => {
    window.__transitionCalls = 0;
    window.__transitionNames = [];
    if (unsupported) { document.startViewTransition = undefined; return; }
    const native = document.startViewTransition?.bind(document);
    if (native) document.startViewTransition = callback => {
      window.__transitionCalls++;
      const transition = native(callback);
      if (duplicateAttempt) queueMicrotask(() => {
        window.__duplicateAttempted = true;
        window.__submitLockedAtTransition = document.querySelector('.login__submit')?.disabled;
        document.querySelector('.login__form')?.requestSubmit();
      });
      transition.ready.then(() => {
        window.__transitionNames = document.getAnimations().map(animation => animation.animationName).filter(Boolean);
      }).catch(() => {});
      window.__transitionFinished = transition.finished;
      return transition;
    };
  }, { unsupported, duplicateAttempt });
  await context.route('**/api/**', route => {
    const endpoint = new URL(route.request().url()).pathname;
    if (endpoint === '/api/dashboard/summary') return route.fulfill({ json: dashboard });
    return route.fulfill({ status: 404, json: { title: 'Unexpected visual fixture API' } });
  });
  const page = await context.newPage();
  page.on('pageerror', error => report.pageErrors.push(error.message));
  if (reduced) await page.emulateMedia({ reducedMotion: 'reduce' });
  return page;
}
(async () => {
  let browser;
  try {
    fs.mkdirSync(output, { recursive: true });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    const origin = `http://127.0.0.1:${server.address().port}`;
    browser = await chromium.launch({ headless: true, ...(process.env.CHROME_PATH ? { executablePath: process.env.CHROME_PATH } : {}) });
    const layoutContext = await browser.newContext();
    const page = await installFixture(layoutContext);
    for (const [width, height] of [[1440, 1000], [768, 1000], [390, 1000], [390, 667]]) {
      await page.setViewportSize({ width, height });
      await page.goto(origin + '/login');
      await page.waitForFunction(() => document.querySelector('.login__card')?.getAnimations().some(animation => animation.animationName === 'login-surface-enter'));
      await settled(page);
      const geometry = await page.evaluate(() => {
        const rect = selector => document.querySelector(selector).getBoundingClientRect().toJSON();
        return { card: rect('.login__card'), art: rect('.login__brand'), submit: rect('.login__submit'),
          background: getComputedStyle(document.querySelector('.login__brand')).backgroundImage,
          creditTop: document.querySelector('center').getBoundingClientRect().top,
          loginBottom: document.querySelector('.login').getBoundingClientRect().bottom,
          scrollWidth: document.documentElement.scrollWidth };
      });
      assert.ok(geometry.scrollWidth <= width);
      assert.ok(geometry.creditTop >= geometry.loginBottom - 1);
      if (width === 1440) { assert.equal(geometry.card.width, 960); assert.equal(geometry.art.width, 480); assert.equal(geometry.card.height, 580); }
      if (width === 390) assert.equal(geometry.art.height, 174);
      if (height === 667) assert.ok(geometry.submit.bottom <= height - 65, `Direct mobile submit covered: ${geometry.submit.bottom}`);
      await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click({ trial: true });
      await page.screenshot({ path: path.join(output, `corrected-login-${width}x${height}.png`), fullPage: true });
      report.login.push({ width, height, ...geometry });
    }
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await page.waitForFunction(() => !document.querySelector('.login').getAnimations({ subtree: true }).some(animation => animation.playState === 'running'));
    await layoutContext.close();

    for (const mode of ['normal', 'duplicate-at-transition', 'reduced', 'unsupported', 'runtime-reduced']) {
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
      const page = await installFixture(context, { reduced: mode === 'reduced', unsupported: mode === 'unsupported', duplicateAttempt: mode === 'duplicate-at-transition' });
      let finishLogin;
      let requests = 0;
      await page.route('**/api/auth/login', async route => {
        requests++;
        // A duplicate would remain in flight across logout, reproducing the review finding.
        if (requests > 1) { await new Promise(() => {}); return; }
        await new Promise(resolve => { finishLogin = resolve; });
        await page.evaluate(() => {
          window.__authReleasedAt = performance.now();
          const observer = new MutationObserver(() => {
            if (document.querySelector('.app-shell')) { window.__workspaceMountedAfter = performance.now() - window.__authReleasedAt; observer.disconnect(); }
          });
          observer.observe(document.querySelector('#root'), { childList: true, subtree: true });
        });
        await route.fulfill({ json: { accessToken: token, fullName: 'Visual fixture', roles: ['Admin'], expiresAt: '2027-01-01T00:00:00Z' } });
      });
      await page.goto(origin + '/login');
      await page.getByLabel('Tên đăng nhập').fill('visual-fixture');
      await page.getByLabel('Mật khẩu', { exact: true }).fill('not-a-real-password');
      const submit = page.getByRole('button', { name: 'Đăng nhập', exact: true });
      await submit.click();
      assert.equal(await submit.isDisabled(), true);
      assert.equal(await page.locator('.app-shell').count(), 0, 'Protected content rendered before authentication');
      assert.ok(finishLogin);
      finishLogin();
      await page.locator('.app-shell').waitFor();
      if (mode === 'runtime-reduced') {
        await page.waitForFunction(() => window.__transitionNames.includes('login-surface-leave'));
        await page.emulateMedia({ reducedMotion: 'reduce' });
      }
      await page.evaluate(async () => { await window.__transitionFinished; });
      await settled(page);
      const transition = await page.evaluate(() => ({ calls: window.__transitionCalls, names: window.__transitionNames, mountDelay: window.__workspaceMountedAfter,
        duplicateAttempted: Boolean(window.__duplicateAttempted), submitLockedAtTransition: window.__submitLockedAtTransition }));
      assert.equal(requests, 1);
      if (mode === 'duplicate-at-transition') { assert.equal(transition.duplicateAttempted, true); assert.equal(transition.submitLockedAtTransition, true); }
      assert.ok(transition.mountDelay < 450, `Authentication was artificially delayed: ${transition.mountDelay}ms`);
      if (mode === 'normal') {
        assert.equal(transition.calls, 1);
        assert.ok(transition.names.includes('login-surface-leave'), 'Missing reference login exit animation');
        assert.ok(transition.names.includes('login-workspace-enter'), 'Missing incoming workspace animation');
      }
      if (mode === 'reduced' || mode === 'unsupported') assert.equal(transition.calls, 0);
      if (mode === 'runtime-reduced') assert.equal(await page.evaluate(() => document.getAnimations().filter(animation => animation.playState === 'running').length), 0);
      report.transitions.push({ mode, ...transition });
      for (const width of mode === 'normal' ? [1440, 768, 390] : []) {
        await page.setViewportSize({ width, height: 1000 });
        const labels = await page.locator('.dash-legend button>span').allTextContents();
        const counts = await page.locator('.dash-legend strong').allTextContents();
        assert.deepEqual(labels, ['Phần mềm', 'Kiểm thử', 'Thiết kế', 'Khác']);
        assert.deepEqual(counts, ['30', '20', '15', '35']);
        assert.equal(await page.locator('[data-segment]').count(), 4);
        assert.ok(await page.locator('[data-chart="departments"]').getAttribute('aria-label').then(label => label.includes('100 nhân sự')));
        await page.screenshot({ path: path.join(output, `corrected-dashboard-${width}.png`), fullPage: true });
        report.charts.push({ width, labels, counts });
      }
      await page.getByRole('button', { name: 'Đăng xuất', exact: true }).click();
      await page.getByRole('button', { name: 'Đăng nhập', exact: true }).waitFor();
      assert.equal(await page.evaluate(() => localStorage.getItem('hrms.token')), null);
      await context.close();
    }
    if (fs.existsSync(reference)) {
      const page = await browser.newPage({ viewport: { width: 1440, height: 1000 }, reducedMotion: 'reduce' });
      await page.goto(origin + '/reference');
      await page.evaluate(async () => { await document.fonts.ready; await showAuth(); });
      await page.screenshot({ path: path.join(output, 'reference-login-1440x1000.png') });
      await page.evaluate(() => hideAuth(false));
      await page.screenshot({ path: path.join(output, 'reference-dashboard-1440.png'), fullPage: true });
      await page.close();
    }
    assert.deepEqual(report.pageErrors, []);
    report.passed = true;
    console.log(JSON.stringify({ passed: true, loginViewports: report.login.length, authenticationMotionModes: report.transitions, chartViewports: report.charts.length, pageErrors: report.pageErrors.length, output }));
  } finally {
    fs.writeFileSync(path.join(output, 'visual-fidelity-results.json'), JSON.stringify(report, null, 2));
    if (browser) await browser.close();
    await new Promise(resolve => server.close(resolve));
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
