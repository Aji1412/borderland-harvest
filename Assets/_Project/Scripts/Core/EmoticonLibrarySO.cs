using UnityEngine;

namespace BorderlandHarvest
{
    [CreateAssetMenu(menuName = "BorderlandHarvest/Emoticon Library", fileName = "SO_EmoticonLibrary")]
    public class EmoticonLibrarySO : ScriptableObject
    {
        public Sprite happy;
        public Sprite love;
        public Sprite neutral;
        public Sprite sweat;
        public Sprite tired;
        public Sprite sad;
        public Sprite angry;
        public Sprite suspicious;
        public Sprite sparkle;
        public Sprite coin;
        public Sprite hungry;
        public Sprite heartIcon;

        public Sprite GetSprite(EmotionType emotion)
        {
            switch (emotion)
            {
                case EmotionType.Happy: return happy;
                case EmotionType.Love: return love;
                case EmotionType.Neutral: return neutral;
                case EmotionType.Sweat: return sweat;
                case EmotionType.Tired: return tired;
                case EmotionType.Sad: return sad;
                case EmotionType.Angry: return angry;
                case EmotionType.Suspicious: return suspicious;
                case EmotionType.Sparkle: return sparkle;
                case EmotionType.Coin: return coin;
                case EmotionType.Hungry: return hungry;
                default: return null;
            }
        }
    }
}
