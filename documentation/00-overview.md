# Sale In Zim — Module Documentation Overview

## Purpose of this documentation set

This documentation describes every module of Sale In Zim, a commerce ERP and product discovery
platform for Zimbabwean businesses. The ERP serves two purposes at once: it helps merchants run
their day-to-day operations (catalog, inventory, sales, customers), and it automatically
publishes product information to a national product discovery marketplace. Each module document
explains what is being built, why each feature is included, and how it should be implemented from
the user-facing frontend down to the backend services and data layer. The documents are
deliberately technology-agnostic: they describe responsibilities, behavior, and contracts rather
than specific frameworks, so the same documentation remains valid even if implementation tools
change.

## Strategy

Build modules that provide immediate value to merchants while simultaneously growing the
country's online product catalog. Businesses join because they need operational tools such as
inventory and sales management; customers benefit because every participating merchant
automatically contributes product information to a national discovery platform, making it easy to
find locally available products, compare suppliers, and buy from Zimbabwean businesses.

## Scope of version 1 (MVP)

Version 1 consists of eight modules: Business / Shop Management, User & Role Management, Product
Catalog Management, Inventory Management, Sales & Point of Sale, Customer Management (Basic CRM),
Marketplace Listing Management, and Basic Reporting. Together these are sufficient to onboard
businesses and begin building the national product database.

## How the modules relate

User & Role Management and Business / Shop Management are the foundation: every other module
depends on them for identity, permissions, and the business the data belongs to. Product Catalog
Management is the core record layer — inventory, sales, and marketplace listings are all built on
top of products. Inventory and Sales & POS are the operational modules that generate daily data
against the catalog (POS deducts inventory on each sale). Customer Management supports sales with
buyer records. Marketplace Listing Management and Basic Reporting are cross-cutting: the former
turns catalog + inventory data into public, searchable listings; the latter turns operational
data into merchant insight.

## Build order

- **Phase 1 (MVP, this release)**: Business Management → Users & Roles → Product Catalog →
  Inventory → POS & Sales → Basic CRM → Marketplace Visibility → Basic Reports.
- **Phase 2 (Growth)**: Purchasing, Supplier Management, Multi-Branch, Advanced CRM.
- **Phase 3 (Operational)**: Production & Manufacturing, Expenses, Accounting Lite, Advanced
  Analytics.
- **Phase 4 (Marketplace Commerce)**: Online Ordering, Payment Integration, Delivery Management,
  Promotions & Advertising.

Each phase ends with a usable, demonstrable increment.

## Conventions used in every module document

Each document opens with an overview explaining the module's purpose and its dependencies. Each
feature is then described in three parts: what the feature is and why it earns its place, the
frontend implementation covering screens, components, validation, and user experience, and the
backend implementation covering endpoints, business rules, and persistence. Each document closes
with a data model section describing the entities the module owns and an integrations section
describing how it touches shared services such as transactional email and file storage.

Throughout the documents, "the system" refers to the application as a whole, "transactional email
service" refers to the shared outbound email capability, "file storage service" refers to the
shared capability for storing uploaded images, documents, and generated files, and "the
marketplace" refers to the public product discovery surface.

## Document index

01 — Business / Shop Management. 02 — User & Role Management. 03 — Product Catalog Management.
04 — Inventory Management. 05 — Sales & Point of Sale. 06 — Customer Management (Basic CRM).
07 — Marketplace Listing Management. 08 — Basic Reporting.

## Reference implementation

The **Product Catalog** module (03) is built end-to-end as the canonical pattern that every
other module should imitate: backend vertical slices under `Features/Products/` +
`Endpoints/Products/`, and the frontend feature under `features/products/`. The remaining modules
in this set are specified here but not yet implemented.
