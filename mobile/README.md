# mpos_mobile

Flutter mobile POS app: scan a shift QR to authenticate, sync branch menu, and checkout with cash or Chapa.

## Run against API (default)

Start the API first, then:

```bash
# Windows / Chrome / iOS simulator
flutter run --dart-define=MPOS_API_URL=http://localhost:5150

# Android emulator
flutter run --dart-define=MPOS_API_URL=http://10.0.2.2:5150

# Physical phone (same Wi‑Fi; use PC LAN IP — see LOCAL_DEV.md)
flutter run --dart-define=MPOS_API_URL=http://192.168.1.4:5150
```

API must listen on `0.0.0.0:5150` and Windows Firewall must allow TCP 5150 (run `scripts/allow-mpos-api-firewall.ps1` as Administrator once).

`flutter run` alone also uses the real API (`http://localhost:5150` by default — that only works on the same machine).

Use a real shift QR from the web admin (**Branch staff → Shift QR**).

Chapa payments open the checkout URL in the browser, then the app polls the API for confirmation.

## Full-flow mock mode (optional — no API)

```bash
flutter run --dart-define=MPOS_MOCK_MODE=true
```

On the login screen:

- Tap **Demo shift login**, or
- Scan any QR code

Mock flow includes:

1. Shift login → session saved locally  
2. Menu sync (Injera, Tibs, Coffee, Water)  
3. Cart + checkout (cash or Chapa)  
4. Chapa auto-completes after a short poll (no browser)  
5. Mock MOR e-invoice (IRN, document #, QR, SMS notification)  
6. End shift → logout  
