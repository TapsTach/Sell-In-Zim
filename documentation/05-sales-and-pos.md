# Module 05 — Sales & Point of Sale (POS)

## Overview

Records and processes sales, automating inventory deduction. The operational heart of the ERP for
cashiers. Depends on Product Catalog (03), Inventory (04), and Customer Management (06, optional
per sale).

## Features

### POS interface & cart

**What & why.** A fast sales screen where a cashier builds a cart (by search or barcode scan),
applies discounts, sees tax and totals, takes payment, and prints a receipt. Completing a sale
deducts the sold quantities from inventory in the same transaction.

**Frontend.** A POS screen optimized for speed: product search/scan, an editable cart, discount
and tax display, a payment panel supporting multiple methods, and receipt generation. Available to
the `Sales` roles (Owner/Administrator/Manager/Cashier).

**Backend.** `POST /api/sales` creates a sale with line items, computes totals, records the
payment(s), issues a stock movement per line (link to 04), and returns the receipt data. The whole
operation is atomic — a sale never partially deducts stock.

### Payments

Supported methods: Cash, Card, Mobile money (EcoCash/InnBucks — integration deferred), Bank
transfer, and Credit accounts (links to a credit customer in 06). A sale may split across methods.

### Returns & refunds, sales history

**What & why.** Returns reverse a sale (or line) and restock the items; sales history lists past
sales for lookup and reporting.

**Backend.** `POST /api/sales/{id}/return` reverses lines and issues compensating stock movements;
`GET /api/sales` lists with filters.

## Data model

- **Sale**: Id, Number, SoldAtUtc, CashierUserId, CustomerId?, Subtotal, Discount, Tax, Total,
  Status (Completed/Returned).
- **SaleLineItem**: Id, SaleId, ProductId, Quantity, UnitPrice, LineTotal.
- **SalePayment**: Id, SaleId, Method, Amount.

## Integrations

Inventory (04) for automatic stock deduction and restock-on-return. Customer Management (06) for
credit sales and purchase history. File storage for receipt PDFs. Basic Reporting (08) for sales
reports.
