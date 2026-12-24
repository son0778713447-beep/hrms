import { describe, expect, it } from "vitest";
import { matchesSearch, normalizeSearchText } from "./search";

describe("search text normalization", () => {
  it("folds Vietnamese diacritics and đ", () => {
    expect(normalizeSearchText("Nguyễn Minh Anh")).toBe("nguyen minh anh");
    expect(normalizeSearchText("Đặng Thanh Tâm")).toBe("dang thanh tam");
    expect(normalizeSearchText("Kỹ thuật")).toBe("ky thuat");
  });

  it("matches regardless of case or accent", () => {
    expect(matchesSearch(["NV001 Nguyễn Minh Anh", "Kỹ thuật"], "nguyen minh")).toBe(true);
    expect(matchesSearch(["fictional-user", "Nguyễn Minh Anh", "fixture@example.test"], "nguyen")).toBe(true);
    expect(matchesSearch(["DA001", "Cổng dịch vụ nhân sự An Phát"], "cong dich vu")).toBe(true);
  });

  it("keeps empty queries as match-all and rejects misses", () => {
    expect(matchesSearch(["anything"], "  ")).toBe(true);
    expect(matchesSearch(["Nguyễn Minh Anh"], "zzzz")).toBe(false);
    expect(matchesSearch([null, undefined, ""], "x")).toBe(false);
  });
});
