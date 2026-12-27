using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// HD-2D Atmosphere Controller (v0.8):
    /// Supports 4-day climate presets (Normal, WaterDrop, HeatWave) AND smooth Moonlit Night -> Dawn transitions
    /// during the NightSleep phase when colony workers rest & Early Risers wake up at 04:30!
    /// </summary>
    public class HD2DAtmosphereController : MonoBehaviour
    {
        public Light directionalLight;
        public Transform[] godRayPlanes;
        public ParticleSystem ambientMotes;

        [Header("Day Climate Presets")]
        public Color normalSun = new Color(1.00f, 0.94f, 0.78f);
        public Color normalSkyAmbient = new Color(0.32f, 0.38f, 0.48f);
        public Color normalGroundAmbient = new Color(0.14f, 0.16f, 0.11f);
        public Color normalFog = new Color(0.11f, 0.13f, 0.10f);

        public Color droughtSun = new Color(1.00f, 0.84f, 0.56f);
        public Color droughtSkyAmbient = new Color(0.42f, 0.36f, 0.28f);
        public Color droughtFog = new Color(0.19f, 0.15f, 0.10f);

        public Color heatSun = new Color(1.00f, 0.56f, 0.36f);
        public Color heatSkyAmbient = new Color(0.48f, 0.24f, 0.20f);
        public Color heatFog = new Color(0.22f, 0.10f, 0.08f);

        [Header("Moonlit Night & Early Dawn Presets")]
        public Color nightMoonLight = new Color(0.26f, 0.36f, 0.68f);
        public Color nightSkyAmbient = new Color(0.10f, 0.13f, 0.24f);
        public Color nightFog = new Color(0.05f, 0.06f, 0.12f);

        public Color dawnLight = new Color(0.95f, 0.66f, 0.52f);
        public Color dawnSkyAmbient = new Color(0.28f, 0.25f, 0.38f);

        private Color _targetSun;
        private Color _targetSky;
        private Color _targetFog;
        private float _targetIntensity = 1.42f;
        private bool _isNightMode;
        private Vector3[] _rayBasePositions;

        private void Awake()
        {
            _targetSun = normalSun;
            _targetSky = normalSkyAmbient;
            _targetFog = normalFog;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientGroundColor = normalGroundAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 46f;

            if (godRayPlanes != null)
            {
                _rayBasePositions = new Vector3[godRayPlanes.Length];
                for (int i = 0; i < godRayPlanes.Length; i++)
                {
                    if (godRayPlanes[i] != null) _rayBasePositions[i] = godRayPlanes[i].localPosition;
                }
            }
        }

        private void OnEnable()
        {
            GameEvents.OnCycleChanged += HandleCycleChanged;
            GameEvents.OnDisasterTriggered += ApplyDisasterAtmosphere;
        }

        private void OnDisable()
        {
            GameEvents.OnCycleChanged -= HandleCycleChanged;
            GameEvents.OnDisasterTriggered -= ApplyDisasterAtmosphere;
        }

        private void HandleCycleChanged(int cycle, GameCyclePhase phase)
        {
            if (phase == GameCyclePhase.NightSleep)
            {
                SetNightProgress(0f);
                return;
            }
            _isNightMode = false;
            SetGodRaysVisible(true);
            var dis = GameManager.Instance != null ? GameManager.Instance.CurrentDisaster : null;
            ApplyDisasterAtmosphere(dis);
        }

        public void SetNightProgress(float progress01)
        {
            _isNightMode = true;
            float p = Mathf.Clamp01(progress01);
            // 0.0..0.55 = Deep Moonlit Night (21:00 -> 04:30); 0.55..1.0 = Early Dawn Warming (04:30 -> 06:00)
            if (p < 0.55f)
            {
                _targetSun = nightMoonLight;
                _targetSky = nightSkyAmbient;
                _targetFog = nightFog;
                _targetIntensity = 0.42f;
                SetGodRaysVisible(false);
                TintMotes(new Color(0.72f, 0.85f, 1.0f, 0.55f));
            }
            else
            {
                float dawnT = (p - 0.55f) / 0.45f;
                _targetSun = Color.Lerp(nightMoonLight, dawnLight, dawnT);
                _targetSky = Color.Lerp(nightSkyAmbient, dawnSkyAmbient, dawnT);
                _targetFog = Color.Lerp(nightFog, normalFog, dawnT);
                _targetIntensity = Mathf.Lerp(0.42f, 1.05f, dawnT);
                SetGodRaysVisible(dawnT > 0.35f);
                TintMotes(new Color(1.0f, 0.86f, 0.62f, 0.65f));
            }
        }

        public void ApplyDisasterAtmosphere(DisasterSO dis)
        {
            if (_isNightMode) return;
            bool isDrought = dis != null && dis.disasterId == "DIS_WATERDROP";
            bool isHeat = dis != null && dis.disasterId == "DIS_HEATWAVE";

            if (isHeat)
            {
                _targetSun = heatSun;
                _targetSky = heatSkyAmbient;
                _targetFog = heatFog;
                _targetIntensity = 1.65f;
                TintMotes(new Color(1.0f, 0.52f, 0.22f, 0.85f));
            }
            else if (isDrought)
            {
                _targetSun = droughtSun;
                _targetSky = droughtSkyAmbient;
                _targetFog = droughtFog;
                _targetIntensity = 1.55f;
                TintMotes(new Color(0.92f, 0.80f, 0.52f, 0.72f));
            }
            else
            {
                _targetSun = normalSun;
                _targetSky = normalSkyAmbient;
                _targetFog = normalFog;
                _targetIntensity = 1.42f;
                TintMotes(new Color(1.0f, 0.94f, 0.68f, 0.70f));
            }
        }

        private void SetGodRaysVisible(bool visible)
        {
            if (godRayPlanes == null) return;
            for (int i = 0; i < godRayPlanes.Length; i++)
            {
                if (godRayPlanes[i] != null) godRayPlanes[i].gameObject.SetActive(visible);
            }
        }

        private void TintMotes(Color col)
        {
            if (ambientMotes == null) return;
            var main = ambientMotes.main;
            main.startColor = col;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (directionalLight != null)
            {
                directionalLight.color = Color.Lerp(directionalLight.color, _targetSun, dt * 2.5f);
                directionalLight.intensity = Mathf.Lerp(directionalLight.intensity, _targetIntensity, dt * 2.5f);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, _targetSky, dt * 2.5f);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, _targetSky * 0.78f, dt * 2.5f);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, _targetFog, dt * 2.5f);

            if (godRayPlanes != null && _rayBasePositions != null)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < godRayPlanes.Length; i++)
                {
                    if (godRayPlanes[i] == null || !godRayPlanes[i].gameObject.activeSelf) continue;
                    float sway = Mathf.Sin(t * 0.45f + i * 1.9f) * 0.35f;
                    godRayPlanes[i].localPosition = _rayBasePositions[i] + new Vector3(sway, 0f, 0f);
                }
            }
        }
    }
}
