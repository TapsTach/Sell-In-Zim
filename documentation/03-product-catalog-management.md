# Module 03 — Product Catalog Management

> **This is the canonical reference module.** It is implemented end-to-end (backend slices under
> `Features/Products/` + `Endpoints/Products/`; frontend `features/products/`). Match it when
> building every other module.

## Overview

Centralized product management — the foundation for inventory, sales, and marketplace listings.
A product created here can be stocked (04), sold (05), and published to the marketplace (07).
Depends on Business Management (01) and User & Role Management (02).

## Features

### Product creation & editing

**What & why.** Each product carries a SKU, name, description, brand, category, price, unit of
measure, optional barcode, an image, an Active/Inactive status, and a marketplace-visibility
toggle. The SKU is the stable internal identifier and is immutable after creation.

**Frontend.** A products list with server-side search (name/SKU/barcode) and a status filter; a
create form and a detail/edit screen (Signal Forms). The detail screen exposes the
marketplace-visibility toggle. Status renders as a pill. (`features/products/` — list, form,
detail, store, api.)

**Backend.** The implemented slices:
- `GET /api/products?search=&status=` — list (AsNoTracking projection, ordered by name).
- `GET /api/products/{id}` — full detail, 404 when missing.
- `POST /api/products` — create; rejects a duplicate SKU; sets CreatedAtUtc from `TimeProvider`.
- `PUT /api/products/{id}` — update mutable fields (SKU is immutable); 404 when missing.
- `PUT /api/products/{id}/marketplace-visibility` — toggle public visibility.

Reads use the `Sales` policy; writes use the `Management` policy. Because the backend has no
`JsonStringEnumConverter`, `ProductStatus` is accepted as a number on writes and returned as a
string on reads — the frontend mirrors this with a numeric-value map.

### Categories, brands, SKUs, barcodes, units, variants

**What & why.** Categories group products for browsing and reporting; brands and units describe
them; barcodes support POS scanning. Product variants (size/colour) are modelled as a Phase-2
extension; the MVP treats each sellable item as its own product.

## Data model

- **Product**: Id, Sku, Name, Description, Brand, CategoryId, Price, UnitOfMeasure, Barcode,
  ImageBlobReference, Status (Active/Inactive), IsMarketplaceVisible, CreatedAtUtc.
- **ProductCategory**: Id, Name, Description.

## Integrations

File storage service for product images. Inventory (04) tracks stock per product; Sales (05)
deducts it; Marketplace (07) publishes products whose `IsMarketplaceVisible` is set.
