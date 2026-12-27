using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Right-Edge Notification Queue (4 fixed slots, priority-ordered, countdown bar frozen on Soft Pause).
    /// Priority: DisasterWarning > MerchantArrived > LowWater > WorkerTired.
    /// </summary>
    public class NotificationQueueUI : MonoBehaviour
    {
        public const int MaxVisibleSlots = 4;

        private readonly List<NotificationData> _active = new List<NotificationData>(8);
        private float _pulseClock;

        private void OnEnable()
        {
            GameEvents.OnNotificationRequested += AddNotification;
            GameEvents.OnNotificationDismissed += RemoveNotification;
        }

        private void OnDisable()
        {
            GameEvents.OnNotificationRequested -= AddNotification;
            GameEvents.OnNotificationDismissed -= RemoveNotification;
        }

        public void ClearAll()
        {
            _active.Clear();
        }

        public void AddNotification(NotificationData data)
        {
            if (data == null) return;
            _active.RemoveAll(x => x.id == data.id);
            _active.Add(data);
            _active.Sort((a, b) => a.priority.CompareTo(b.priority));
        }

        public void RemoveNotification(string id)
        {
            _active.RemoveAll(x => x.id == id);
        }

        private void Update()
        {
            bool softPaused = GameManager.Instance != null && GameManager.Instance.IsSoftPaused;
            _pulseClock += Time.unscaledDeltaTime * 4.5f;

            if (!softPaused)
            {
                float dt = Time.deltaTime;
                for (int i = _active.Count - 1; i >= 0; i--)
                {
                    var n = _active[i];
                    if (n.hasTimer)
                    {
                        n.remaining -= dt;
                        if (n.remaining <= 0f)
                        {
                            var exp = n.onExpire;
                            _active.RemoveAt(i);
                            exp?.Invoke();
                        }
                    }
                }
            }
        }

        public void DrawGUI(bool interactable)
        {
            int count = Mathf.Min(MaxVisibleSlots, _active.Count);
            if (count == 0) return;

            float x = 1574f;
            float w = 332f;
            float h = 76f;
            float gap = 10f;

            for (int i = 0; i < count; i++)
            {
                var data = _active[i];
                Rect slotRect = new Rect(x, 116f + i * (h + gap), w, h);
                PlaceholderUIStyle.RegisterBlockingRect(slotRect);

                Color baseCol = GetColorForPriority(data.priority);
                if (data.priority == NotificationPriority.MerchantArrived)
                {
                    baseCol.a = 0.78f + 0.22f * Mathf.Sin(_pulseClock);
                }

                string badge = data.priority == NotificationPriority.MerchantArrived ? "[!]" : "!";
                string timerSuffix = data.hasTimer ? $" ({Mathf.CeilToInt(Mathf.Max(0f, data.remaining))}d)" : "";
                string label = $"{badge}  {data.title}{timerSuffix}";

                if (PlaceholderUIStyle.DrawButton(slotRect, label, baseCol, PlaceholderUIStyle.ColCanvas, interactable, 15, TextAnchor.MiddleLeft))
                {
                    data.onClick?.Invoke();
                }

                if (data.hasTimer && data.duration > 0f)
                {
                    float ratio = Mathf.Clamp01(data.remaining / data.duration);
                    Rect barRect = new Rect(slotRect.x + 6f, slotRect.yMax - 10f, slotRect.width - 12f, 6f);
                    PlaceholderUIStyle.DrawBar(barRect, ratio, PlaceholderUIStyle.ColCanvas, new Color(0f, 0f, 0f, 0.25f));
                }
            }
        }

        private static Color GetColorForPriority(NotificationPriority p)
        {
            switch (p)
            {
                case NotificationPriority.DisasterWarning: return PlaceholderUIStyle.ColDanger;
                case NotificationPriority.MerchantArrived: return PlaceholderUIStyle.ColGold;
                case NotificationPriority.LowWater: return PlaceholderUIStyle.ColWater;
                default: return PlaceholderUIStyle.ColMood;
            }
        }
    }
}
