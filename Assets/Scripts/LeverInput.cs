using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlotGame
{
    /// <summary>Fires on press rather than on release like a Button, so the reels react immediately.</summary>
    public sealed class LeverInput : MonoBehaviour, IPointerDownHandler
    {
        public event Action Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();
    }
}
