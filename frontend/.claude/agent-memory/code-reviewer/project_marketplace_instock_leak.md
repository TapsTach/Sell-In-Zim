---
name: project-marketplace-instock-leak
description: Marketplace public read slices expose an InStock boolean that leaks availability even when the merchant set ShowAvailability=false
metadata:
  type: project
---

The three public marketplace read slices (`SearchMarketplace`, `GetPublicShop`, `GetPublicProduct` in `backend/SaleInZim.Application/Features/Marketplace/`) project `InStock = p.OnHand > 0` unconditionally, while `OnHand` itself is gated on `ShowAvailability`. Module 07 spec says "Availability is read from Inventory when the merchant opted to show it" — so `InStock` should also be hidden (null) when `ShowAvailability=false`.

**Why:** Caught in review of the 5-module batch (Inventory/Customer/Sales/Marketplace/Reports). The existing test `PublicMarketplaceTests.Public_shop_hides_price_and_availability_when_flags_are_off` asserts Price/OnHand null but NOT InStock, so the leak passes CI.

**How to apply:** When reviewing marketplace changes, verify every merchant-controlled visibility flag (ShowPrice, ShowAvailability) is honored across ALL projected fields, not just the obvious one. Check tests assert the negative case for each derived field too.
