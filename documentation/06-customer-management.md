# Module 06 — Customer Management (Basic CRM)

## Overview

Manages customer information, providing the foundation for future CRM and loyalty functionality
and supporting credit sales at the POS. Depends on User & Role Management (02); referenced by
Sales & POS (05).

## Features

### Customer profiles

**What & why.** A customer record holds contact information, free-text notes, a credit-customer
flag, and (derived) purchase history. Cashiers attach a customer to a sale for receipts, credit,
and history.

**Frontend.** A customers list with search; a profile screen showing details, notes, the
credit flag, and purchase history pulled from sales. Create/edit via Signal Forms. Cashiers can
look up and attach a customer from the POS.

**Backend.** `GET /api/customers?search=`, `GET /api/customers/{id}` (with purchase history
projected from sales), `POST /api/customers`, `PUT /api/customers/{id}`. Reads under `Sales`,
writes under `Management`.

### Credit customers

**What & why.** A customer flagged for credit can buy on a credit account at the POS; the balance
is tracked for later settlement. Full credit limits and statements are a Phase-2 (Advanced CRM)
concern; the MVP only records the flag and outstanding credit sales.

## Data model

- **Customer**: Id, FullName, Phone, Email, Address, Notes, IsCreditCustomer, CreatedAtUtc.

## Integrations

Sales & POS (05) links sales to customers and reads them for credit sales. Advanced CRM (Phase 2)
will build loyalty, groups, statements, and SMS/WhatsApp on top of this record.
