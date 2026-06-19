# Module 04 — Inventory Management

## Overview

Tracks stock movement and availability, giving merchants accurate stock visibility while
supplying product-availability data to the marketplace. Depends on Product Catalog (03): every
stock record belongs to a product.

## Features

### Stock movements

**What & why.** Inventory changes through a small set of movement types: opening balances, stock
receipts (goods in), stock issues (goods out), stock adjustments (corrections), and stock
transfers (between branches, Phase 2). Each movement is recorded so the on-hand quantity is always
the sum of its history — never edited in place.

**Frontend.** A per-product stock screen showing current on-hand and a movement history; forms to
record a receipt, issue, or adjustment with a reason. An inventory overview lists on-hand across
all products with low-stock highlighting.

**Backend.** Movement-recording slices (`POST /api/products/{id}/stock/...`) append a movement and
recompute on-hand. Reads project current on-hand and history. All under `Management`/`StockClerk`.

### Valuation, low-stock alerts, reorder thresholds

**What & why.** Inventory valuation totals stock value for reporting; reorder thresholds drive
low-stock alerts so merchants restock before running out.

**Frontend.** A low-stock report; threshold editing on the product stock screen.

**Backend.** Endpoints to set a reorder threshold per product and to list products at or below it.

## Data model

- **StockMovement**: Id, ProductId, Type (Opening/Receipt/Issue/Adjustment/Transfer), Quantity
  (signed), Reason, OccurredAtUtc, RecordedByUserId.
- **ProductStock** (or computed view): ProductId, OnHand, ReorderThreshold.

## Integrations

Sales & POS (05) issues stock automatically on each sale. Marketplace (07) reads on-hand to
display availability. Basic Reporting (08) reads valuation and low-stock data.
