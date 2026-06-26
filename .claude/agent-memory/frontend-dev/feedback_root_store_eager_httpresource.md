---
name: root-store-eager-httpresource
description: When a component injects a providedIn-root signal store whose api has an always-on list httpResource, that GET fires in tests and must be drained
metadata:
  type: feedback
---

When a routed component injects a `providedIn: 'root'` signal store (e.g. `SalesStore`) whose
`*-api.ts` declares a list `httpResource` with a URL builder that returns a real URL even with no
filters set, that GET fires as soon as the store is first constructed in the test injector. The
component spec then fails `httpMock.verify()` with "Expected no open requests, found 1: GET /api/...".

**Why:** httpResource is eager. A list resource like `() => query ? '/api/sales?'+query : '/api/sales'`
always returns a URL (unlike a detail resource keyed on a nullable id that returns `undefined` when
idle). Product-search style resources that return `undefined` for empty terms do NOT fire and are fine.

**How to apply:** In the component spec, after `fixture.detectChanges()`, drain the eager list call
before asserting/verify: `httpMock.match('/api/sales').forEach((req) => req.flush([]));` then
`await fixture.whenStable()`. Order stays: detectChanges -> flush -> whenStable (see
[[test-runner-use-npm-test]] and the zoneless+httpResource gotcha).

**`match(path)` vs query strings (important):** `httpMock.match('/api/x')` matches the bare path ONLY
when the request has no query string; a request like `/api/x?foo=bar` will NOT match the plain
string `/api/x` and stays open, hanging `whenStable()` and failing `verify()`. For resources whose
URL always carries query params (e.g. a top-selling resource that sets `?rankBy=Quantity&top=10`),
drain with a predicate: `httpMock.match((req) => req.url.startsWith('/api/x')).forEach((r) => r.flush(...))`.
The Reports feature is the canonical case: its root ReportsStore holds FIVE eager httpResources, so a
spec for any one report screen must flush its own resource AND drain the other four
(sales-by-payment-method, inventory-on-hand, low-stock by bare path; top-selling by startsWith predicate).
