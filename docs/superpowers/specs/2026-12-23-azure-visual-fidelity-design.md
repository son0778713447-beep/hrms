# Azure visual fidelity correction

The user rejected the deployed appearance: the department ring is crowded and the login layout/transition do not match the selected prototype. Functional checks are not visual acceptance. Resume implementation locally; do not merge or redeploy the rejected appearance as accepted.

## Reference and approach

Use the existing `.superpowers/brainstorm/1821-1797990079/content/azure-readable-workspaces.html` and its `azure-expressive-motion.html` enhancement as the visual authority, not a new design. The user has explicitly requested continuing without more questions. Restore that appearance in the existing React components rather than replacing the working app with static HTML. Recoloring the old dark full-screen login would retain the wrong composition; copying the mock login delays/fake identity would break real authentication.

- Login: pale-cyan canvas, centered white 960px two-panel card, 20px corners, bright blue gradient artwork with the reference wordmark, orbit and “Mỗi kết nối. Một cơ hội mới.” headline. White form uses “Bắt đầu ngày mới.” and real account/password inputs. Preserve labels, validation, password reveal, actual pending/error states and redirect behavior. No feature tiles, hexagonal logo or dark full-screen marketing panel.
- Desktop card is about 580px tall; mobile stacks a compact 174px artwork header above the form. At 390x667 the normal submit must be directly reachable without scrolling through a tall marketing section; errors may expand normal document flow. Body/input text at least 14px, auxiliary text at least 12px; no truncation of field/server errors.
- Motion: reproduce the card's translate/scale entrance and upward/scale fade when real login succeeds, with an incoming workspace transition. Use existing CSS/browser View Transitions through the data router; no dependency, fake delay, retained protected content, click ripple or press-scale. Unsupported browsers navigate normally. Reduced motion, including runtime changes, disables decorative motion; routing/authentication never waits for animation.
- Department composition: maximum four slices and legend rows. With more than four positive finite department populations, show the three largest and one explicitly labeled “Khác” equal to all remaining populations. Preserve the exact population total; sort descending, break ties by name, keep four or fewer ungrouped. State the grouping in the note and retain the authorized detail link. Keep four aggregate KPIs and two charts, real scoped data only.
- Keep the reference's compact balanced chart cards. Long department names wrap in the legend without squeezing the ring or extending the card into a long directory.
- Preserve routes/permissions/CRUD/backend/DB/TLS and all mandatory Somee ads. Keep `#root { min-height: 100%; }`, no second ad loader. Preview and visually compare the running app with the reference before any further deployment.

## Verification

TDD for many-department aggregation, exact totals/order, small/empty data and login validation/pending/error/redirect. Built-SPA browser checks at 1440x1000, 768x1000, 390x1000 and 390x667 compare login proportions/gradient/card, verify entrance and successful transition without delaying auth, runtime reduced motion, no click effects and long-error/provider-credit separation. Inspect actual before/reference/after screenshots. Existing frontend suite/build/lint and modal/workspace regressions must still pass; no new hosted write or physical-phone claims.
