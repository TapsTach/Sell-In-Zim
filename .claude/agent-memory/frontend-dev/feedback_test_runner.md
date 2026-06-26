---
name: test-runner-use-npm-test
description: Run frontend tests with `npm test` (ng test), never `npx vitest run` directly
metadata:
  type: feedback
---

Always run frontend tests via `npm test` (which runs `ng test`) inside `frontend/`. Do NOT invoke
`npx vitest run` directly.

**Why:** `ng test` sets up the Angular builder's JIT compiler + test bootstrap. Invoking vitest
directly fails with "JIT compilation failed for service [class BrowserXhr] ... '@angular/compiler'
is not available" because the Angular linker/JIT fallback isn't wired up outside the ng builder.

**How to apply:** When asked to run or filter tests, use `npm test`. There's no clean per-file
filter through `ng test` from the CLI here; running the whole suite is fast (~3s, ~38 tests) so
just run all of them and read the output.
