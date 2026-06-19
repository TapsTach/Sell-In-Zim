---
name: new-feature-ui
description: Scaffold a new Angular feature (routed component, signal store, API access, test). Use when adding a new screen or feature area to the frontend, e.g. "add an inventory page".
---

# Scaffold a new Angular feature

Arguments: the feature in plain words (e.g. "inventory list", "POS sale screen").
Derive `<feature>` (kebab-case plural, e.g. `inventory`).

## Steps

1. **Read the reference feature first**: `frontend/src/app/features/products/` — match its
   structure and idioms exactly.

2. **Create the feature folder** `frontend/src/app/features/<feature>/` with suffix-less files:
   - `<feature>-api.ts` — data access: `httpResource()` for reads against `/api/<feature>`,
     `inject(HttpClient)` methods for mutations. Feature-local model interfaces live here or in
     `<feature>.models.ts`. Remember: enums are sent as numbers, returned as strings.
   - `<feature>-store.ts` — `@Injectable({providedIn: 'root'})` signal store: `signal()` state,
     `computed()` derivations, methods that call the API and update state.
   - `<feature>-list.ts` (or appropriately named route component) — standalone, OnPush,
     `inject()` the store, native `@if`/`@for` control flow, inline template if small.
   - `<feature>-list.spec.ts` — Vitest spec rendering the component.

3. **Route**: add a lazy route to `frontend/src/app/app.routes.ts` under the shell children,
   gated by `roleGuard(...)` for the roles allowed to see it:
   `{ path: '<feature>', canActivate: [roleGuard('Owner','Administrator','Manager')], loadComponent: () => import('./features/<feature>/<feature>-list').then(m => m.<Feature>List) }`
   Add a matching nav entry in `core/layout/shell.ts` (`NAV_ENTRIES`).

4. **Forms** (if the feature has input): Signal Forms, in a separate route component
   (e.g. `create-<singular>.ts`).

5. **Verify**: `npm test` and `npm run build` inside `frontend/` pass.

## Rules that apply (from .claude/rules/angular.md)

Signals only (no RxJS state), `inject()` only, no NgModules, no `*ngIf`/`*ngFor`, no native
dialogs, no type suffixes in filenames, no hardcoded backend URLs (use the `/api` proxy).
