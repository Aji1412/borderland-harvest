using UnityEngine;

namespace BorderlandHarvest
{
    public enum PlacementMode
    {
        None,
        MoveObject,
        BuildNewPlot,
        BuildNewHouse
    }

    /// <summary>
    /// Handles Grid-Snapped Relocation of Colony Houses & Garden Plots (Well is FIXED/locked!),
    /// plus Human Builder placement of newly commissioned Plots & Houses on the enlarged 30x22m floor.
    /// </summary>
    public class ColonyPlacementManager : MonoBehaviour
    {
        [Header("Grid Bounds (30m x 22m Enlarged Floor)")]
        public float gridStep = 2.5f;
        public Vector2 buildMinXZ = new Vector2(-10.0f, -7.5f);
        public Vector2 buildMaxXZ = new Vector2(8.5f, 7.5f);

        [Header("Visual Ghost Preview")]
        public GameObject ghostPreviewObj;
        public Renderer ghostRenderer;

        public PlacementMode CurrentMode { get; private set; } = PlacementMode.None;
        public bool IsHoldingObject => _heldPlot != null || _heldHouse != null;
        public string ActivePromptText { get; private set; } = "";

        private PlotController _heldPlot;
        private ColonyHouse _heldHouse;
        private Camera _cam;
        private Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);
        private readonly Color _validCol = new Color(0.30f, 0.85f, 0.45f, 0.55f);
        private readonly Color _invalidCol = new Color(0.88f, 0.28f, 0.28f, 0.60f);

        private void Start()
        {
            _cam = Camera.main;
            SetGhostActive(false);
        }

        public void EnterMoveMode()
        {
            CancelMode();
            CurrentMode = PlacementMode.MoveObject;
            ActivePromptText = "MODE PINDAH: Klik Rumah Koloni atau Lahan Tanam untuk dipindah (Sumur Batu TIDAK BISA dipindah). Klik Kanan = Batal.";
        }

        public void EnterBuildPlotMode()
        {
            CancelMode();
            CurrentMode = PlacementMode.BuildNewPlot;
            ActivePromptText = "TUKANG MANUSIA (+1 LAHAN): Klik lantai hijau kosong untuk membangun lahan baru. Klik Kanan = Batal.";
            SetGhostScale(new Vector3(2.3f, 0.35f, 2.3f));
            SetGhostActive(true);
        }

        public void EnterBuildHouseMode()
        {
            CancelMode();
            CurrentMode = PlacementMode.BuildNewHouse;
            ActivePromptText = "TUKANG MANUSIA (+1 RUMAH): Klik lantai hijau kosong untuk membangun Rumah Koloni (+3 Kapasitas Pekerja). Klik Kanan = Batal.";
            SetGhostScale(new Vector3(3.4f, 0.45f, 2.6f));
            SetGhostActive(true);
        }

        public void CancelMode()
        {
            if (_heldPlot != null) _heldPlot.SetSelected(false);
            if (_heldHouse != null) _heldHouse.SetMoveHighlight(false);
            _heldPlot = null;
            _heldHouse = null;
            CurrentMode = PlacementMode.None;
            ActivePromptText = "";
            SetGhostActive(false);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || CurrentMode == PlacementMode.None) return;

            if (gm.CurrentPhase != GameCyclePhase.PrepSplice || gm.IsSoftPaused)
            {
                CancelMode();
                return;
            }

            if (InputCompat.GetMouseButtonDown(1))
            {
                CancelMode();
                return;
            }

            if (PlaceholderUIStyle.IsPointerOverUI()) return;

            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Ray ray = _cam.ScreenPointToRay(InputCompat.GetMousePosition());

            // Show ghost cursor when holding an object or placing a new building
            bool needsFloorTarget = CurrentMode == PlacementMode.BuildNewPlot ||
                                    CurrentMode == PlacementMode.BuildNewHouse ||
                                    IsHoldingObject;

            Vector3 snapped = Vector3.zero;
            bool hasGroundHit = false;
            bool isSpotValid = false;

            if (needsFloorTarget && _groundPlane.Raycast(ray, out float enterDist))
            {
                Vector3 raw = ray.GetPoint(enterDist);
                snapped = SnapToGrid(raw);
                hasGroundHit = true;
                float radius = (CurrentMode == PlacementMode.BuildNewHouse || _heldHouse != null) ? 2.6f : 2.0f;
                isSpotValid = IsSpotAvailable(gm, snapped, radius, _heldPlot, _heldHouse);

                SetGhostActive(true);
                if (ghostPreviewObj != null)
                    ghostPreviewObj.transform.position = new Vector3(snapped.x, 0.22f, snapped.z);
                SetGhostColor(isSpotValid ? _validCol : _invalidCol);
            }
            else if (!needsFloorTarget)
            {
                SetGhostActive(false);
            }

            if (!InputCompat.GetMouseButtonDown(0)) return;

