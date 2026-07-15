# Local development (no Docker)

PostgreSQL locally required. Redis optional (Development uses in-memory cache).

## Run

```powershell
# API (listen on all interfaces so phones on Wi‑Fi can connect)
dotnet run --project src/MposApi.Api --launch-profile http

# Web
cd web && npm start

# Mobile — Windows / Chrome / iOS simulator
cd mobile && flutter run --dart-define=MPOS_API_URL=http://localhost:5150

# Mobile — Android emulator
cd mobile && flutter run --dart-define=MPOS_API_URL=http://10.0.2.2:5150

# Mobile — physical phone (same Wi‑Fi as PC; use your PC LAN IP)
cd mobile && flutter run --dart-define=MPOS_API_URL=http://192.168.1.4:5150

# Mobile (optional mock / demo — no API)
cd mobile && flutter run --dart-define=MPOS_MOCK_MODE=true
```

### Physical phone → local API

Your PC currently has LAN IP `192.168.1.4` (Wi‑Fi). Phone and PC must be on the **same Wi‑Fi**.

1. **API must bind to all interfaces** (not only `127.0.0.1`). Dev profile uses `http://0.0.0.0:5150`. Restart the API after changing this.
2. **Development `AllowedHosts`** is `*` so requests to your LAN IP are accepted (not only `localhost`).
3. **Windows Firewall** — allow inbound TCP 5150 (once):

```powershell
# Run PowerShell as Administrator
New-NetFirewallRule -DisplayName "MPOS API 5150" -Direction Inbound -Protocol TCP -LocalPort 5150 -Action Allow -Profile Any
```

4. **Smoke test from phone browser:** open `http://192.168.1.4:5150/api/v1/dev/seed-info` — you should see JSON.
5. **Flutter** with that same host (rebuild; dart-defines need a full restart):

```powershell
cd mobile
flutter run --dart-define=MPOS_API_URL=http://192.168.1.4:5150
```

6. **Shift QR** — generate a fresh waiter/cashier QR from the web admin **after** the API is running. Dev shift tokens are in memory; restarting the API invalidates older QRs.

If the Wi‑Fi IP changes, check with `ipconfig` / `Get-NetIPAddress -AddressFamily IPv4` and update `MPOS_API_URL`.

Start the API first. Seed/menu/orders from the **web admin** are what the mobile app loads.

**Mobile checklist**

1. API listening on `0.0.0.0:5150` (confirm with `netstat -ano | findstr :5150` — should show `0.0.0.0:5150`, not only `127.0.0.1`).
2. Firewall rule for TCP 5150; phone on same LAN.
3. Flutter `MPOS_API_URL` = `http://<PC-LAN-IP>:5150`. Mock is off by default.
4. Log in with a seeded waiter/cashier via shift QR from web admin.
5. Floor flow hits the real API. Chapa/Telebirr are full-ticket only; e-invoice only if MOR is configured.

Seed info: http://localhost:5150/api/v1/dev/seed-info

**Test phones:** manager `0911000002`, waiter `0911000003`, cashier `0911000004` (use `devOtp` from OTP response).

**Branch ID:** `33333333-3333-3333-3333-333333333301`

Configure Postgres in `src/MposApi.Api/appsettings.Development.json`.

### Menu images (Supabase)

Photos upload from the web Menu page to Supabase Storage; only the public URL is stored on `MenuItem.ImageUrl`. See [docs/menu-images-supabase.md](docs/menu-images-supabase.md) and fill `environment.supabase` in `web/src/environments/environment.ts`.

### App client headers

API calls (except `/api/v1/webhooks/*` and Dev OpenAPI/Scalar/`/api/v1/dev/*`) require:

| Client | `X-App-Id` | `X-App-Secret` (Dev) |
|--------|------------|----------------------|
| Web admin | `web-admin` | `dev-web-admin-secret-change-me` |
| Mobile | `mobile-pos` | `dev-mobile-pos-secret-change-me` |

Web and mobile already send these. CORS origins come from `ClientApps[].AllowedOrigins`. Chapa and Telebirr are mocked when `Chapa:UseMock` / `Telebirr:UseMock` are true.

### Admin web PWA (install as app)

The Angular admin app is a Progressive Web App. Production builds register a service worker and expose a Web App Manifest (`manifest.webmanifest`).

```powershell
cd web
npm run build
# Serve the browser output over HTTPS or localhost (required for install)
npx --yes http-server dist/sakai-ng/browser -p 4200 -c-1
```

Then open `http://localhost:4200` on the phone (same LAN / tunnel) or desktop Chrome:

1. Chrome/Edge: install via address-bar icon or the **Install MPOS Admin** banner.
2. iOS Safari: Share → **Add to Home Screen** (no `beforeinstallprompt`; banner appears on Chromium).

`ng serve` (development) does **not** enable the service worker — use a production build to test install/offline shell.

