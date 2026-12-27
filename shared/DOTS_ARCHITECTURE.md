# DOTS Calculation Architecture (Makarov + Jellal)

## Mengapa DOTS Jobs + NativeArray SoA (Bukan Full Entities SubScene)?
Untuk skala *vertical slice* (6 petak, 3 pekerja, 2.5D Hybrid) di **Unity 6.4 (`6000.4.x`)**:
- Memasang `com.unity.entities` + SubScene Baking hanya untuk 6 petak berisiko memicu konflik versi paket & kerumitan *hybrid rendering* sprite 2D.
- Memakai **DOTS Core Job System (`Unity.Jobs`) + `NativeArray<T>` (`Unity.Collections`) + Unmanaged Blittable Structs** memberi manfaat nyata DOTS (**zero per-frame GC allocation**, memori datar ramah *CPU cache*, eksekusi paralel `IJobParallelFor`) dengan **0 risiko konflik paket** di Unity 6.4!

## 4 DOTS Jobs Aktif (`Assets/_Project/Scripts/DOTS/`)
1. `PlotEnvironmentTickJob : IJobParallelFor` — Menghitung drain air (`DroughtResist`, `ShadeBonus`, `DripPipe -35%`), `DroughtStress`, `HeatStress (0.15x)`, `Health`, dan `GrowthProgress` secara paralel untuk seluruh petak.
2. `WorkerAmbientMoodJob : IJobParallelFor` — Menghitung pengurangan mood pekerja dari bencana, sifat (*Trait*), dan masa lalu tersembunyi (*Background*) secara paralel.
3. `HybridizeSeedJob : IJob` — Menghitung penggabungan atribut benih deterministik (`0.65*max + 0.35*min`, `WaterNeed * 1.10`, `Spookiness + 5`).
4. `NegotiationEvalJob : IJob` — Menghitung model *Trust-Suspicion* (`Susp_eff`, `PriceFactor`, skor `S`, *Counter-Offer* `-20%`, penalti pemerasan).

## Upgrade Opsional ke Native Burst
Klik menu **`Borderland Harvest > 2. Optional: Install Burst Compiler`**, lalu tambahkan `HAS_BURST` ke *Scripting Define Symbols* agar seluruh atribut `[BurstCompile]` langsung aktif.
