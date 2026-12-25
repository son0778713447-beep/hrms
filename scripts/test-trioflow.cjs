// Local Chrome checks for the built SPA. No live credentials, external requests or writes.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright-core');
const dist = path.resolve(__dirname, '../frontend/dist');
const output = process.env.HRMS_BROWSER_OUTPUT;
const origin = 'http://127.0.0.1:48081';
const dashboard = {
  calculatedAt: '2026-12-23T08:00:00Z', range: { from: '2026-12-01', to: '2026-12-31' },
  kpis: { totalEmployees: 12, activeProjects: 2, overloaded: 0, avgUtilization: 75 },
  loadDistribution: { normal: 10, warning: 2, overload: 0 },
  byDepartment: [{ departmentName: 'Thiết kế', employees: 12, avgUtilization: 75 }],
  projectsShortOfPeople: [], topOverloaded: [],
};
const account = { sub: 'local', unique_name: 'Nguyễn Minh Anh', role: 'Admin', exp: Math.ceil(Date.now() / 1000) + 600 };
const accessToken = `fixture.${Buffer.from(JSON.stringify(account)).toString('base64url')}.fixture`;
const errors = [];

async function fixture(browser, width, height) {
  const page = await browser.newPage({ viewport: { width, height } });
  page.setDefaultTimeout(5000);
  page.on('pageerror', err => errors.push(err.message));
  await page.route('**/*', route => {
    const url = new URL(route.request().url());
    if (url.origin !== origin) return route.abort();
    if (url.pathname === '/api/auth/login') return route.fulfill({ json: { accessToken } });
    if (url.pathname === '/api/dashboard/summary') return route.fulfill({ json: dashboard });
    if (url.pathname === '/api/proj/projects') return route.fulfill({ json: [] });
    if (url.pathname.startsWith('/api/')) return route.fulfill({ status: 404 });
    if (route.request().resourceType() === 'document') return route.fulfill({ contentType: 'text/html; charset=utf-8',
      body: fs.readFileSync(path.join(dist, 'index.html'), 'utf8') + '<center>Provider credit</center>' +
        '<aside style="position:fixed;inset:auto 0 0;height:65px;background:#333;z-index:2147483647">Provider slot</aside>' });
    const file = path.resolve(dist, '.' + url.pathname);
    return file.startsWith(dist + path.sep) && fs.existsSync(file) ? route.fulfill({ path: file }) : route.abort();
  });
  await page.addInitScript(() => {
    const start = document.startViewTransition.bind(document);
    window.scenes = [];
    document.startViewTransition = options => {
      const transition = start(options);
      window.sceneDone = transition.finished;
      transition.ready.then(() => window.scenes.push(document.getAnimations().map(a => ({
        name: a.animationName, pseudo: a.effect.pseudoElement,
        duration: Math.round(a.effect.getTiming().duration),
      })).filter(a => a.pseudo || a.name?.includes('transition-group'))), () => window.scenes.push('skipped'));
      return transition;
    };
  });
  await page.goto(origin + '/login');
  await page.getByLabel('Tên đăng nhập').fill('local');
  await page.getByLabel('Mật khẩu', { exact: true }).fill('local-only');
  return page;
}

const finish = page => page.evaluate(() => window.sceneDone);
async function capture(page, name) {
  if (output) await page.screenshot({ path: path.join(output, `trioflow-${name}.png`) });
}

