using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Human Builder NPC dispatched from the Borderland Gate whenever the player commissions
    /// a new Colony House or Garden Plot via a Human Builder Contract!
    /// </summary>
    public class HumanBuilderNPC : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public BillboardSprite billboard;
        public EmoticonBubbleController emoticonBubble;
        public SpriteRenderer hammerIcon;
        public float moveSpeed = 5.2f;

        private enum BuilderStep { Idle, WalkToSite, Building, ReturnToGate }

        private BuilderStep _step = BuilderStep.Idle;
        private Vector3 _gateSpawn;
        private Vector3 _sitePos;
        private float _buildTimer;
        private System.Action _onBuildComplete;

        public void SetupGateSpawn(Vector3 gateSpawnPos)
        {
            _gateSpawn = gateSpawnPos;
            transform.position = _gateSpawn;
            gameObject.SetActive(false);
        }

        public void DispatchBuildJob(Vector3 targetSitePos, System.Action onComplete)
        {
            _sitePos = targetSitePos + new Vector3(0f, 0f, -1.4f);
            _onBuildComplete = onComplete;
            transform.position = _gateSpawn;
            gameObject.SetActive(true);
            _step = BuilderStep.WalkToSite;
            if (hammerIcon != null) hammerIcon.enabled = true;
            emoticonBubble?.SetPassiveEmotion(EmotionType.Coin);
            emoticonBubble?.ShowBurst(EmotionType.Coin, 2.0f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_step == BuilderStep.WalkToSite)
            {
                if (MoveStep(_sitePos, dt))
                {
                    _step = BuilderStep.Building;
                    _buildTimer = 1.6f;
                    if (billboard != null) billboard.isMoving = false;
                    emoticonBubble?.SetPassiveEmotion(EmotionType.Sparkle);
                    emoticonBubble?.ShowBurst(EmotionType.Sparkle, 1.8f);
                }
            }
            else if (_step == BuilderStep.Building)
            {
                _buildTimer -= dt;
                // Little construction hop
                if (hammerIcon != null)
                {
                    float swing = Mathf.Sin(Time.unscaledTime * 16f) * 28f;
                    hammerIcon.transform.localRotation = Quaternion.Euler(0f, 0f, swing);
                }
                if (_buildTimer <= 0f)
                {
                    var cb = _onBuildComplete;
                    _onBuildComplete = null;
                    cb?.Invoke();
                    emoticonBubble?.ShowBurst(EmotionType.Happy, 2.2f);
                    _step = BuilderStep.ReturnToGate;
                }
            }
            else if (_step == BuilderStep.ReturnToGate)
            {
                if (MoveStep(_gateSpawn, dt))
                {
                    _step = BuilderStep.Idle;
                    if (billboard != null) billboard.isMoving = false;
                    gameObject.SetActive(false);
                }
            }
        }

        private bool MoveStep(Vector3 target, float dt)
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (spriteRenderer != null && Mathf.Abs(to.x) > 0.05f)
                spriteRenderer.flipX = to.x < 0f;
            if (billboard != null) billboard.isMoving = true;

            float step = moveSpeed * dt;
            if (to.magnitude <= step + 0.08f)
            {
                transform.position = new Vector3(target.x, transform.position.y, target.z);
                return true;
            }
            transform.position += to.normalized * step;
            return false;
        }
    }
}
