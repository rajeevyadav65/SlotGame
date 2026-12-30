using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// One reel window: a few Image cells that scroll downwards and wrap around,
    /// showing an endless strip that repeats the symbols in enum order.
    /// </summary>
    public sealed class Reel : MonoBehaviour
    {
        [SerializeField] private Image[] cells;
        [SerializeField] private Sprite[] symbolSprites;  // indexed by SlotSymbol
        [SerializeField] private float spacing = 105f;

        private float position;  // strip index currently on the payline
        private Image paylineCell;

        private void Start()
        {
            position = Random.Range(0, symbolSprites.Length);  // cosmetic only
            Render();
        }

        /// <summary>Spins at least <paramref name="loops"/> full turns and stops with the target on the payline.</summary>
        public IEnumerator SpinTo(SlotSymbol target, float duration, int loops)
        {
            int count = symbolSprites.Length;
            int start = Mathf.RoundToInt(position);
            int distance = loops * count + ((int)target - start % count + count) % count;

            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                position = start + ReelMotion.Travelled(time / duration, distance);
                Render();
                yield return null;
            }

            position = (int)target;  // exact, and keeps the number small
            Render();
        }

        /// <summary>Scales the payline symbol, used to highlight a win.</summary>
        public void SetHighlight(float scale)
        {
            if (paylineCell != null) paylineCell.rectTransform.localScale = Vector3.one * scale;
        }

        private void Render()
        {
            int count = symbolSprites.Length;
            int first = Mathf.FloorToInt(position) - cells.Length / 2;

            for (int i = 0; i < cells.Length; i++)
            {
                int index = first + i;
                cells[i].sprite = symbolSprites[(index % count + count) % count];
                cells[i].rectTransform.anchoredPosition = new Vector2(0f, (index - position) * spacing);
                cells[i].rectTransform.localScale = Vector3.one;
                if (index == Mathf.RoundToInt(position)) paylineCell = cells[i];
            }
        }
    }
}
