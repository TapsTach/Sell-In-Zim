# Module 08 — Basic Reporting

## Overview

Provides operational visibility — immediate business insight from the data the other modules
generate. A cross-cutting, read-only module that depends on Sales (05), Inventory (04), and
Product Catalog (03).

## Reports

- **Sales reports** — daily, weekly, and monthly sales totals.
- **Sales by payment method** — breakdown across cash, card, mobile money, bank transfer, credit.
- **Inventory on hand** — current stock and valuation across all products.
- **Low stock report** — products at or below their reorder threshold.
- **Top-selling products** — ranked by quantity or revenue over a period.

## Features

**Frontend.** A reports home linking to each report; each report is a screen with a date-range or
period selector, summary stat cards, a table, and (where useful) a chart. Reports are read-only and
exportable. Available to `Management` roles.

**Backend.** One read slice per report under `Endpoints/Reports/`, each an `AsNoTracking`
projection/aggregation over the operational tables — no new write paths. Date-range and period
parameters validated on the request record. Exports (CSV/PDF) generated and stored via the file
storage service.

## Data model

No owned entities — reporting reads across Sales, StockMovement, Product, and Customer. An optional
`ReportExport` record tracks generated export files (Id, Type, Parameters, BlobReference,
GeneratedAtUtc) for a download history.

## Integrations

Reads every operational module. File storage service for generated exports. Advanced Reporting &
Analytics (Phase 3) extends this with profitability, dead-stock, and forecasting.
