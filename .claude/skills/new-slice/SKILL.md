---
name: new-slice
description: Scaffold a new backend vertical slice across the clean-architecture layer projects (Domain entity if needed, Application use case, Api endpoint, test). Use when adding a new API use case, e.g. "add an endpoint to update a product".
---

# Scaffold a new vertical slice (layer-per-project clean architecture)

Arguments: the use case in plain words (e.g. "get a product by id", "create a stock receipt").
Derive `<Area>` (plural resource, e.g. `Products`) and `<UseCase>` (verb-first PascalCase,
e.g. `GetProductById`).

## Steps

1. **Read the reference slice first**:
   - Application (read): `backend/SaleInZim.Application/Features/Products/GetProducts.cs`
   - Application (write + validation): `backend/SaleInZim.Application/Features/Products/CreateProduct.cs`
   - Api endpoints: `backend/SaleInZim.Api/Endpoints/Products/*Endpoint.cs`
   - Domain entity: `backend/SaleInZim.Domain/Products/Product.cs`

2. **Domain** (only if the use case needs a new entity/field):
   `backend/SaleInZim.Domain/<Area>/<Entity>.cs` — plain class, no EF/validation
   attributes, no dependencies. New aggregate? Add `DbSet<Entity>` to BOTH `ISaleInZimDbContext`
   (Application/Abstractions) and `SaleInZimDbContext` (Infrastructure/Persistence), then run
   `dotnet ef migrations add <UseCase> --project backend/SaleInZim.Infrastructure --startup-project backend/SaleInZim.Api`.

3. **Application — ONE file**: `backend/SaleInZim.Application/Features/<Area>/<UseCase>.cs`
   inside `public static class <UseCase>`, in this order:
   - `Request` record (skip for parameterless reads) with DataAnnotations attributes
   - `Response` record — project from entities, never return Domain entities
   - `Handler` — sealed class taking `ISaleInZimDbContext` (+ `TimeProvider` etc.) via primary
     constructor; one `HandleAsync(..., CancellationToken ct)` method
   Application must not reference Infrastructure or ASP.NET types.

4. **Api — ONE file**: `backend/SaleInZim.Api/Endpoints/<Area>/<UseCase>Endpoint.cs` —
   `public sealed class <UseCase>Endpoint : IEndpoint`, mapping inside
   `app.MapGroup("/<area>").WithTags("<Area>")`, calling the slice `Handler`, returning
   `TypedResults` union types, authorized with a named policy (`Management`/`Sales`/role).

5. **Registration**: NOTHING manual — assembly scanning (`MapEndpoints()` / `AddHandlers()`)
   picks up the endpoint and handler. Do not touch `Program.cs`.

6. **Test**: `backend/SaleInZim.Api.Tests/Features/<Area>/<UseCase>Tests.cs` — xUnit,
   Sqlite in-memory (`SqliteConnection("DataSource=:memory:")` + `EnsureCreated`), test the
   Handler directly; use `FakeTimeProvider` for time.

7. **Verify**: `dotnet build` and `dotnet test` pass.

## Rules that apply (from .claude/rules/vertical-slice.md)

Dependencies inward only (Api → Infrastructure → Application → Domain). No MediatR, no
AutoMapper, no repositories, no cross-slice imports. `AsNoTracking()` + projection for reads.
EF pinned to 9.x. Migrations need `--startup-project backend/SaleInZim.Api`.
