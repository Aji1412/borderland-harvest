using UnityEngine;

namespace BorderlandHarvest
{
    public enum WorkerAnimState
    {
        Idle,
        Walk,
        Watering,
        Harvesting,
        Sleeping
    }

    /// <summary>
    /// Procedural HD-2D Pixel Character Animator (v0.8):
    /// - Idle: gentle breathing squash-and-stretch + periodic curious look-around flip
    /// - Walk: crisp Octopath stride hop + subtle body lean
    /// - Watering: tilted pouring lean + animated Watering Can & sparkling water splash droplets!
    /// - Harvesting: energetic crouch-and-pull bounce
    /// - Sleeping: soft tucked-in slow breathing inside/beside Colony House
    /// </summary>
    public class WorkerAnimationController : MonoBehaviour
    {
        public Transform spriteTransform;
        public SpriteRenderer spriteRenderer;
        public SpriteRenderer wateringCanRenderer;
        public SpriteRenderer waterSplashRenderer;

        public WorkerAnimState CurrentAnim { get; private set; } = WorkerAnimState.Idle;

        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one * 1.48f;
        private float _animClock;
        private float _idleLookTimer;

        private void Awake()
        {
            if (spriteTransform != null)
            {
                _baseLocalPos = spriteTransform.localPosition;
                _baseLocalScale = spriteTransform.localScale;
            }
            if (wateringCanRenderer != null) wateringCanRenderer.enabled = false;
            if (waterSplashRenderer != null) waterSplashRenderer.enabled = false;
            _idleLookTimer = Random.Range(2.0f, 4.5f);
        }

        public void SetAnimState(WorkerAnimState next)
        {
            if (CurrentAnim == next) return;
            CurrentAnim = next;
            _animClock = 0f;

            bool showWaterProp = (CurrentAnim == WorkerAnimState.Watering);
            if (wateringCanRenderer != null) wateringCanRenderer.enabled = showWaterProp;
            if (waterSplashRenderer != null) waterSplashRenderer.enabled = showWaterProp;
        }

        private void LateUpdate()
        {
            if (spriteTransform == null) return;
            float dt = (GameManager.Instance != null && GameManager.Instance.IsSoftPaused) ? 0f : Time.unscaledDeltaTime;
            _animClock += dt;

            float dirSign = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
            Vector3 posOffset = Vector3.zero;
            Vector3 scaleMult = Vector3.one;
            float zTilt = 0f;

            switch (CurrentAnim)
            {
                case WorkerAnimState.Idle:
                {
                    // Gentle pixel breathing pulse
                    float breath = Mathf.Sin(_animClock * 2.8f);
                    scaleMult = new Vector3(1f - breath * 0.025f, 1f + breath * 0.035f, 1f);
                    _idleLookTimer -= dt;
                    if (_idleLookTimer <= 0f)
                    {
                        _idleLookTimer = Random.Range(2.8f, 5.2f);
                        if (spriteRenderer != null) spriteRenderer.flipX = !spriteRenderer.flipX;
                    }
                    break;
                }

                case WorkerAnimState.Walk:
                {
                    float hop = Mathf.Abs(Mathf.Sin(_animClock * 11.5f));
                    posOffset.y = hop * 0.11f;
                    scaleMult = new Vector3(1f + (1f - hop) * 0.05f, 1f + hop * 0.06f, 1f);
                    zTilt = Mathf.Sin(_animClock * 11.5f) * 5.5f;
                    break;
                }

                case WorkerAnimState.Watering:
                {
                    float pour = Mathf.Sin(_animClock * 6.5f);
                    posOffset.y = Mathf.Abs(pour) * 0.04f;
                    scaleMult = new Vector3(1.04f, 0.96f + pour * 0.03f, 1f);
                    zTilt = -dirSign * (8f + pour * 6f);

                    if (wateringCanRenderer != null)
                    {
                        wateringCanRenderer.flipX = (dirSign < 0f);
                        wateringCanRenderer.transform.localPosition = new Vector3(dirSign * 0.42f, 0.56f + pour * 0.04f, -0.05f);
                        wateringCanRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, -dirSign * (18f + pour * 14f));
                    }
                    if (waterSplashRenderer != null)
                    {
                        float dropPhase = (_animClock * 2.8f) % 1f;
                        waterSplashRenderer.transform.localPosition = new Vector3(
                            dirSign * (0.78f + dropPhase * 0.22f),
                            0.50f - dropPhase * 0.34f,
                            -0.06f);
                        float splashScale = 0.48f + Mathf.Sin(dropPhase * Mathf.PI) * 0.22f;
                        waterSplashRenderer.transform.localScale = Vector3.one * splashScale;
                        Color sc = waterSplashRenderer.color;
                        sc.a = 1f - dropPhase * 0.65f;
                        waterSplashRenderer.color = sc;
                    }
                    break;
                }

                case WorkerAnimState.Harvesting:
                {
                    float pull = Mathf.Sin(_animClock * 9.0f);
                    posOffset.y = Mathf.Max(0f, pull) * 0.09f;
                    scaleMult = new Vector3(1f - pull * 0.07f, 1f + pull * 0.08f, 1f);
                    zTilt = pull * 6f;
                    break;
                }

                case WorkerAnimState.Sleeping:
                {
                    float slowBreath = Mathf.Sin(_animClock * 1.6f);
                    scaleMult = new Vector3(0.92f + slowBreath * 0.03f, 0.84f - slowBreath * 0.03f, 1f);
                    posOffset.y = -0.04f;
                    break;
                }
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = CurrentAnim == WorkerAnimState.Sleeping
                    ? new Color(0.70f, 0.76f, 0.92f, 0.92f)
                    : Color.white;
            }

            spriteTransform.localPosition = _baseLocalPos + posOffset;
            spriteTransform.localScale = new Vector3(
                _baseLocalScale.x * scaleMult.x,
                _baseLocalScale.y * scaleMult.y,
                _baseLocalScale.z);

            // Apply subtle Z roll after billboard facing
            Vector3 eul = spriteTransform.localEulerAngles;
            spriteTransform.localEulerAngles = new Vector3(eul.x, eul.y, zTilt);
        }
    }
}
