using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Marquee lamps that chase around the arch, and a coin shower for wins.</summary>
    public sealed class WinEffects : MonoBehaviour
    {
        [SerializeField] private Image[] lamps;
        [SerializeField] private Image[] coins;  // a fixed pool, reused for every win

        private const float Gravity = -1400f;
        private Vector2[] velocities;
        private float excitedUntil;

        private void Awake()
        {
            velocities = new Vector2[coins.Length];
            foreach (Image coin in coins) coin.enabled = false;
        }

        public void Burst(int count, float seconds)
        {
            excitedUntil = Time.time + seconds;
            for (int i = 0; i < coins.Length && i < count; i++)
            {
                coins[i].enabled = true;
                coins[i].rectTransform.anchoredPosition = new Vector2(Random.Range(-90f, 90f), -100f);
                velocities[i] = new Vector2(Random.Range(-420f, 420f), Random.Range(350f, 950f));
            }
        }

        private void Update()
        {
            bool excited = Time.time < excitedUntil;
            int step = (int)(Time.time * (excited ? 14f : 4f));
            for (int i = 0; i < lamps.Length; i++)
                lamps[i].color = (i + step) % 3 == 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);

            for (int i = 0; i < coins.Length; i++)
            {
                if (!coins[i].enabled) continue;

                RectTransform coin = coins[i].rectTransform;
                velocities[i].y += Gravity * Time.deltaTime;
                coin.anchoredPosition += velocities[i] * Time.deltaTime;
                // Squash horizontally to fake a tumbling coin.
                coin.localScale = new Vector3(Mathf.Abs(Mathf.Cos(Time.time * 9f + i)), 1f, 1f);
                if (coin.anchoredPosition.y < -420f) coins[i].enabled = false;
            }
        }
    }
}
