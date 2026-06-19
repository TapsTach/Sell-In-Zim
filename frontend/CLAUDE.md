# Frontend — Angular 22 workspace (Sale In Zim)

Pattern rules live in `.claude/rules/angular.md` — they load automatically. This file covers
commands and workspace facts.

## Commands (run inside `frontend/`)

- Tests: `npm test` (Vitest, single run)
- Build: `npm run build`
- Dev server standalone: `npm start` (normally Aspire starts it via the `dev` script —
  run the full stack with `dotnet run --project apphost` from the repo root)
- Generate code: `npx ng generate ...` (always `npx`; the global CLI is older than the workspace)

## Workspace facts

- Angular 22, **zoneless** (no zone.js), Vitest 4 + jsdom for tests, SCSS styles.
- `proxy.conf.js` forwards `/api/*` to the backend and strips the `/api` prefix
  (backend routes have no `/api` prefix). The target URL comes from the Aspire-injected
  `services__api__http__0` env var — never hardcode backend URLs.
- The `dev` npm script exists for Aspire's `AddViteApp` (it runs `npm run dev`); keep it in
  sync with `start`.
- Routes are lazy (`loadComponent`) in `src/app/app.routes.ts`; the app shell is
  `src/app/app.ts` + `app.html`.
- Reference feature: `src/app/features/students/` — `students-api.ts` (httpResource + HttpClient
  mutations), `students-store.ts` (signal store), `student-list.ts` (OnPush component),
  `student-list.spec.ts`.

## Testing gotcha (zoneless + httpResource)

Do NOT `await fixture.whenStable()` while an httpResource request is still pending — it waits
for the request and deadlocks against `HttpTestingController`. Order is:
`fixture.detectChanges()` → `httpMock.expectOne(...).flush(...)` → `await fixture.whenStable()`.
See `student-list.spec.ts`.
