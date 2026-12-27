# Koperasi Perbatasan (Borderland Harvest) — Unity 2.5D Placeholder v0.8
**(Iklim Tiap 4 Hari + Biji->Tunas + Inventaris 3 Tab + Animasi Pekerja & Tidur Malam + Dossier Rekrut Lengkap)**

## Pembaruan Utama v0.8
1. **Iklim Berganti Tiap 4 Hari & Tahap Biji -> Tunas:**
   - Hari 1–4 Cuaca Stabil -> Hari 5–8 Penyusutan Air -> Hari 9–12 Gelombang Panas (berotasi tiap 4 hari dengan hitung mundur di HUD kiri atas).
   - Hari 1 tanaman berwujud **Biji (`crop_seed_planted.png`)**, disiram lalu bertunas menjadi **Tunas** di akhir Hari 1 / fajar Hari 2, dan siap panen di Hari 2!
2. **Sistem Inventaris (`Inventaris (I)`):**
   - Lihat semua **Biji Dasar**, seluruh **6 Gabungan Biji / Hibrida beserta resep induknya**, dan **Gudang Panen & Pangan** dalam satu jendela 3 tab.
3. **Animasi Pekerja, Jalan Random, Tidur Malam & Bangun Lebih Pagi:**
   - Animasi **Idle** (napas + menengok), **Jalan Mondar-Mandir Random** saat senggang, dan **Menyiram** lengkap dengan gembor & percikan air!
   - Akhir hari masuk ke fase **Malam Tidur (`21:00 -> 06:00`)** di mana koloni pulang ke rumah untuk tidur (durasi `nightDurationSeconds` bisa diatur di Inspector `GameManager`, plus tombol `> Percepat Pagi`).
   - Variabel **Bangun Lebih Pagi (`isEarlyRiser`)**: **Kibo** & **Lina** bangun pukul **04:30** untuk mulai menyiram petak kering di waktu fajar!
4. **Dossier Lengkap Pilihan Rekrutmen & Hubungan Antar Koloni:**
   - Pilih kandidat pekerja yang diinginkan di **Bangun / Rekrut** (atau pop-up Gerbang) dengan informasi lengkap: **Kelebihan, Kekurangan, Masa Lalu, Perilaku/Jam Bangun, Personal, dan Hubungan Antar Koloni** (beserta sinergi mood nyata di dalam koloni!).

## Cara Update Cepat dari v0.7 ke v0.8
1. Hapus folder lama `Assets/_Project/Scripts` dan `Assets/_Project/Data_SO`.
2. Salin seluruh folder **`Assets/_Project`** dari ZIP **`v0.8`** ke dalam **`Assets/`** proyek Unity (timpa file lama).
3. Tunggu kompilasi selesai (**0 error merah**).
4. Klik menu atas **`Borderland Harvest > 1. Build All Data & 2.5D Placeholder Scene`**.
5. Tekan **Play**!
