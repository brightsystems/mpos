# MPOS User Manual — Single-Branch Coffee Shop

![Coffee shop cover](images/coffee-shop-cover.png)

**Scenario this guide covers**

| Setting | Value |
|---------|--------|
| Business | One coffee shop (single branch) |
| Tax | Not VAT-registered — **do not** set up MOR e-invoice; **bake any tax into menu prices** (no separate VAT line on tickets) |
| Payments | **Cash only** (Chapa / Telebirr off) |
| Staff | **1 owner/admin**, **1 cashier**, **3 waiters** |
| Apps | **Web admin** (browser or installable PWA) + **Mobile POS** for floor sales |

This manual walks from first admin setup through a normal day of selling, then **day closing and reconciliation**.

---

## 1. Who does what

![Roles](images/coffee-shop-roles.png)

| Role | App | Main jobs |
|------|-----|-----------|
| **Owner / Org admin** | Web admin (or PWA) | Company profile, branch, menu prices, staff & shift QR, payment settings, Orders / day reports |
| **Cashier** | Mobile POS | Take payment (cash), close tickets, help waiters when the bill is due |
| **Waiter (×3)** | Mobile POS | Open tables/tickets, take orders, add items; may also take cash if permitted |

**Tip:** Keep configuration on the admin phone/web. Keep selling on the POS tablets/phones used by waiters and cashier.

---

## 2. Tools you need

```mermaid
flowchart LR
  Admin[Owner admin phone or laptop]
  Web[MPOS Admin web / PWA]
  POS1[Waiter 1 phone]
  POS2[Waiter 2 phone]
  POS3[Waiter 3 phone]
  POSC[Cashier phone / tablet]
  API[MPOS API]

  Admin --> Web
  Web --> API
  POS1 --> API
  POS2 --> API
  POS3 --> API
  POSC --> API
```

1. **Admin web** — open your admin URL; optionally install as an app (PWA): Chrome → Install, or iPhone Safari → Share → Add to Home Screen.  
2. **Mobile POS** — Flutter app on each floor device, pointed at the same API.  
3. **Phones** for staff OTP login (each person uses their own phone number).

---

## 3. One-time setup (owner / admin)

Complete these steps **once** before the first busy day. Order matters.

```mermaid
flowchart TD
  A[Sign in as owner] --> B[Company profile]
  B --> C[Skip MOR e-invoice]
  C --> D[Taxes: leave unused OR zero]
  D --> E[Payment gateways: Cash only]
  E --> F[Branch: create Main Cafe]
  F --> G[Menu: prices already include tax]
  G --> H[Staff: 3 Waiters + 1 Cashier]
  H --> I[Generate shift QR codes]
  I --> J[Ready to sell]
```

### 3.1 Sign in

1. Open **MPOS Admin**.  
2. Request OTP with the **owner phone**.  
3. Enter the code and continue.

### 3.2 Company profile

Go to **Company profile** (`/organization`):

- Name: e.g. `Sunrise Coffee`  
- Type: `Cafeteria` (or similar)  
- TIN: enter your legal TIN if you have one (even if not VAT-registered)  
- Settlement level: **Organization** is fine for a single shop  

Save.

### 3.3 Tax exempt / no VAT on tickets (important)

You want **no separate VAT** on the customer ticket. Prices should already be “what the customer pays”.

**Do this:**

1. Open **Taxes**. You do **not** need an active VAT tax for MoR.  
2. Prefer **not** assigning any taxes to menu items.  
3. If setup checklist asks for “Taxes configured”, you may create a single inactive/unused tax later, or add a **0%** tax named `Included` only if the app forces a tax — still leave **menu items without tax assignment** so tickets show **price = total**.  
4. Open **MOR e-invoice** — **leave it unconfigured**. Cash sales still complete; fiscal e-invoice simply will not run. That is correct for a non-registered VAT shop in this product.

**Price rule:** If a latte should sell for 80 ETB including everything, enter **80.00** as the menu price — do not add 15% on top in MPOS.

### 3.4 Payment gateways — cash only

Go to **Payment gateways**:

| Method | Setting |
|--------|---------|
| Cash | **On** |
| Chapa | **Off** |
| Telebirr | **Off** |

Save. POS will only offer Cash.

### 3.5 Branch

