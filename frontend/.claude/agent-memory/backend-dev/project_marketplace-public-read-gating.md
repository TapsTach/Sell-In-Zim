---
name: marketplace-public-read-gating
description: Rules for what anonymous marketplace public-read slices may expose and which products they advertise
metadata:
  type: project
---

The three marketplace public-read slices (SearchMarketplace, GetPublicShop, GetPublicProduct in
`backend/SaleInZim.Application/Features/Marketplace/`) serve anonymous callers and must respect
per-product privacy + sellability gating.

- **Availability gating:** `Price` gated on `ShowPrice`, and BOTH `OnHand` and `InStock` gated on
  `ShowAvailability` (project `null` when off). `InStock` is `bool?`, not `bool` — it is availability
  data and leaks stock status if exposed unconditionally.
- **Sellability filter:** public product filters require `IsMarketplaceVisible && Status ==
  ProductStatus.Active`. CreateSale refuses to sell Inactive products, so an Inactive-but-visible
  product would be advertised but unsellable. GetPublicProduct 404s (returns null) for Inactive.

**Why:** code review flagged an InStock public-data leak and Inactive-product advertising (2026-06-20 fix).
**How to apply:** when adding/editing any public marketplace read, gate InStock exactly like OnHand and
keep the Active filter. Tests live in `SaleInZim.Api.Tests/Features/Marketplace/PublicMarketplaceTests.cs`.
