# Module 01 — Business / Shop Management

## Overview

Manages merchant and shop information. This module is the foundation for merchant onboarding and
for public shop listings on the marketplace. It owns the single business profile that all other
data belongs to. It depends on User & Role Management (02) for the identity of the people who can
edit it.

## Features

### Business profile

**What & why.** A business has one profile: shop name, business category, contact information,
physical location, and public/marketplace visibility settings. The profile is what a customer
sees on the marketplace shop page, and it is the root record the rest of the ERP hangs off.

**Frontend.** A single Business settings screen (Owner/Administrator only) with sections for
identity (name, category), contact (email, phone), location (address, city), branding (logo
upload), and public profile settings (marketplace visibility toggle, what to show publicly).
Signal Forms; logo upload posts a file and stores the returned blob reference. The business name
drives the application's brand display in the shell.

**Backend.** `GET /api/business/profile` returns the profile (404 when not yet configured — the
frontend maps this to "set up your business"). `PUT /api/business/profile` upserts it.
`POST /api/business/profile/logo` stores the logo via the file storage service and returns the
blob reference. Branch management is basic in the MVP (a list of named branches with addresses);
full multi-branch operations are deferred to Phase 2.

## Data model

- **Business**: Id, Name, Category, ContactEmail, ContactPhone, PhysicalAddress, City,
  LogoBlobReference, IsMarketplaceVisible, CreatedAtUtc.
- **Branch** (basic, Phase 2 expands): Id, BusinessId, Name, Address.

## Integrations

File storage service for the business logo. Marketplace Listing Management (07) reads
`IsMarketplaceVisible` and the public-profile fields to render the shop page.