async function authentication(browser, width, height) {
  const page = await fixture(browser, width, height);
  const submit = page.getByRole('button', { name: 'Đăng nhập', exact: true });
  await page.locator('.login__card').evaluate(el => Promise.all(el.getAnimations().map(a => a.finished)));
  assert.ok((await submit.boundingBox()).y + (await submit.boundingBox()).height <= height - 65);
  const art = page.locator('.login__art');
  const layers = await art.evaluate(el => [...el.querySelectorAll('*')].filter(child => {
    const style = getComputedStyle(child);
    return style.transformStyle === 'preserve-3d' && style.transform.startsWith('matrix3d(');
  }).length);
  assert.ok(layers >= 3, 'Login illustration has no moving perspective layers');
  if (width > 1000) {
    const tilt = page.locator('.flow-tilt');
    const before = await tilt.evaluate(el => getComputedStyle(el).transform);
    await page.mouse.move(width - 12, 40);
    await page.waitForFunction(value => getComputedStyle(document.querySelector('.flow-tilt')).transform !== value, before);
  }
  await capture(page, `login-${width}`);
  await page.route('**/api/auth/login', route => route.fulfill({ status: 401, json: { title: 'Rejected' } }), { times: 1 });
  const popup = page.getByRole('dialog');
  async function centered(title, state) {
    await page.getByText(title, { exact: true }).waitFor();
    assert.equal(await popup.count(), 1, `Missing ${state} dialog`);
    await popup.evaluate(async el => {
      const finite = el.getAnimations({ subtree: true }).filter(a => {
        const timing = a.effect.getComputedTiming();
        return timing.iterations !== Infinity && timing.duration < 1100;
      });
      await Promise.all(finite.map(a => a.finished.catch(() => {})));
    });
    const rect = await popup.boundingBox();
    assert.ok(Math.abs(rect.y + rect.height / 2 - height / 2) < 50 && Math.abs(rect.x + rect.width / 2 - width / 2) < 12, JSON.stringify(rect));
    assert.ok(rect.y + rect.height < height - 65 && rect.width < width);
    assert.ok(await popup.evaluate(el => el.contains(document.activeElement)), 'Focus should be inside feedback');
    await capture(page, `${state}-${width}`);
  }
  await submit.click();
  await centered('Đăng nhập không thành công', 'error');
  await page.keyboard.press('Escape');
  await popup.waitFor({ state: 'hidden' });
  assert.equal(await page.evaluate(() => document.activeElement.name), 'password');
  await page.keyboard.press('Enter');
  await page.locator('.dash-grid').waitFor();
  await finish(page);
  await centered('Đăng nhập thành công', 'in');
  assert.equal(await popup.evaluate(el => el.classList.contains('auth-notice--in')), true);
  assert.equal((await popup.locator('.auth-brand').textContent())?.trim(), 'TrioFlow');
  assert.equal(await popup.locator('.auth-confetti i').count(), 8);
  await page.getByRole('button', { name: 'Tiếp tục', exact: true }).click();
  await popup.waitFor({ state: 'hidden' });
  await page.getByRole('button', { name: 'Đăng xuất', exact: true }).click();
  await page.locator('.login__card').waitFor();
  assert.equal(await page.locator('.app-shell').count(), 0);
  await centered('Đăng xuất thành công', 'out');
  assert.equal(await popup.evaluate(el => el.classList.contains('auth-notice--out')), true);
  await page.getByRole('button', { name: 'Đăng nhập lại', exact: true }).click();
  await popup.waitFor({ state: 'hidden' });
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.waitForFunction(() => document.querySelector('.login').getAnimations({ subtree: true }).length === 0);
  assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
  await page.close();
  console.log(`PASS: ${width}x${height} 3D, error and keyboard retry, styled login/logout success popups, reduced motion`);
}
async function navigation(browser) {
  const page = await fixture(browser, 1440, 1000);
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await page.locator('.dash-grid').waitFor();
  await finish(page);
  await page.getByRole('dialog').waitFor();
  await page.getByRole('button', { name: 'Tiếp tục', exact: true }).click();
  await page.getByRole('dialog').waitFor({ state: 'hidden' });
  const menu = name => page.getByRole('menuitem', { name, exact: true });
  const go = async (name, to, reduced = false) => {
    const before = await page.evaluate(() => window.scenes.length);
    await menu(name).click();
    await page.waitForURL(origin + to);
    await finish(page);
    const scenes = await page.evaluate(() => window.scenes);
    if (reduced) return assert.equal(scenes.length, before, 'Reduced motion should switch pages directly');
    assert.equal(scenes.length, before + 1, 'No new page transition after clicking ' + name);
    const scene = scenes.at(-1);
    assert.ok(Array.isArray(scene), 'Browser skipped the scene');
    const durations = ['old(tf-page)', 'new(tf-page)', 'group(tf-selection)'].map(part =>
      scene.find(a => a.pseudo?.endsWith(part))?.duration);
    assert.deepEqual(durations, [160, 340, 300], JSON.stringify(scene));
    assert.ok(!scene.some(a => a.name === 'login-workspace-enter'), 'Login should not replay between pages');
  };
  await go('Dự án', '/projects');
  await go('Tổng quan', '/');
  await page.getByRole('button', { name: 'Số người' }).click();
  await page.getByText('12', { exact: true }).first().waitFor();
  await page.getByRole('button', { name: 'Xem chi tiết', exact: true }).click();
  await page.getByRole('dialog').waitFor();
  await page.keyboard.press('Escape');
  await page.getByRole('dialog').waitFor({ state: 'hidden' });
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await go('Dự án', '/projects', true);
  await page.setViewportSize({ width: 390, height: 667 });
  await page.getByRole('button', { name: 'Mở điều hướng' }).click();
  await go('Tổng quan', '/', true);
  await page.locator('.dash-grid').waitFor();
  assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
  await page.close();
  console.log('PASS: desktop menu and page snapshots 160/340/300ms, dashboard drawer, mobile and reduced motion');
}

(async () => {
  if (output) fs.mkdirSync(output, { recursive: true });
  const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
  try {
    for (const [w,h] of [[1440, 960],[768, 900],[390,667]]) await authentication(browser, w, h);
    await navigation(browser);
    assert.deepEqual(errors, []);
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
