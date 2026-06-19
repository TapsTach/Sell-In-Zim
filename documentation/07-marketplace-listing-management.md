# Module 07 — Marketplace Listing Management

## Overview

Controls how a merchant's products appear publicly, transforming merchant inventory into
searchable marketplace data. This is the module that delivers the platform's long-term vision: the
largest searchable catalog of products available in Zimbabwe. Depends on Business Management (01),
Product Catalog (03), and Inventory (04).

## Features

### Publish / hide products and pricing

**What & why.** A merchant controls, per product, whether it is published online, whether its
price is shown, and whether stock availability is displayed. Publishing is opt-in per product (the
`IsMarketplaceVisible` flag on the product, plus the business-level visibility from 01).

**Frontend.** A marketplace-control screen listing products with toggles for publish, show-price,
and show-availability; bulk publish/hide. The product detail screen also carries the
publish toggle (already implemented in Module 03).

**Backend.** `PUT /api/products/{id}/marketplace-visibility` (implemented) plus per-product
show-price / show-availability flags. A public, anonymous read surface exposes only published
products of businesses that are themselves marketplace-visible.

### Shop & product profile pages

**What & why.** Each participating business has a public shop page (from the Business profile), and
each published product has a public product page. These are the customer-facing discovery surface.

**Backend.** Anonymous `GET /api/marketplace/shops/{businessId}` and
`GET /api/marketplace/products/{productId}` projecting only the fields the merchant chose to
publish. Availability is read from Inventory (04) when the merchant opted to show it.

## Data model

Adds marketplace flags to existing entities rather than new aggregates:
- **Product**: IsMarketplaceVisible (implemented), ShowPrice, ShowAvailability.
- **Business**: IsMarketplaceVisible (implemented), public-profile fields.

## Integrations

Reads Product Catalog (03), Inventory (04) for availability, and Business (01) for the shop page.
Phase 4 (Online Ordering, Payments, Delivery) turns this discovery surface into transactions.
