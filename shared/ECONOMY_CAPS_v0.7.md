# Economy Caps, Hunger & Human Builder Contract (v0.7 — Makarov)

| Sistem | Minimum | Maksimum | Mekanik Anti-Timbun |
| :--- | :---: | :---: | :--- |
| **Kas / Uang (`Coins`)** | `0g` | `500g` | Mulai `65g`; kelebihan dipotong cap agar kas berputar ke Pangan, Gaji, Rumah, Lahan & Teknologi. |
| **Biji-Bijian (`SeedInventory`)** | `0` | `12`/jenis (`36` total) | Dicek di Toko Bibit & Lab Hibridisasi. |
| **Gudang Panen (`Warehouse`)** | `0` | `12` panen | Overflow panen langsung diolah jadi `+1 Pangan` agar tidak menimbun. |
| **Stok Makanan (`FoodStock`)** | `0` | `20` porsi | Mulai `6` porsi. Beli di Pasar (`+3 = 15g`, `+6 = 28g`) atau olah `1 Panen -> +2 Pangan`. |
| **Lapar Pekerja (`Hunger`)** | `0%` | `100%` | Dihitung paralel di **DOTS** (`-1.1/dtk`). Auto-makan saat `< 35%`; kelaparan (`< 25%`) turunkan Mood `-1.2/dtk` + emoticon `Hungry`. |
| **Gaji Siklus (`CycleWage`)** | `5g` | `15g` / pekerja | Dibayar otomatis tiap akhir siklus; gagal bayar -> `Mood -30` + emoticon `Angry`. |
| **Biaya Beli / Rekrut Koloni** | `20g` *(0g darurat)* | `45g` | Dinamis `20 + workers*5` (dibatasi `20..45g`). |
| **Kapasitas Koloni & Rumah** | `1` rumah (`3` slot) | `3` rumah (`6` pekerja unik) | Tambah Rumah wajib kontrak **Tukang Manusia** (`Trust >= 30`, `55g–85g`, `-1 Pangan`). |
| **Lahan Tanam (`Plots`)** | `6` petak | `12` petak | Tambah Lahan wajib kontrak **Tukang Manusia** (`Trust >= 20`, `25g–40g`). |
| **Sumur Batu (`Stone_Well`)** | `1` (Tetap) | `1` (Terkunci) | **TIDAK BISA DIPINDAH**; hanya Rumah Koloni & Lahan Tanam yang bisa dipindah di lantai `30m x 22m`. |
