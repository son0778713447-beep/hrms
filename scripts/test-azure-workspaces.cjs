// Build frontend first. Requires external playwright-core and Chrome; see deploy/README.md.
// Read-only browser regression: credentials come from the environment and are never logged.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright-core');

const routes = {
  Admin: ['/', '/employees', '/employees/bench', '/projects', '/allocations', '/suggestions', '/reports', '/profile', '/notifications', '/staffing', '/users'],
  ProjectManager: ['/', '/employees', '/projects', '/allocations', '/suggestions', '/reports', '/profile', '/notifications', '/staffing'],
  Employee: ['/', '/projects', '/reports', '/profile', '/notifications'],
};
const output = path.resolve(process.env.HRMS_BROWSER_OUTPUT || 'artifacts/azure-browser');
const dist = path.resolve(__dirname, '../frontend/dist');
const results = [];
let server;

async function startLocalServer() {
  const api = new URL(process.env.HRMS_BROWSER_API_URL || 'http://127.0.0.1:5093');
  assert.ok(['localhost', '127.0.0.1'].includes(api.hostname), 'Local fixture must use a local API');
  server = http.createServer((req, res) => {
    const pathname = new URL(req.url, 'http://localhost').pathname;
    if (pathname.startsWith('/api/')) {
      const proxy = http.request(new URL(req.url, api), { method: req.method, headers: { ...req.headers, host: api.host } }, upstream => {
        res.writeHead(upstream.statusCode, upstream.headers);
        upstream.pipe(res);
      });
      proxy.on('error', () => res.writeHead(502).end());
      req.pipe(proxy);
      return;
    }
    const file = pathname.startsWith('/assets/') ? path.resolve(dist, '.' + pathname) : path.join(dist, 'index.html');
    if (!file.startsWith(dist + path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile()) {
      res.writeHead(404).end(); return;
    }
    res.setHeader('Content-Type', file.endsWith('.css') ? 'text/css' : file.endsWith('.js') ? 'text/javascript' : 'text/html; charset=utf-8');
    fs.createReadStream(file).pipe(res);
  });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  return `http://127.0.0.1:${server.address().port}`;
}

async function settle(page) {
  await page.locator('.page').waitFor();
  await page.locator('.ant-skeleton, .ant-spin-spinning').first().waitFor({ state: 'hidden' });
  await page.waitForLoadState('networkidle');
  await page.waitForFunction(() => !document.querySelector('.workspace-motion')?.getAnimations({ subtree: true })
    .some(a => a.playState === 'running' && a.effect?.getTiming().iterations !== Infinity));
}

async function login(page, baseUrl, account) {
  await page.goto(`${baseUrl}/login`);
  await page.getByLabel('Tên đăng nhập').fill(account.userName);
  await page.getByLabel('Mật khẩu', { exact: true }).fill(account.password);
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await page.getByRole('button', { name: 'Đăng xuất', exact: true }).waitFor();
  const welcome = page.getByRole('dialog');
  await welcome.waitFor();
  await page.getByRole('button', { name: 'Tiếp tục', exact: true }).click();
  await welcome.waitFor({ state: 'hidden' });
  await settle(page);
}

async function checkLayout(page, role, route, width) {
  const measurement = await page.evaluate(() => {
    const visible = element => element.getClientRects().length && !element.closest('[aria-hidden="true"], .ant-table-measure-row');
    const textSizes = selector => [...document.querySelectorAll(selector)].filter(visible).flatMap(element => {
      const hasText = [...element.childNodes].some(node => node.nodeType === Node.TEXT_NODE && node.textContent.trim());
      return hasText ? [{ text: element.textContent.trim().slice(0, 45), size: parseFloat(getComputedStyle(element).fontSize) }] : [];
    });
    return {
      viewport: innerWidth, scrollWidth: document.documentElement.scrollWidth,
      bodySize: parseFloat(getComputedStyle(document.body).fontSize),
      data: textSizes('.ant-table-tbody td, .ant-table-tbody td *, .ant-table-thead th, .ant-table-thead th *'),
      navigation: textSizes('.nav .ant-menu-title-content'),
      titleSize: parseFloat(getComputedStyle(document.querySelector('.page__title')).fontSize),
    };
  });
  assert.ok(measurement.scrollWidth <= width + 1, `${role} ${route} overflows at ${width}: ${measurement.scrollWidth}`);
  assert.ok(measurement.bodySize >= 14, `${role} ${route}: body text is too small`);
  assert.ok(measurement.titleSize >= 25, `${role} ${route}: heading is too small at ${width}`);
  const small = measurement.data.filter(d => d.size < 14);
  assert.deepEqual(small, [], `${role} ${route}: table data below 14px at ${width}`);
  assert.ok(measurement.navigation.every(d => d.size >= 15), `${role} ${route}: navigation below 15px`);
  results.push({ role, route, width, bodySize: measurement.bodySize, minimumTableSize: measurement.data.length ? Math.min(...measurement.data.map(d => d.size)) : null });
}

async function checkOverview(page, verifyApi = true) {
  await page.locator('.kpi-grid article').first().waitFor();
  assert.equal(await page.locator('.kpi-grid article').count(), 4);
  assert.equal(await page.locator('main table, #main-content table').count(), 0);
  await page.waitForFunction(() => [...document.querySelectorAll('.animated-number')].every(node => node.firstElementChild.textContent === node.lastElementChild.textContent));
  const geometry = await page.locator('[data-chart]').evaluateAll(nodes => nodes.map(node => node.outerHTML));
  assert.ok(!geometry.join('').match(/NaN|Infinity/), 'Non-finite chart geometry');
  if (verifyApi) {
    const actual = await page.evaluate(async () => {
      const url = performance.getEntriesByType('resource').map(entry => entry.name).filter(name => name.includes('/api/dashboard/summary?')).at(-1);
      if (!url) throw new Error('Dashboard did not query its API');
      const response = await fetch(url, { headers: { Authorization: `Bearer ${localStorage.getItem('hrms.token')}` } });
      if (!response.ok) throw new Error(`Dashboard verification returned ${response.status}`);
      const data = await response.json();
      return data.kpis;
    });
    const visible = await page.locator('.kpi__value .animated-number > [aria-hidden="true"]').allTextContents();
    assert.deepEqual(visible, [actual.totalEmployees, actual.activeProjects, actual.overloaded, actual.avgUtilization].map((value, index) =>
      Number(value).toLocaleString('vi-VN', { minimumFractionDigits: index === 3 ? 1 : 0, maximumFractionDigits: index === 3 ? 1 : 0 })), 'KPI values must match the actual scoped API, not preview constants');
  }
}

async function checkOverviewStates(browser, baseUrl, account) {
  const context = await browser.newContext({ viewport: { width: 390, height: 900 }, reducedMotion: 'reduce' });
  const page = await context.newPage();
  try {
    await login(page, baseUrl, account);
    const fixture = { calculatedAt: new Date().toISOString(), range: { from: '2026-12-01', to: '2026-12-31' },
      kpis: { totalEmployees: 0, activeProjects: 0, overloaded: 0, avgUtilization: 0 },
      byDepartment: [], topOverloaded: [], projectsShortOfPeople: [], loadDistribution: { normal: 0, warning: 0, overload: 0 } };
    let state = 'empty';
    await page.route('**/api/dashboard/summary?*', route => route.fulfill({ status: state === 'error' ? 503 : 200, contentType: 'application/json',
      body: JSON.stringify(state === 'error' ? { title: 'Fixture API unavailable' } : { ...fixture, kpis: { ...fixture.kpis, avgUtilization: state === 'overload' ? 125 : 0 } }) }));
    await page.reload();
    await page.getByText('Chưa có dữ liệu phòng ban', { exact: true }).waitFor();
    assert.equal(await page.locator('[data-segment]').count(), 0);
    await checkOverview(page, false);
    await page.screenshot({ path: path.join(output, 'fixture-empty-mobile.png'), fullPage: true });
    state = 'overload'; await page.reload();
    await page.getByText('Vượt năng lực khả dụng — cần xem lại phân công.', { exact: true }).waitFor();
    await checkOverview(page, false);
    assert.equal(await page.locator('[data-gauge-fill]').getAttribute('stroke-dasharray'), '100 100');
    assert.match(await page.locator('[data-chart="utilization"]').getAttribute('aria-label'), /125%/);
    await page.screenshot({ path: path.join(output, 'fixture-overload-mobile.png'), fullPage: true });
    state = 'error'; await page.reload();
    await page.getByText('Không tải được số liệu', { exact: true }).waitFor();
    assert.equal(await page.locator('.kpi-grid article').count(), 0, 'API failure must not show stale values as current');
    await page.screenshot({ path: path.join(output, 'fixture-error-mobile.png'), fullPage: true });
    state = 'empty'; await page.getByRole('button', { name: 'Thử lại', exact: true }).click();
    await page.getByText('Chưa có dữ liệu phòng ban', { exact: true }).waitFor();
  } finally { await context.close(); }
}

async function checkMotionAndKeyboard(page, baseUrl, role) {
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto(`${baseUrl}/`);
  await settle(page);
  await page.locator('.skip-link').focus();
  await page.keyboard.press('Enter');
  assert.equal(await page.evaluate(() => document.activeElement.id), 'main-content', 'Skip link must move keyboard focus');
  for (const label of ['Dự án', 'Báo cáo', 'Tổng quan']) {
    await page.locator('.nav').getByRole('menuitem', { name: label, exact: true }).focus();
    await page.keyboard.press('Enter');
    await page.waitForFunction(() => document.querySelector('.workspace-motion')?.getAnimations().some(a => a.playState === 'running'));
  }
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.waitForFunction(() => !document.querySelector('.workspace-motion')?.getAnimations({ subtree: true }).some(a => a.playState === 'running'));
  await checkOverview(page);
  const refresh = page.getByRole('button', { name: 'Làm mới', exact: true });
  await refresh.hover();
  await page.mouse.down();
  assert.equal(await refresh.evaluate(node => getComputedStyle(node).transform), 'none', 'Click must not scale controls');
  await page.mouse.up();
  assert.equal(await page.locator('.ant-wave, .ripple, .click-flash').count(), 0, 'Click effect was created');
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  if (role !== 'Employee') {
    await page.goto(`${baseUrl}/employees`);
    await settle(page);
    const search = page.getByRole('textbox', { name: 'Tìm nhân viên' });
    await search.fill('no-such-fictional-person');
    await page.locator('.ant-table-placeholder').waitFor();
    await search.fill('');
    await settle(page);
    assert.equal(await search.evaluate(node => node === document.activeElement), true, 'Filtering must preserve focus');
    const next = page.locator('.ant-pagination-next:not(.ant-pagination-disabled) button');
    if (await next.count()) { await next.click(); await settle(page); }
  }
  await page.setViewportSize({ width: 390, height: 900 });
  const toggle = page.getByRole('button', { name: 'Mở điều hướng' });
  await toggle.click();
  const drawer = page.getByRole('dialog');
  await drawer.waitFor();
  assert.equal(await drawer.getByRole('menuitem', { name: 'Người dùng', exact: true }).count(), role === 'Admin' ? 1 : 0);
  assert.equal(await drawer.getByRole('menuitem', { name: 'Phân công', exact: true }).count(), role === 'Employee' ? 0 : 1);
  await page.keyboard.press('Escape');
  await drawer.waitFor({ state: 'hidden' });
  await page.waitForFunction(() => document.activeElement?.getAttribute('aria-label') === 'Mở điều hướng');
}

async function checkForms(page, baseUrl, role) {
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto(`${baseUrl}/projects`);
  await settle(page);
  const create = page.getByRole('button', { name: 'Tạo dự án', exact: true });
  assert.equal(await create.count(), role === 'Employee' ? 0 : 1);
  if (role !== 'Employee') {
    await create.click();
    const modal = page.getByRole('dialog');
    await modal.waitFor();
    await modal.getByRole('button', { name: 'Lưu dự án', exact: true }).click();
    await page.locator('.ant-form-item-explain-error').first().waitFor();
    await page.keyboard.press('Escape');
    await modal.waitFor({ state: 'hidden' });
    const history = page.getByRole('button', { name: 'Lịch sử', exact: true }).first();
    if (await history.count()) {
      await history.click(); await page.getByRole('dialog').waitFor();
      assert.equal(await page.getByRole('dialog').getByRole('button', { name: /Lưu|Xóa/ }).count(), 0);
      await page.keyboard.press('Escape');
    }
    await page.goto(`${baseUrl}/employees`); await settle(page);
    assert.equal(await page.getByRole('button', { name: 'Thêm nhân viên', exact: true }).count(), role === 'Admin' ? 1 : 0);
  }
  if (role === 'Admin') {
    await page.goto(`${baseUrl}/users`); await settle(page);
    await page.evaluate(() => {
      window.__rowEntrances = 0;
      const animate = Element.prototype.animate;
      Element.prototype.animate = function (...args) {
        if (this.matches('.ant-table-row')) window.__rowEntrances++;
        return animate.apply(this, args);
      };
      window.__clickWaves = 0;
      new MutationObserver(changes => {
        for (const change of changes) for (const node of change.addedNodes) {
          if (node.nodeType === Node.ELEMENT_NODE && (node.matches('.ant-wave') || node.querySelector('.ant-wave'))) window.__clickWaves++;
        }
      }).observe(document.body, { childList: true, subtree: true });
    });
    const enabledRole = page.locator('.ant-table-row .ant-select:not(.ant-select-disabled) input[role="combobox"]').first();
    if (await enabledRole.count()) {
      await enabledRole.focus();
      await page.getByRole('button', { name: 'Làm mới', exact: true }).focus();
      await page.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
      assert.equal(await page.evaluate(() => window.__rowEntrances), 0, 'Focusing a role control must not replay unchanged row entrances');
    }
    const enabledLock = page.locator('.ant-table-row button:not([disabled])').filter({ hasText: /^Khóa$/ }).first();
    if (await enabledLock.count()) {
      await enabledLock.click();
      await page.getByRole('dialog').waitFor();
      await page.getByRole('button', { name: 'Hủy', exact: true }).click();
      await page.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
      assert.equal(await page.evaluate(() => window.__clickWaves), 0, 'Confirmation dialogs must not create click waves');
    }
  }
}

async function checkProjectStaffing(page, baseUrl, role) {
  await page.goto(`${baseUrl}/projects`);
  await settle(page);
  const tabs = page.getByRole('navigation', { name: 'Quản lý dự án' });
  if (role === 'Employee') {
    assert.equal(await tabs.count(), 0);
    return;
  }

  const projectRequirements = page.getByRole('button', { name: /^(\d+ kỹ năng|Đặt yêu cầu kỹ năng)$/ }).first();
  await projectRequirements.focus();
  await page.keyboard.press('Enter');
  const projectDialog = page.getByRole('dialog', { name: /Yêu cầu kỹ năng/ });
  await projectDialog.getByRole('button', { name: 'Thêm yêu cầu', exact: true }).waitFor();
  await page.keyboard.press('Escape');
  await projectDialog.waitFor({ state: 'hidden' });
  assert.equal(await projectRequirements.evaluate(node => node === document.activeElement), true, 'Closing from Projects must restore focus');

  await tabs.getByRole('link', { name: 'Nhu cầu nhân sự' }).click();
  await settle(page);
  const details = page.locator('.need-detail');
  await details.waitFor();
  const search = page.getByRole('textbox', { name: 'Tìm dự án' });
  await search.fill('zz-no-matching-project-zz');
  await page.getByText('Không có dự án khớp bộ lọc').waitFor();
  await page.getByRole('button', { name: 'Xóa bộ lọc' }).click();
  assert.equal(await search.inputValue(), '');
  assert.equal(await details.count(), 1);

  // Exercise a skill shortcut when live demo data has a shortage.
  const gap = page.getByRole('group', { name: 'Lọc nhu cầu' }).getByRole('button', { name: 'Thiếu kỹ năng', exact: false });
  const hasGap = !(/\b0$/.test(await gap.innerText()));
  if (hasGap) await gap.click();
  await details.waitFor();
  for (const width of [1440, 1280, 768, 390]) {
    await page.setViewportSize({ width, height: 900 });
    assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `Staffing overflows at ${width}px`);
    await page.waitForFunction(() => !document.querySelector('.staffing')?.getAnimations({ subtree: true }).some(a => a.playState === 'running'));
    if (role === 'Admin') await page.screenshot({ path: path.join(output, `${role}-${width}-staffing.png`), fullPage: true });
  }

  const editRequirements = details.getByRole('button', { name: /^(Sửa|Đặt) yêu cầu$/ });
  await editRequirements.click();
  const dialog = page.getByRole('dialog', { name: /Yêu cầu kỹ năng/ });
  await dialog.getByRole('button', { name: 'Thêm yêu cầu', exact: true }).click();
  await dialog.getByText('Chọn kỹ năng và nhập số người cần.').first().waitFor();
  const save = dialog.getByRole('button', { name: 'Lưu yêu cầu', exact: true });
  await save.click({ trial: true });
  if (role === 'Admin') await page.screenshot({ path: path.join(output, 'Admin-390-requirements.png') });
  await page.keyboard.press('Escape');
  await dialog.waitFor({ state: 'hidden' });
  assert.equal(await editRequirements.evaluate(node => node === document.activeElement), true, 'Closing the requirements dialog must restore focus to its launcher');

  const find = hasGap ? details.getByRole('link', { name: /Tìm người có kỹ năng/ }).first()
    : details.getByRole('link', { name: 'Tìm ứng viên cho dự án' });
  const target = new URL(await find.getAttribute('href'), baseUrl);
  assert.ok(target.searchParams.get('projectId'));
  if (hasGap) assert.ok(target.searchParams.get('skillId'));
  await find.click();
  await page.waitForURL(target.href);
  await page.getByRole('button', { name: 'Xem gợi ý' }).click();
  await settle(page);
  assert.equal(await page.getByText('Chưa có kết quả gợi ý').count(), 0, 'The selected project must be searchable');
  assert.equal(await page.getByText('Không tải được danh sách gợi ý').count(), 0);
  if (hasGap) {
    const requests = await page.evaluate(() => performance.getEntriesByType('resource').map(entry => entry.name));
    assert.ok(requests.some(request => new URL(request).searchParams.getAll('requiredSkillIds').includes(target.searchParams.get('skillId'))), 'The selected skill must reach the candidate query');
  }
}