Go to **Branches** → create one location, e.g. `Main Cafe`.  
Assign yourself as owner and keep that branch selected in your session when managing staff/menu.

### 3.6 Menu (tax baked into price)

Go to **Menu**:

1. Create categories: Coffee, Tea, Pastries, Soft drinks…  
2. Add items with the **final selling price**.  
3. Leave **taxes** empty on each item.  
4. Optionally track inventory for perishables later; not required to sell.

Example:

| Item | Price entered | Tax assigned | Customer pays |
|------|---------------|--------------|---------------|
| Espresso | 50.00 | none | 50.00 |
| Latte | 80.00 | none | 80.00 |
| Croissant | 65.00 | none | 65.00 |

### 3.7 Staff — 3 waiters + 1 cashier

Go to **Branch staff** for `Main Cafe`.

| Name (example) | Phone | Role |
|----------------|-------|------|
| Abebe | 09xxxxxxxx | Waiter |
| Sara | 09xxxxxxxx | Waiter |
| Dawit | 09xxxxxxxx | Waiter |
| Hana | 09xxxxxxxx | Cashier |

For each person:

1. Assign phone + role.  
2. Generate **shift QR** for that day (or whenever they start).  

**Cashier** is who you want closing most bills and counting the till. Waiters take orders; they can take cash if their role allows pay-cash (default waiter permissions include cash pay in MPOS — train them either to send tickets to Hana, or to take small bills themselves).

### 3.8 Checklist before opening day 1

- [ ] Company profile saved  
- [ ] Cash only enabled  
- [ ] MOR left empty  
- [ ] Menu prices are final (no VAT lines)  
- [ ] One branch exists  
- [ ] 3 waiters + 1 cashier assigned  
- [ ] Shift QR ready for each working staff  

---

## 4. Opening the day (floor)

```mermaid
sequenceDiagram
  participant Owner
  participant Admin as Web Admin
  participant Waiter
  participant Cashier
  participant POS as Mobile POS

  Owner->>Admin: Generate shift QR for each staff
  Waiter->>POS: Scan QR / shift login
  Cashier->>POS: Scan QR / shift login
  Waiter->>POS: Open table ticket and add items
  Waiter->>Cashier: Request bill (or take cash)
  Cashier->>POS: Confirm cash payment + customer phone
  Note over Admin: Owner watches Orders / Dashboard during the day
```

### 4.1 Owner (morning)

1. Sign in to **Admin**.  
2. Optional: open **Dashboard** — note **Open drafts**, **Paid today**, **Revenue today** (starts near zero).  
3. Under **Branch staff**, generate fresh **shift QR** for Abebe, Sara, Dawit, and Hana.  

### 4.2 Waiters & cashier (login)

1. Open **Mobile POS**.  
2. Scan today’s QR (or complete shift login as your shop uses).  
3. Confirm branch name shows `Main Cafe`.  

### 4.3 Selling a coffee (happy path)

1. **Waiter:** Sell tab → open table (or Walk-in) → add Latte ×1, Croissant ×1.  
2. When the guest is ready:  
   - Prefer **Cashier** pays the ticket, **or**  
   - Waiter pays if that is your house rule.  
3. Enter **customer phone** (required by MPOS even for cash).  
4. Payment method = **Cash**, enter amount received ≥ total.  
5. Confirm. Ticket should move to **Paid**.  

**No VAT line** should appear if items have no taxes assigned.

### 4.4 Partial / split checks

Mobile can show split UI (pay only some quantities). Prefer training cashiers to **pay the full open ticket** when possible — the live API settles full cash tickets cleanly. If something stays open, it remains a **Draft** under Orders for the owner to chase.

---

## 5. During the day — owner follow-up

On **Admin → Orders** (`/orders`):

| Filter | Use |
|--------|-----|
| Status = **Draft** | Open / unpaid tickets — chase waiters |
| Status = **Paid** | Completed sales |
| Waiter | See each waiter’s tickets |
| From / To = **today** | Day window |
| Summary tiles | Open drafts · Paid today · Revenue today |

Open a row → **View** to see lines and cash payment amount.

**Dashboard** cards link here for a quick pulse: open drafts and today’s cash revenue.

---

## 6. Day closing & reconciliation

![Day closing](images/coffee-shop-day-close.png)

There is **no separate “Z-report” button** yet. Closing is an **operational routine** using Orders + physical cash count.

