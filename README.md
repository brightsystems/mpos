# Mpos API

Multi-tenant mobile POS backend (.NET 10) for organizations, branches, phone OTP auth, and SaaS-style tenancy.

## Solution structure

```
mpos/
├── src/                         # .NET API
│   ├── MposApi.Domain/
│   ├── MposApi.Contracts/
│   ├── MposApi.Application/
│   ├── MposApi.Infrastructure/
│   └── MposApi.Api/
├── web/                         # Admin SPA + PWA (Angular / PrimeNG)
├── mobile/                      # Flutter POS (Bloc + clean architecture)
└── tests/
    └── MposApi.Tests/
```

### Layer responsibilities

| Project | Purpose |
|---------|---------|
| **Domain** | Business entities and enums — no dependencies |
| **Contracts** | Request/response DTOs and API constants — safe to share with clients |
| **Application** | Business logic orchestration, validation, `Result<T>` pattern |
| **Infrastructure** | PostgreSQL, Redis, JWT, SMS — implements Application abstractions |
| **Api** | Controllers, auth middleware, tenant context |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) (local install — Docker is optional)

See [LOCAL_DEV.md](./LOCAL_DEV.md) for full local setup without Docker.

Coffee-shop walkthrough (cash-only, no VAT lines, 3 waiters + cashier, day close): [docs/coffee-shop-user-manual.md](./docs/coffee-shop-user-manual.md).

## Quick start

```bash
# Create PostgreSQL database (once) — see LOCAL_DEV.md

# Run API (Development: auto-migrate, seed, mock MOR/Chapa/Telebirr; require ClientApps headers)
dotnet run --project src/MposApi.Api

# Admin web (dev)
cd web && npm start

# Admin web PWA install test (production build + static server)
cd web && npm run build && npx --yes http-server dist/sakai-ng/browser -p 4200 -c-1
```

Web admin installs as a PWA (home-screen app) from a production build. See [LOCAL_DEV.md](./LOCAL_DEV.md).

```bash
# API docs (Development)
# http://localhost:5150/scalar
# Seed info: http://localhost:5150/api/v1/dev/seed-info
```

## Auth flow (phone OTP)

1. `POST /api/v1/auth/otp/request` — `{ "phone": "0912345678" }`
2. In Development, OTP is logged to console and returned in `devOtp` when `Auth:ExposeDevOtp` is true.
3. `POST /api/v1/auth/otp/verify` — `{ "requestId", "code", "deviceId" }`
4. Use `Authorization: Bearer {accessToken}` on protected routes.
5. `POST /api/v1/auth/refresh` — rotate refresh token.
6. `POST /api/v1/auth/sessions/{id}/revoke` — revoke a session.

## Tenant headers

Pass active context on requests (optional — falls back to JWT claims):

```
X-Organization-Id: {guid}
X-Branch-Id: {guid}
```

## Phase 1 endpoints

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/v1/auth/otp/request` | Request OTP |
| POST | `/api/v1/auth/otp/verify` | Verify OTP, get tokens |
| POST | `/api/v1/auth/refresh` | Refresh tokens |
| POST | `/api/v1/organizations` | Create organization |
| GET | `/api/v1/organizations` | List my organizations |
| POST | `/api/v1/organizations/{id}/branches` | Create branch |
| POST | `/api/v1/branches/{id}/members` | Assign branch staff |
| POST | `/api/v1/auth/impersonate` | Platform admin only |

## Phase 2–3 endpoints (Menu, Inventory, Orders)

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/v1/organizations/{id}/menu/categories` | Org-wide category |
| POST | `/api/v1/branches/{id}/menu/categories` | Branch-specific category |
| POST | `/api/v1/organizations/{id}/menu/items` | Org-wide menu item |
| POST | `/api/v1/branches/{id}/menu/items` | Branch-specific menu item |
| PUT | `/api/v1/branches/{id}/menu/items/{itemId}/override` | Price/availability override |
| GET | `/api/v1/branches/{id}/menu` | POS menu (org + branch merged) |
| GET | `/api/v1/branches/{id}/inventory` | Branch stock levels |
| POST | `/api/v1/branches/{id}/inventory/{itemId}/adjust` | Stock adjustment |
| POST | `/api/v1/branches/{id}/orders` | Create draft order |
| GET | `/api/v1/branches/{id}/orders` | List/filter branch orders (`orders:view`) |
| POST | `/api/v1/orders/{id}/lines` | Add line item |
| POST | `/api/v1/orders/{id}/pay/cash` | Cash checkout (waiter+) |
| POST | `/api/v1/sync/orders/batch` | Offline cash order replay |

