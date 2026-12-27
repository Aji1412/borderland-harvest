using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Floating 2.5D HD-2D pixel speech-bubble emoticon above Colony Workers and Gate Merchants.
    /// Supports passive mood state + burst reaction animations with squash-and-stretch pop!
    /// </summary>
    public class EmoticonBubbleController : MonoBehaviour
    {
        public SpriteRenderer bubbleRenderer;
        public float baseScale = 0.72f;
        public float floatAmplitude = 0.06f;
        public float floatFrequency = 3.2f;

        private EmotionType _passiveEmotion = EmotionType.None;
        private EmotionType _burstEmotion = EmotionType.None;
        private float _burstTimer;
        private float _popTimer;
        private Vector3 _baseLocalPos;
        private Camera _cam;

        public EmotionType CurrentDisplayedEmotion => _burstTimer > 0f ? _burstEmotion : _passiveEmotion;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _cam = Camera.main;
            if (bubbleRenderer != null) bubbleRenderer.enabled = false;
        }

        public void SetPassiveEmotion(EmotionType emotion)
        {
            if (_passiveEmotion == emotion) return;
            _passiveEmotion = emotion;
            if (_burstTimer <= 0f)
            {
                ApplySprite(_passiveEmotion, true);
            }
        }

        public void ShowBurst(EmotionType emotion, float duration = 2.8f)
        {
            _burstEmotion = emotion;
            _burstTimer = duration;
            ApplySprite(_burstEmotion, true);
        }

        private void ApplySprite(EmotionType emotion, bool triggerPop)
        {
            if (bubbleRenderer == null) return;
            var lib = GameManager.Instance != null ? GameManager.Instance.emoticonLibrary : null;
            Sprite spr = lib != null ? lib.GetSprite(emotion) : null;
            bubbleRenderer.sprite = spr;
            bubbleRenderer.enabled = spr != null && emotion != EmotionType.None;
            if (triggerPop && bubbleRenderer.enabled)
            {
                _popTimer = 0.28f;
            }
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            if (_burstTimer > 0f)
            {
                _burstTimer -= dt;
                if (_burstTimer <= 0f)
                {
                    _burstEmotion = EmotionType.None;
                    ApplySprite(_passiveEmotion, false);
                }
            }

            if (bubbleRenderer == null || !bubbleRenderer.enabled) return;

            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                transform.forward = _cam.transform.forward;
            }

            // Gentle hover bob
            float bob = Mathf.Sin(Time.unscaledTime * floatFrequency) * floatAmplitude;
            transform.localPosition = _baseLocalPos + new Vector3(0f, bob, 0f);

            // Tactile pop-in squash-and-stretch (unscaled so it animates even during Soft Pause!)
            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - dt);
                float t = 1f - (_popTimer / 0.28f);
                float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.38f;
                transform.localScale = Vector3.one * (baseScale * overshoot);
            }
            else
            {
                transform.localScale = Vector3.one * baseScale;
            }
        }
    }
}
