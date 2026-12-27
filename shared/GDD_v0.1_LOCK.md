# GDD v2 + Balancing Sheet Placeholder v0.1 (Locked by Makarov)

## 1. Core Loop & Dual-Channel Trade
- **Fase 1 (`01_Briefing` -> `02_PrepSplice` -> `03_ColonySim`):**
  - 1 hari = `60` detik (`1x`), `GrowTime` = `45` detik.
  - Bencana: Siklus 1 Normal (`Evap 0.6`, `Temp 28`), Siklus 2 Penyusutan Air (`Evap 2.0`, `Temp 32`), Siklus 3 Gelombang Panas (`Evap 1.4`, `Temp 55`).
  - **Pintu 1 (`InboundVisit`):** Pedagang muncul di gerbang pada detik ke-15 dengan notif `[!]` bertimer (`20-30s`) + Soft Pause.
- **Fase 2 (`04_Negotiation` OutboundBazaar -> `05_CycleDebrief`):**
  - **Pintu 2 (`OutboundBazaar`):** Menggunakan mesin yang sama (`MarketTransactionService`) & modal terpusat (`TradeEventModalUI`).

## 2. Rumus Terkunci v0.1
- **Hibridisasi (`Half-Up`):** `0.65 * max + 0.35 * min`, `WaterNeed_hyb = round((A+B)/2 * 1.10)` (skala `10-25`, dibagi `10f` per detik), `Spookiness_hyb = round(0.5*(A+B) + 5)`.
- **Drain & DroughtResist:** `Drain = WaterNeedRate + EvapRate * (1 - ShadeBonus) * (1 - clamp(DroughtResist/150, 0, 0.65))` (dikurangi `35%` jika `TECH_DRIP_PIPE_LV1` aktif).
- **HeatStress (Koreksi 0.15):** `max(0, EnvTemp - (HeatResist + CoolingBonus)) * 0.15`.
- **Negosiasi:** `FairPrice = 20 + round(Quality * 0.5)`, `S >= 55` Accepted, `35 <= S < 55` Counter-Offer (`-20%`), `S < 35` Rejected.

## 3. Pekerja: Mood, Resign (Grace 1 Siklus), Riset (`Kenali`) & Rekrut
- `Energy` (`0-100`): turun `2.5/dtk` kerja, pulih `15/dtk` istirahat, auto-rest `< 20` sampai `>= 80`.
- `Mood` (`0-100`, awal `70`): peringatan `< 25`, resign akhir siklus jika bertahan `0` selama 1 siklus penuh setelah peringatan.
- `Kenali`: membuka 1 Masa Lalu tersembunyi (gratis 1x/siklus atau `10` koin).
- Rekrut: muncul pelamar di Gerbang saat pekerja aktif `< 3` (`25` koin; gratis darurat jika pekerja `<= 1` dan koin `< 25`).