async function main() {
  const accounts = JSON.parse(process.env.HRMS_BROWSER_ACCOUNTS || '[]');
  for (const role of Object.keys(routes)) assert.ok(accounts.some(account => account.role === role && account.userName && account.password), `Missing external ${role} account`);
  const baseUrl = (process.env.HRMS_BROWSER_BASE_URL || await startLocalServer()).replace(/\/$/, '');
  const origin = new URL(baseUrl);
  assert.ok(origin.protocol === 'https:' || ['127.0.0.1', 'localhost'].includes(origin.hostname), 'Remote login requires HTTPS');
  fs.mkdirSync(output, { recursive: true });
  const browser = await chromium.launch({ headless: true, ...(process.env.CHROME_PATH ? { executablePath: process.env.CHROME_PATH } : {}) });
  try {
    for (const account of accounts) {
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
      const page = await context.newPage();
      const failures = [];
      page.on('pageerror', error => failures.push(error.message));
      page.on('response', response => {
        const url = new URL(response.url());
        if (url.origin === origin.origin && (url.pathname.startsWith('/api/') || url.pathname.startsWith('/assets/')) && response.status() >= 400) failures.push(`${response.status()} ${url.pathname}`);
      });
      page.on('request', request => {
        const url = new URL(request.url());
        if (url.origin === origin.origin && url.pathname.startsWith('/api/') && !['GET', 'HEAD'].includes(request.method()) && url.pathname !== '/api/auth/login') failures.push(`Unexpected write: ${request.method()} ${url.pathname}`);
      });
      await login(page, baseUrl, account);
      for (const width of [1440, 768, 390]) {
        await page.setViewportSize({ width, height: 1000 });
        for (const route of routes[account.role]) {
          await page.goto(baseUrl + route); await settle(page);
          await checkLayout(page, account.role, route, width);
          if (route === '/') await checkOverview(page);
          if (['/', '/employees', '/projects'].includes(route)) await page.screenshot({ path: path.join(output, `${account.role}-${width}-${route === '/' ? 'overview' : route.slice(1)}.png`), fullPage: true });
        }
      }
      await checkMotionAndKeyboard(page, baseUrl, account.role);
      await checkForms(page, baseUrl, account.role);
      await checkProjectStaffing(page, baseUrl, account.role);
      await page.getByRole('button', { name: 'Đăng xuất', exact: true }).click();
      await page.getByRole('button', { name: 'Đăng nhập', exact: true }).waitFor();
      assert.equal(await page.evaluate(() => localStorage.getItem('hrms.token')), null);
      assert.deepEqual(failures, [], `${account.role}: browser/API/asset regression`);
      await context.close();
      console.log(`${account.role}: route/layout, real-data counters, motion/reduced-motion, keyboard, form boundaries, project staffing and logout passed`);
    }
    await checkOverviewStates(browser, baseUrl, accounts.find(account => account.role === 'Admin'));
    fs.writeFileSync(path.join(output, 'results.json'), JSON.stringify({ baseUrl, checks: results.length, results }, null, 2));
    console.log(`Passed ${results.length} role/route/viewport checks; screenshots and measurements: ${output}`);
  } finally { await browser.close(); }
}

main().catch(error => {
  let message = String(error.stack || error);
  for (const account of JSON.parse(process.env.HRMS_BROWSER_ACCOUNTS || '[]')) {
    if (account.password) message = message.replaceAll(account.password, '[REDACTED]');
  }
  console.error(message); process.exitCode = 1;
}).finally(async () => {
  if (server) await new Promise(resolve => server.close(resolve));
});