## Phase 4 endpoints (Chapa, Telebirr, Settlement, MOR e-Invoice)

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/v1/orders/{id}/pay/chapa` | Initiate Chapa checkout (cashier+) |
| POST | `/api/v1/orders/{id}/pay/telebirr` | Initiate Telebirr H5 C2B checkout (cashier+) |
| GET | `/api/v1/payments/{id}` | Payment status |
| POST/GET | `/api/v1/webhooks/chapa` | Chapa payment callback (anonymous; no app secret) |
| POST | `/api/v1/webhooks/telebirr` | Telebirr notify callback (anonymous; no app secret) |
| GET/PUT | `/api/v1/organizations/{id}/payment-settings` | Org payment gateway toggles + Telebirr credentials |
| GET | `/api/v1/branches/{id}/payment-methods` | Enabled methods for POS (`cash` / `chapa` / `telebirr`) |
| GET | `/api/v1/branches/{id}/orders` | List/filter branch orders (`orders:view`; optional `includeSummary`) |
| GET | `/api/v1/orders/{id}/invoice` | Fiscal invoice for order |
| POST | `/api/v1/orders/{id}/invoice/resend` | Resend invoice SMS |
| GET | `/api/v1/organizations/{id}/mor-settings` | MOR e-invoice config |
| PUT | `/api/v1/organizations/{id}/mor-settings` | Upsert MOR config (org admin) |
| GET | `/api/v1/organizations/{id}/taxes` | List organization tax definitions |
| POST | `/api/v1/organizations/{id}/taxes` | Create tax (name, code, rate %, optional MoR code) |
| PUT | `/api/v1/organizations/{id}/taxes/{taxId}` | Update tax |
| DELETE | `/api/v1/organizations/{id}/taxes/{taxId}` | Deactivate tax |
| GET | `/api/v1/organizations/{id}/settlements` | Chapa settlement ledger |

### Client apps, app secrets, and CORS

Every API request (except payment webhooks, and in Development also OpenAPI/Scalar and `/api/v1/dev/*`) must include registered client credentials:

```
X-App-Id: web-admin
X-App-Secret: {secret from ClientApps}
```

`ClientApps` in `appsettings*.json` is the source of truth. Each entry has `Id`, `Secret`, and `AllowedOrigins`. CORS allowed origins are the distinct union of all `ClientApps[].AllowedOrigins` (plus optional legacy `Cors:AllowedOrigins`).

Web admin and mobile clients send these headers on every call. Payment webhooks (`/api/v1/webhooks/chapa`, `/api/v1/webhooks/telebirr`) are exempt so providers can callback without an app secret.

### Chapa payment flow

1. Cashier calls `POST /api/v1/orders/{id}/pay/chapa` with customer phone (and optional TIN for B2B).
2. API returns `checkoutUrl` — open in WebView for customer payment.
3. Chapa calls `webhooks/chapa` on success; API verifies with Chapa, completes order, records settlement, and submits MOR e-invoice asynchronously.
4. Poll `GET /api/v1/payments/{id}` or order status until paid.

### Telebirr H5 C2B flow

1. Org admin enables Telebirr under payment settings and supplies fabric/merchant credentials (or use `Telebirr:UseMock` in Development).
2. Cashier calls `POST /api/v1/orders/{id}/pay/telebirr` — returns `checkoutUrl` / `outTradeNo`.
3. Customer completes H5 checkout; Telebirr posts to `webhooks/telebirr`.
4. Poll `GET /api/v1/payments/{id}` until completed. In Development, open the mock checkout URL under `/api/v1/dev/mock-telebirr-checkout`.

Org toggles for Cash / Chapa / Telebirr gate initiate endpoints. POS clients should call `GET /branches/{id}/payment-methods` and only show enabled methods.

### Admin order oversight

Owner, OrgAdmin, and BranchManager receive `orders:view`.

`GET /api/v1/branches/{branchId}/orders` supports:

- `status` — `Draft` | `Paid` | `Cancelled` | `Confirmed` | `all`
- `createdById` — filter by waiter/creator
- `from` / `to` — UTC calendar dates on `CreatedAt`
- `page` / `pageSize`
- `includeSummary=true` — adds `{ openDrafts, paidTodayCount, paidTodayRevenue }`

List rows include derived `paymentStatus`:

| Value | Meaning |
|-------|---------|
| `Unpaid` | Draft with no completed payments |
| `Pending` | Any payment still `Pending` (open Chapa/Telebirr) |
| `Paid` | Order status `Paid`, or completed payments cover the total |

Web admin **Orders** page and dashboard today strip use this endpoint.

### MOR e-invoice

Configure per-organization credentials via `PUT /api/v1/organizations/{id}/mor-settings` (client ID/secret, API key, seller details, system number). Manage tax rates via `/organizations/{id}/taxes` and assign them to menu items with `taxIds` on create/update. On cash, Chapa, or Telebirr checkout, the API:

1. Authenticates with `POST {Mor:BaseUrl}/auth/login`
2. Registers invoice via `POST /v1/register` (single invoice, chained `previousIrn`)
3. Registers sales receipt via `POST /v1/receipt/sales`
4. Sends invoice link SMS to customer phone

Line tax amounts are snapshotted at sale time. MoR lines use the product’s fiscal tax (`MorTaxCode`); local-only taxes are folded into `PreTaxValue` so MoR totals still reconcile.

Uses Ethiopia MOR EIMS API (`https://core.mor.gov.et` by default).

### Settlement ledger

Chapa payments create a `PaymentSettlement` row with gross amount, platform fee (`Organization.PlatformFeePercent`), and net merchant amount. Payout target follows `Organization.SettlementLevel` (organization or branch bank account snapshot).

## Migrations

```bash
dotnet ef migrations add InitialCreate \
  --project src/MposApi.Infrastructure \
  --startup-project src/MposApi.Api \
  --output-dir Persistence/Migrations

dotnet ef database update \
  --project src/MposApi.Infrastructure \
  --startup-project src/MposApi.Api
```

## Configuration

| Key | Description |
|-----|-------------|
| `ConnectionStrings:DefaultConnection` | PostgreSQL |
| `ConnectionStrings:Redis` | Redis (optional — uses in-memory cache if empty) |
| `Jwt:SigningKey` | Min 32 chars — **change in production** |
| `Auth:ExposeDevOtp` | Return OTP in API response (dev only) |
| `ClientApps` | Registered app id/secret + CORS `AllowedOrigins` |
| `Chapa:SecretKey` | Chapa API secret |
| `Chapa:CallbackUrl` | Webhook URL registered with Chapa |
| `Chapa:ReturnUrl` | Customer redirect after payment |
| `Chapa:UseMock` | Development mock Chapa client |
| `Telebirr:UseMock` | Development mock Telebirr H5 client |
| `Telebirr:NotifyUrl` / `ReturnUrl` | Webhook and return URL fallbacks |
| `Mor:BaseUrl` | MOR EIMS API base URL |
| `App:PublicBaseUrl` | Public API URL (used for webhook fallback) |
| `App:InvoicePortalBaseUrl` | Customer invoice link base URL |

## Next phases

- Platform-admin UI to manage ClientApps in DB
- Telebirr refunds / SuperApp JS bridge
