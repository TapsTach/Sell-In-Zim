# Sale In Zim — Zimbabwe Commerce ERP & Product Discovery Platform

A multi-tenant commerce ERP for Zimbabwean merchants, built as an Aspire-orchestrated monorepo.
The ERP runs a business's day-to-day operations (catalog, inventory, POS, CRM) and, as a
by-product, publishes product data to a national product discovery marketplace.

## Functional requirements — read before building features

`documentation/` holds the module specs (technology-agnostic): start with
`documentation/00-overview.md` for scope, module dependencies, and the phased build order
(Phase 1 MVP → Phase 4 marketplace commerce). When implementing a feature, read its module
document first — each one specifies frontend behavior, backend rules, and the data model the
module owns.

## Stack (decided — do not substitute without asking)

| Layer | Technology | Version | Notes |
|---|---|---|---|
| Frontend | Angular | 22.x | Zoneless, signal-first. See `frontend/CLAUDE.md` |
| Backend | ASP.NET Core Minimal APIs | .NET 10 (LTS) | **Clean architecture — one project per layer (Domain/Application/Infrastructure/Api) with vertical slices inside**. See `backend/CLAUDE.md` |
| ORM | EF Core + Pomelo MySQL provider | **EF Core 9** + Pomelo 9 | ⚠️ Intentionally pinned: Pomelo has no EF Core 10 release yet (PomeloFoundation/Pomelo.EntityFrameworkCore.MySql#2007). Do NOT bump `Microsoft.EntityFrameworkCore.*` to 10.x until Pomelo 10 ships. |
| Database | MySQL | latest container | Provisioned by Aspire (`Aspire.Hosting.MySql`) |
| File storage | Azure Blob Storage | Azurite emulator locally | For product images, business logos, receipt/report PDFs. NOT a database. |
| Orchestration | Aspire | 13.x | Runs MySQL + Azurite as Docker containers, hosts API + Angular dev server |

## Repository map

```
apphost/             Aspire AppHost — composition root (MySQL, Azurite, API, frontend)
servicedefaults/     Aspire ServiceDefaults (OTel, health checks, resilience)
backend/
  SaleInZim.Domain/          Entities (no dependencies)
  SaleInZim.Application/     Vertical-slice use cases in Features/ + Abstractions/
  SaleInZim.Infrastructure/  EF Core 9 + Pomelo, migrations, blob storage, DI
  SaleInZim.Api/             Minimal API endpoints in Endpoints/, composition root
  SaleInZim.Api.Tests/       xUnit handler tests (Sqlite in-memory)
frontend/            Angular 22 workspace
.claude/agents/      frontend-dev, backend-dev, code-reviewer, test-runner
.claude/rules/       Path-scoped pattern rules (load automatically)
.claude/skills/      /new-slice, /new-feature-ui scaffolding procedures
```

## Domain at a glance

- **Roles**: `Owner`, `Administrator`, `Manager`, `Cashier`, `StockClerk` (see Module 02).
- **MVP modules (Phase 1)**: Business/Shop Management, User & Role Management, Product Catalog,
  Inventory, POS & Sales, Basic CRM, Marketplace Listing, Basic Reports.
- **Canonical reference slice**: the **Products** catalog feature is built end-to-end as the
  pattern to copy — backend `Features/Products/` + `Endpoints/Products/`, frontend
  `features/products/`. Match it exactly when adding new modules.

## Commands

- **Run everything**: `dotnet run --project apphost` (requires Docker Desktop running). Aspire dashboard URL is printed to console.
- Backend build/test: `dotnet build` / `dotnet test` (solution root)
- EF migration: `dotnet ef migrations add <Name> --project backend/SaleInZim.Infrastructure`
- Frontend: `npm run start` / `npm test` (run inside `frontend/`; normally Aspire starts it)
- Angular scaffolding: use `npx ng generate ...` inside `frontend/` (global CLI is older — always `npx`)

## Architecture rules (summary — details in .claude/rules/)

- **Backend = clean architecture, one project per layer, vertical slices inside.**
  Dependencies point inward only: Api → Infrastructure → Application → Domain.
  One use case = one slice: entity in Domain, a single `Features/<Area>/<UseCase>.cs` file in
  Application (request + response + validation + handler), an `<UseCase>Endpoint.cs` in Api.
  Handlers depend on `ISaleInZimDbContext` (Application abstraction), never on Infrastructure.
  No MediatR (commercial), no AutoMapper, no repositories-over-EF. Prefer duplication between
  slices over premature abstraction.
- **Frontend = Angular 22 modern patterns.** Signals for all state, `inject()`, native control
  flow (`@if`/`@for`), standalone components only, suffix-less file naming per the current
  Angular style guide, `httpResource()` for data fetching, Signal Forms for forms.
- Both the example slice (`backend/SaleInZim.Api/Endpoints/Products/`) and the example
  feature (`frontend/src/app/features/products/`) are the canonical patterns — match them.

## Working agreements

- Delegate frontend work to the `frontend-dev` agent, backend/API/EF work to `backend-dev`.
- Run `code-reviewer` after significant changes; run `test-runner` before declaring work done.
- Never commit secrets; connection strings come from Aspire service discovery, not config files.