```mermaid
flowchart TD
  A[Stop new tickets] --> B[Clear open Drafts]
  B --> C[Admin: Orders Paid today]
  C --> D[Note system cash total]
  D --> E[Count cash drawer]
  E --> F{Cash = system?}
  F -->|Yes| G[Record day close notes]
  F -->|No| H[Find variance per waiter/cashier]
  H --> C
  G --> I[End all shifts]
```

### 6.1 Floor shut-down (15–20 minutes before close)

1. Stop seating large new parties if possible.  
2. Waiters finish open tables.  
3. On **Orders**, filter **Draft** + today — drive each open ticket to **Paid** (or cancel if your process allows and the order was never served).  
4. Cashier stays last on POS until the till is counted.

### 6.2 System report (admin)

1. Open **Orders**.  
2. Branch = `Main Cafe`.  
3. Status = **Paid**.  
4. From / To = **today’s date**.  
5. Refresh and read:

| Figure | Where | Meaning |
|-------|--------|---------|
| **Paid today** | Summary tile / Dashboard | Number of paid tickets |
| **Revenue today** | Summary tile / Dashboard | Sum of paid ticket totals (ETB) |
| Per waiter | Waiter filter | That waiter’s sales for coaching / tips |
| Cash only | Payment column | Should show Cash / Paid |

Optional: photograph or export manually into a notebook:

```
Date: ________
Branch: Main Cafe
Paid tickets: ______
System cash total (ETB): ______
Cashier: Hana
Waiters on duty: Abebe, Sara, Dawit
```

### 6.3 Physical cash reconciliation

| Step | Action |
|------|--------|
| 1 | Count notes and coins in the drawer |
| 2 | Subtract **float** (opening cash you put in) |
| 3 | **Net cash** = counted − float |
| 4 | Compare **Net cash** to **Revenue today** (system) |

**Variance sheet (print or write):**

| Item | Amount (ETB) |
|------|----------------|
| A. Cash counted in drawer | |
| B. Opening float | |
| C. Net cash (A − B) | |
| D. System revenue today (Admin) | |
| E. Difference (C − D) | |
| Explained by (over/short, tips left in till, etc.) | |

- **E = 0** → day balanced.  
- **E ≠ 0** → check unpaid Drafts, voids, and each waiter filter on Orders; ask cashier for handover notes.

### 6.4 End of day checklist

- [ ] No unexpected **Draft** tickets for today  
- [ ] **Paid today** count written down  
- [ ] **Revenue today** written down  
- [ ] Cash counted and variance recorded  
- [ ] Staff end shift / log out of POS  
- [ ] Owner (optional) installs/checks Admin PWA for tomorrow morning  

---

## 7. Weekly owner habits

1. **Orders** → Paid + last 7 days — spot quiet days.  
2. Filter by waiter — coaching / fairness.  
3. Update **Menu** prices when suppliers change (remember: price = final).  
4. Rotate **shift QR** so old codes cannot be reused casually.  
5. Keep **Chapa/Telebirr** off until you officially enable wallets.

---

## 8. Troubleshooting (this scenario)

| Problem | What to do |
|---------|------------|
| VAT / tax appears on ticket | Remove tax assignment from the menu item; fix price to the final amount |
| Setup says MOR incomplete | Expected — leave MOR empty if you are not VAT / e-invoice registered |
| Chapa shows on POS | Admin → Payment gateways → disable Chapa & Telebirr |
| Cashier cannot pay | Confirm role is **Cashier** and they re-logged with a fresh shift QR |
| Orders empty for owner | Re-login so JWT includes `orders:view`; pick the correct branch |
| Open drafts after close | Pay or cancel them before locking the till total |
| Mobile tables empty (live API) | Use Account/Orders on POS for the ticket you created; admin Oversight is via **Admin → Orders** |

---

## 9. Quick reference card (print)

**Sunrise Coffee — daily card**

Morning  
1. Admin: refresh shift QR for 3 waiters + cashier  
2. Staff login on POS  

Selling  
- Prices include tax · Cash only · Always enter customer phone  

Close  
1. Clear Drafts  
2. Admin Orders → Paid + today → write revenue  
3. Count till − float = net cash  
4. Match to system · record variance  
5. End shifts  

---

*Document version: coffee-shop single-branch · cash-only · no MOR/VAT lines · MPOS admin + mobile POS.*
