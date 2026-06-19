---
paths:
  - "frontend/**"
---

# Frontend: Angular 22 Modern Patterns

Follow the official Angular AI guidance (https://angular.dev/ai/develop-with-ai). The rules
below are mandatory for all code under `frontend/`.

## Reactivity — signals only

- `signal()` for local state, `computed()` for derived state, `linkedSignal()` for resettable
  derived state. Use `effect()` sparingly (sync-to-outside-world only, never for state derivation).
- Inputs/outputs: `input()`, `input.required()`, `output()`, `model()` — NEVER `@Input()`/`@Output()` decorators.
- The app is **zoneless** — do not reintroduce zone.js, do not rely on automatic CD from async work.
- Components use `changeDetection: ChangeDetectionStrategy.OnPush`.
- Don't store state in RxJS subjects; signals are the state primitive. RxJS only at async
  boundaries, converted via `toSignal()`/`rxResource()` when consumed.

## Data fetching

- `httpResource()` for GET/data reads (returns value/status/error signals).
- `HttpClient` (via `inject(HttpClient)`) for mutations (POST/PUT/DELETE).
- API access lives in feature-level `*-api.ts` files; component state in `*-store.ts`
  (signal-based service stores). No NgRx unless the team decides otherwise.
- The backend has **no** `JsonStringEnumConverter`: enums are sent as their numeric value on
  writes and returned as strings on reads. Mirror the `PRODUCT_STATUS_VALUES` numeric-map trick
  in `products-api.ts` for any enum you send to the API.

## Components & templates

- Standalone only — **never create or import NgModules**.
- DI exclusively via `inject()` — never constructor parameter injection.
- Native control flow `@if` / `@for` (with mandatory `track`) / `@switch` / `@defer` —
  never `*ngIf` / `*ngFor` / `ngClass` / `ngStyle` (use `[class.x]` / `[style.x]` bindings).
- Lazy-load feature routes with `loadComponent` / `loadChildren`.
- Forms: **Signal Forms** for new forms; reactive forms acceptable only when a control has no
  signal-forms equivalent. Template-driven forms are forbidden.
- Use `NgOptimizedImage` for static images.
- Prefer `host: {}` metadata over `@HostBinding`/`@HostListener`.

## No native browser dialogs — ever

- NEVER use `window.confirm`, `window.alert`, `window.prompt` (or the bare `confirm`/`alert`/
  `prompt` globals). They are blocking, unstyled, and break the dark-theme UX.
- For confirmations and success/error feedback use the in-page `.banner` classes and a
  `serverError` signal pattern (see the products feature). If you introduce a reusable confirm
  dialog, mount it once in the root component and style it with the global `.modal` classes —
  do not add per-feature overlays.

## Naming & files (current Angular style guide — suffix-less)

- NO type suffixes in file names: `product-list.ts` (not `product-list.component.ts`),
  `products-api.ts`, `products-store.ts`, `create-product.ts`.
- Class names stay descriptive without "Component"/"Service" when role is clear from name:
  `ProductList`, `ProductsApi`, `ProductsStore`.
- Feature folder layout: `src/app/features/<feature>/` containing route components, store,
  api, and feature-local models. Shared UI in `src/app/shared/`.

## Testing

- Vitest (Angular 21+ default runner). Spec next to the file: `product-list.spec.ts`.
- Test through the public API: render component, interact, assert DOM — avoid testing internals.
- Zoneless + httpResource gotcha: do NOT `await fixture.whenStable()` while an httpResource
  request is still pending. Order is `fixture.detectChanges()` →
  `httpMock.expectOne(...).flush(...)` → `await fixture.whenStable()`.

## Reference implementation (match this exactly)

- `frontend/src/app/features/products/` — routed component + signal store + httpResource API.
