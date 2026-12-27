# Koperasi Perbatasan (*Borderland Harvest*)

Game 2.5D HD-2D (*Colony Management*, *Hybridization*, & *Turn-Based Negotiation*) untuk target edukasi **10–14 tahun** (SD Kelas 5 – SMP Kelas 8) dengan milestone **GEMASTIK / KMIPN** (demo *vertical slice* 5–10 menit).

Repository **Dungeon** ini menyimpan **baseline kode Unity `v0.8` yang utuh** (`39` file C#, `9.455` baris) beserta **dokumen & kontrak `v0.9 Locked`** sebelum refactor/implementasi Sprint 4A dimulai.

---

## Cara Membuka di Unity Hub (Pertama Kali)

> **Catatan:** VM cloud tidak memiliki Unity Editor, sehingga folder `Library/`, file `ProjectSettings/*.asset`, dan `.meta` dibuat otomatis saat pertama kali dibuka di Unity 6.4 lokal Anda.

1. **Clone repo:**
   ```bash
   git clone https://github.com/Aji1412/borderland-harvest.git
   ```
2. **Buka di Unity Hub:**
   - Klik **Add** → **Add project from disk** → pilih folder `borderland-harvest`.
   - Buka dengan **Unity 6.4 (`6000.4.x`)**.
   - Tunggu proses impor dan kompilasi hingga selesai (**0 error merah**).
3. **Jalankan setup scene bawaan `v0.8`:**
   - Klik menu **`Borderland Harvest > 0. Install & Enable New Input System (Fix Warning)`** *(restart Unity bila diminta)*.
   - Klik menu **`Borderland Harvest > 1. Build All Data & 2.5D Placeholder Scene`**.
   - Tekan **Play**.
4. **Commit baseline `.meta` & `ProjectSettings/`:**
   - Setelah proyek terbuka bersih di Unity 6.4, commit & push file `.meta` serta `ProjectSettings/*.asset` hasil generate otomatis sebelum memulai Sprint 4A.

*(Detail setup awal placeholder `v0.8` tersedia di [README_SETUP.md](README_SETUP.md)).*

---

## Dokumen & Kontrak `v0.9 Locked`

- **GDD `v0.9` (Source of Truth):** [docs/GDD_v0.9.md](docs/GDD_v0.9.md)
- **Rencana Audit, Refactor & Migrasi `v0.9`:** [docs/V09_MIGRATION_PLAN.md](docs/V09_MIGRATION_PLAN.md)
- **Kontrak Gate 01 (`CONTEXT.md`):** [01_scope/CONTEXT.md](01_scope/CONTEXT.md)
- **Design Tokens (`atelier-borderland`, WCAG AA):** [shared/brand_tokens.json](shared/brand_tokens.json)
- **Arsitektur & Balancing `v0.8`:** [shared/CLIMATE_ANIM_DOSSIER_v0.8.md](shared/CLIMATE_ANIM_DOSSIER_v0.8.md), [shared/DOTS_ARCHITECTURE.md](shared/DOTS_ARCHITECTURE.md), [shared/ECONOMY_CAPS_v0.7.md](shared/ECONOMY_CAPS_v0.7.md)

## Aturan Wajib Audio Manual DAW (Zero AI Audio)

Seluruh BGM, Ambience, SFX, dan Foley final **dilarang keras** menggunakan generator audio AI. Semua stem dikerjakan manual di DAW (`48kHz / 24-bit WAV`):

- **Cue Sheet Lengkap (19 cue):** [Assets/_Project/Audio/audio_cue_sheet.csv](Assets/_Project/Audio/audio_cue_sheet.csv)
- **REAPER Region Import CSV:** [Assets/_Project/Audio/reaper_markers.csv](Assets/_Project/Audio/reaper_markers.csv)

## Catatan Status Kode Saat Ini

- Baseline `v0.8` sengaja dipertahankan **belum diubah** pada commit awal ini (tanpa edit `.cs` maupun `Packages/manifest.json`).
- Instalasi paket **URP** dan **TextMeshPro (`com.unity.ugui`)** dilakukan di Sprint 4C lewat **Package Manager Unity 6.4** agar versi paket selalu valid.
- Repo Control Plane Fairy Tail: `Aji1412/my-ai-guild` (hanya berisi dokumen ringan, bebas binary/aset berat).
