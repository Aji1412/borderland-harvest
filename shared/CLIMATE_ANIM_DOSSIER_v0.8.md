# Pembaruan Sistem v0.8 (Makarov + Erza + Jellal + Freed)

## 1. Siklus Iklim Tiap 4 Hari & Tahap Pertumbuhan (Biji -> Tunas -> Panen)
- **Pergantian Iklim Setiap 4 Hari:**
  - **Hari 1–4:** Cuaca Stabil (`Evap 0.6`, `Temp 28`)
  - **Hari 5–8:** Penyusutan Air (`Evap 2.0`, `Temp 32`)
  - **Hari 9–12:** Gelombang Panas (`Evap 1.4`, `Temp 55`)
  - Hari 13+ kembali berotasi setiap 4 hari.
- **Tahap Pertumbuhan Tanaman (`PlotController.cs` + DOTS):**
  - **Hari 1 (Ditanam):** Menampilkan sprite **Biji (`crop_seed_planted.png`)**. Jika disiram dan bertahan melewati malam pertama, biji otomatis tumbuh menjadi **Tunas (`crop_seedling.png`)**.
  - **Hari 2:** Tunas berkembang menjadi **Dewasa -> Siap Panen** (`GrowTimeSeconds = 105s`, melambat ke `30%` bila air `< 15`).

## 2. Panel Inventaris 3 Tab (`Inventaris (I)`)
- **Tab 1 — Biji Dasar:** Seluruh 4 benih dasar, stok `x/12`, stat lengkap, tombol `Pilih Tanam` & `Beli 1`.
- **Tab 2 — Gabungan Biji / Hibrida:** Seluruh 6 kombinasi hibrida lengkap dengan resep induk (`Induk A + Induk B`), stok `x/12`, status sudah/belum diracik, stat DOTS, dan pintasan `Racik Resep Ini di Lab`.
- **Tab 3 — Gudang Panen & Pangan:** Seluruh stok panen (`Mutu`, `Seram`, `Wajar`), tombol `Olah -> +2 Pangan`, dan status `FoodStock`.

## 3. Animasi Pekerja, Jeda Malam Tidur & Variabel Bangun Lebih Pagi
- **`WorkerAnimationController.cs`:** Animasi prosedural *Idle* (bernapas + menengok), *Walk* (hop + ayunan), *Watering* (miring menyiram + sprite gembor air + percikan tetesan air), *Harvesting*, dan *Sleeping*.
- **Jalan Mondar-Mandir Random (`WanderingState`):** Saat tidak ada tugas, pekerja otomatis jalan santai ke titik acak di halaman koloni dan langsung berhenti bila ada petak yang perlu disiram/dipanen.
- **Jeda Malam Tidur (`NightSleepState` — 21:00 -> 06:00):**
  - Default `14` detik nyata (bisa diatur di Inspector `GameManager.nightDurationSeconds` hingga hitungan menit penuh, dan ada tombol `> Percepat Pagi`).
  - Cahaya meredup ke malam bulan purnama lalu menghangat saat fajar (`HD2DAtmosphereController`).
  - **Variabel Bangun Lebih Pagi (`WorkerSO.isEarlyRiser` & `wakeUpProgress`):** **Kibo** & **Lina** bangun pukul **`04:30`** (sebelum pekerja normal `06:00`), mendapat bonus pagi `+15%`, dan langsung menyiram petak kering saat fajar!

## 4. Dossier Lengkap & Hubungan Antar Koloni Saat Rekrut
- Pemain dapat **memilih kandidat mana yang mau dipekerjakan** (`Tori`, `Gora`, `Lina`, dst.) beserta penjelasan **Kelebihan (+)**, **Kekurangan (-)**, **Masa Lalu**, **Perilaku & Jam Bangun**, **Personal**, dan **Hubungan Antar Koloni** (`Sahabat`/`Rekan Akrab` = `+4 Mood` pagi; `Pembimbing` = `+3 Mood`; `Rival Ringan` = `-3 Mood` saat lelah).