            // --- HANDLE LEFT CLICK ---
            if (CurrentMode == PlacementMode.MoveObject && !IsHoldingObject)
            {
                if (Physics.Raycast(ray, out RaycastHit hit, 140f))
                {
                    // Guardrail: Stone Well CANNOT be moved!
                    var well = hit.collider.GetComponentInParent<WellVisualController>();
                    if (well != null)
                    {
                        gm.hudController?.ShowToast("Sumur Batu TIDAK BISA dipindahkan karena terikat langsung pada sumber mata air!");
                        GameEvents.RaiseAudioHook("SFX_DEAL_REJECT");
                        return;
                    }

                    // Pick up Colony House
                    var house = hit.collider.GetComponentInParent<ColonyHouse>();
                    if (house != null)
                    {
                        _heldHouse = house;
                        _heldHouse.SetMoveHighlight(true);
                        SetGhostScale(new Vector3(3.4f, 0.45f, 2.6f));
                        ActivePromptText = $"MEMINDAH RUMAH #{house.houseIndex + 1}: Klik area lantai hijau untuk menaruhnya.";
                        return;
                    }

                    // Pick up Garden Plot
                    var plot = hit.collider.GetComponentInParent<PlotController>();
                    if (plot != null)
                    {
                        _heldPlot = plot;
                        _heldPlot.SetSelected(true);
                        SetGhostScale(new Vector3(2.3f, 0.35f, 2.3f));
                        ActivePromptText = $"MEMINDAH LAHAN #{plot.plotIndex + 1}: Klik area lantai hijau untuk menaruhnya.";
                        return;
                    }

                    // Clicking Lab / Seed Shop warning
                    if (hit.collider.GetComponentInParent<HybridLabBuilding>() != null ||
                        hit.collider.GetComponentInParent<SeedShopStall>() != null)
                    {
                        gm.hudController?.ShowToast("Hanya Rumah Koloni dan Lahan Tanam yang bisa dipindah tempat.");
                    }
                }
                return;
            }

            if (hasGroundHit && !isSpotValid)
            {
                gm.hudController?.ShowToast("Lokasi terhalang bangunan lain atau terlalu dekat dengan Sumur / Pagar!");
                return;
            }

            if (hasGroundHit && isSpotValid)
            {
                if (CurrentMode == PlacementMode.MoveObject)
                {
                    if (_heldHouse != null)
                    {
                        gm.RelocateHouse(_heldHouse, snapped);
                        _heldHouse.SetMoveHighlight(false);
                        _heldHouse = null;
                        SetGhostActive(false);
                        ActivePromptText = "MODE PINDAH: Klik Rumah/Lahan lain atau Klik Kanan untuk selesai.";
                    }
                    else if (_heldPlot != null)
                    {
                        gm.RelocatePlot(_heldPlot, snapped);
                        _heldPlot.SetSelected(false);
                        _heldPlot = null;
                        SetGhostActive(false);
                        ActivePromptText = "MODE PINDAH: Klik Rumah/Lahan lain atau Klik Kanan untuk selesai.";
                    }
                }
                else if (CurrentMode == PlacementMode.BuildNewPlot)
                {
                    if (gm.TryCommissionHumanBuildPlot(snapped))
                        CancelMode();
                }
                else if (CurrentMode == PlacementMode.BuildNewHouse)
                {
                    if (gm.TryCommissionHumanBuildHouse(snapped))
                        CancelMode();
                }
            }
        }

        private Vector3 SnapToGrid(Vector3 raw)
        {
            float sx = Mathf.Round(raw.x / gridStep) * gridStep;
            float sz = Mathf.Round(raw.z / gridStep) * gridStep;
            sx = Mathf.Clamp(sx, buildMinXZ.x, buildMaxXZ.x);
            sz = Mathf.Clamp(sz, buildMinXZ.y, buildMaxXZ.y);
            return new Vector3(sx, 0f, sz);
        }

        public bool IsSpotAvailable(GameManager gm, Vector3 pos, float clearanceRadius, PlotController ignorePlot, ColonyHouse ignoreHouse)
        {
            if (pos.x < buildMinXZ.x || pos.x > buildMaxXZ.x || pos.z < buildMinXZ.y || pos.z > buildMaxXZ.y)
                return false;

            bool TooClose(Vector3 other, float minDist)
            {
                float dx = pos.x - other.x;
                float dz = pos.z - other.z;
                return (dx * dx + dz * dz) < (minDist * minDist);
            }

            // Fixed stations: Well, Hybrid Lab, Seed Shop Stall
            if (gm.stoneWell != null && TooClose(gm.stoneWell.transform.position, clearanceRadius + 1.6f)) return false;
            if (gm.hybridLabBuilding != null && TooClose(gm.hybridLabBuilding.transform.position, clearanceRadius + 1.8f)) return false;
            if (gm.seedShopStall != null && TooClose(gm.seedShopStall.transform.position, clearanceRadius + 1.5f)) return false;

            // Existing Plots
            for (int i = 0; i < gm.plots.Count; i++)
            {
                var p = gm.plots[i];
                if (p == null || p == ignorePlot) continue;
                if (TooClose(p.transform.position, clearanceRadius + 0.85f)) return false;
            }

            // Existing Colony Houses
            for (int i = 0; i < gm.colonyHouses.Count; i++)
            {
                var h = gm.colonyHouses[i];
                if (h == null || h == ignoreHouse) continue;
                if (TooClose(h.transform.position, clearanceRadius + 1.45f)) return false;
            }

            return true;
        }

        private void SetGhostActive(bool active)
        {
            if (ghostPreviewObj != null) ghostPreviewObj.SetActive(active);
        }

        private void SetGhostScale(Vector3 scale)
        {
            if (ghostPreviewObj != null) ghostPreviewObj.transform.localScale = scale;
        }

        private void SetGhostColor(Color c)
        {
            if (ghostRenderer == null || ghostRenderer.material == null) return;
            var mat = ghostRenderer.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
        }
    }
}
