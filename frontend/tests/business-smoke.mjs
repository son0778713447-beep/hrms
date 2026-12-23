/** Browser smoke driver: receives a Playwright Page and explicit local fixture credentials.
 * No stored credentials, no database reset, and no production mutation.
 */
export async function businessSmoke(page, { baseUrl, accounts, screenshotDirectory }) {
  const origin = new URL(baseUrl);
  if (!["localhost", "127.0.0.1"].includes(origin.hostname)) throw new Error("This fixture smoke is local-only.");
  const results = [];
  const failures = [];
  const onResponse = response => {
    const url = new URL(response.url());
    if (url.origin === origin.origin && url.pathname.startsWith("/api/") && response.status() >= 400) failures.push(`${response.status()} ${url.pathname} (page ${new URL(page.url()).pathname})`);
  };
  page.on("response", onResponse);
  try {
  for (const account of accounts) {
    await page.goto(new URL("/login", origin).href);
    await page.evaluate(() => localStorage.removeItem("hrms.token"));
    await page.reload();
    await page.getByLabel("Tên đăng nhập").fill(account.userName);
    await page.getByLabel("Mật khẩu", { exact: true }).fill(account.password);
    await page.getByRole("button", { name: "Đăng nhập", exact: true }).click();
    await page.getByRole("button", { name: "Đăng xuất" }).waitFor();
    for (const width of [1440, 1280, 768, 390]) {
      await page.setViewportSize({ width, height: 900 });
      for (const route of account.routes) {
        await page.goto(new URL(route, origin).href);
        await page.locator(".page").waitFor();
        await page.locator(".ant-skeleton").first().waitFor({ state: "hidden" });
        await page.locator(".ant-spin-spinning").first().waitFor({ state: "hidden" });
        await page.waitForLoadState("networkidle");
        const dimensions = await page.evaluate(() => ({ viewport: innerWidth, scroll: document.documentElement.scrollWidth }));
        if (dimensions.scroll > dimensions.viewport) throw new Error(`${account.role} ${route} overflows at ${width}: ${dimensions.scroll}`);
        if (await page.getByText("Không kết nối được máy chủ", { exact: true }).count()) throw new Error(`${account.role} ${route}: API error`);
        results.push({ role: account.role, route, ...dimensions });
      }
      if (width === 390) {
        await page.getByRole("button", { name: "Mở điều hướng" }).click();
        await page.getByRole("dialog").waitFor();
        if (account.role === "Employee" && await page.getByRole("dialog").getByText("Người dùng", { exact: true }).count()) throw new Error("Employee sees admin navigation");
        await page.keyboard.press("Escape");
      }
      if (screenshotDirectory && (width === 1440 || width === 390)) await page.screenshot({ path: `${screenshotDirectory}/${account.role}-${width}.png`, fullPage: true });
    }
    await page.getByRole("button", { name: "Đăng xuất" }).click();
    await page.getByRole("button", { name: "Đăng nhập", exact: true }).waitFor();
  }
  if (failures.length) throw new Error(`Unexpected API failures: ${failures.join(", ")}`);
  return results;
  } finally { page.off("response", onResponse); }
}
