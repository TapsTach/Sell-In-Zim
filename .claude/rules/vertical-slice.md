---
paths:
  - "backend/**"
  - "apphost/**"
---

# Backend: Clean Architecture (one project per layer) + Vertical Slices

The backend is clean architecture with **each layer as its own .NET project**, and use cases
organized as **vertical slices** inside those layers. Dependencies point inward only:

```
SaleInZim.Domain          ← entities only, NO project/package dependencies (except BCL)
SaleInZim.Application     ← depends on Domain. Slices (use cases) + abstractions.
SaleInZim.Infrastructure  ← depends on Application. EF Core/Pomelo, blob storage, DI.
SaleInZim.Api             ← depends on Application + Infrastructure (composition root).
```

Never invert these: Domain must not reference Application; Application must not reference
Infrastructure or anything ASP.NET/Aspire-specific.

## Where each piece of a use case lives

One use case = one slice, spread across the layers by responsibility:

1. **Domain** — `SaleInZim.Domain/<Area>/<Entity>.cs`. Plain entities, no attributes
   from other layers, no EF types.
2. **Application** — `SaleInZim.Application/Features/<Area>/<UseCase>.cs` — ONE file
   containing, in order:
   - `Request` record (skip for parameterless reads) with DataAnnotations validation
   - `Response` record — never expose Domain entities outward
   - `Handler` — plain sealed class taking `ISaleInZimDbContext` (and e.g. `TimeProvider`) via
     constructor; one `HandleAsync(..., CancellationToken ct)` method.
     No MediatR (commercial license), no mediator abstraction, no AutoMapper — map by hand.
3. **Api** — `SaleInZim.Api/Endpoints/<Area>/<UseCase>Endpoint.cs` implementing
   `IEndpoint`; maps the route, injects the slice's `Handler`, returns `TypedResults`.
   Discovered by assembly scan (`MapEndpoints()`) — never register endpoints in `Program.cs`.
4. **Infrastructure** — only changes when a slice needs new persistence/external capability:
   add the `DbSet` to `SaleInZimDbContext` (and the matching property on `ISaleInZimDbContext` in
   Application), or a new client registration in `DependencyInjection.AddInfrastructure`.

## Endpoint conventions (Api layer)

- Group per area: `app.MapGroup("/products").WithTags("Products")`
- `TypedResults` only (never `Results.*`); union return types
  (`Results<Ok<T>, NotFound>`) for OpenAPI accuracy
- Validation is automatic: DataAnnotations on the Application `Request` record +
  `AddValidation()` → invalid requests get 400 before the handler runs
- Authorize with a named policy from `AuthorizationPolicies` (`Management`, `Sales`,
  `Owner`, etc.) — never leave an endpoint on the deny-by-default fallback by accident.

## Sharing rules

- A type used by exactly one slice belongs in that slice's file. Promote to a shared location
  only when ≥3 slices need it. Prefer duplication between slices over premature abstraction.
- Application abstractions (`ISaleInZimDbContext`, ports like `IFileStorage`) live in
  `SaleInZim.Application/Abstractions/`; implementations live in Infrastructure.
- Slices MUST NOT reference other slices' types.

## Persistence

- EF Core **9** + Pomelo 9 — pinned (Pomelo 10 not released, PomeloFoundation #2007).
  Never bump `Microsoft.EntityFrameworkCore.*` past 9.x.
- Handlers depend on `ISaleInZimDbContext` (Application abstraction), never on the concrete
  `SaleInZimDbContext` and never on a repository-over-EF abstraction.
- Reads: `.AsNoTracking()` + `.Select()` projections straight to response records.
- Migrations live in Infrastructure. The Api does not reference `EFCore.Design`, so pass the
  Infrastructure project explicitly and the Api as startup project:
  `dotnet ef migrations add <Name> --project backend/SaleInZim.Infrastructure --startup-project backend/SaleInZim.Api`
  (a design-time `SaleInZimDbContextFactory` also lets it scaffold without a running database).

## Reference implementation (match these exactly)

The **Products** slice is the canonical pattern — read it before writing any new slice:
- Read slice: `SaleInZim.Application/Features/Products/GetProducts.cs`
  + `SaleInZim.Api/Endpoints/Products/GetProductsEndpoint.cs`
- Write slice with validation: `SaleInZim.Application/Features/Products/CreateProduct.cs`
  + `SaleInZim.Api/Endpoints/Products/CreateProductEndpoint.cs`
- Entity: `SaleInZim.Domain/Products/Product.cs`
