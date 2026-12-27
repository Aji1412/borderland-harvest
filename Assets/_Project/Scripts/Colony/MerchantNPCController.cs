using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Simple 2-waypoint straight gate movement for InboundVisit merchants & WorkerRecruit applicants,
    /// now equipped with World-Space Pixel Emoticon Bubbles showing buyer feelings at the Gate!
    /// </summary>
    public class MerchantNPCController : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public BillboardSprite billboard;
        public EmoticonBubbleController emoticonBubble;
        public float moveSpeed = 3.2f;

        private Vector3 _spawnPos;
        private Vector3 _stopPos;
        private bool _entering;
        private bool _leaving;

        public void SetupGatePoints(Vector3 spawnPos, Vector3 stopPos)
        {
            _spawnPos = spawnPos;
            _stopPos = stopPos;
            transform.position = _spawnPos;
            gameObject.SetActive(false);
        }

        public void Arrive(Sprite npcSprite, EmotionType initialEmotion = EmotionType.Suspicious)
        {
            if (spriteRenderer != null && npcSprite != null)
                spriteRenderer.sprite = npcSprite;
            transform.position = _spawnPos;
            gameObject.SetActive(true);
            _entering = true;
            _leaving = false;
            emoticonBubble?.SetPassiveEmotion(initialEmotion);
            emoticonBubble?.ShowBurst(initialEmotion, 2.2f);
        }

        public void ReactEmotion(EmotionType emotion, float duration = 2.5f)
        {
            emoticonBubble?.SetPassiveEmotion(emotion);
            emoticonBubble?.ShowBurst(emotion, duration);
        }

        public void Depart()
        {
            if (!gameObject.activeSelf) return;
            _entering = false;
            _leaving = true;
        }

        private void Update()
        {
            if (_entering)
            {
                MoveToward(_stopPos, () => _entering = false);
            }
            else if (_leaving)
            {
                MoveToward(_spawnPos, () =>
                {
                    _leaving = false;
                    gameObject.SetActive(false);
                });
            }
        }

        private void MoveToward(Vector3 target, System.Action onArrive)
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (spriteRenderer != null && Mathf.Abs(to.x) > 0.05f)
                spriteRenderer.flipX = to.x < 0f;

            if (billboard != null) billboard.isMoving = true;

            float step = moveSpeed * Time.deltaTime;
            if (to.magnitude <= step + 0.05f)
            {
                transform.position = new Vector3(target.x, transform.position.y, target.z);
                if (billboard != null) billboard.isMoving = false;
                onArrive?.Invoke();
            }
            else
            {
                transform.position += to.normalized * step;
            }
        }
    }
}
