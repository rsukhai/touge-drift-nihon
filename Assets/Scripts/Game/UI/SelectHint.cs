using UnityEngine;
using UnityEngine.EventSystems;

namespace TougeDrift.UI
{
    /// <summary>Calls back when a UI element is highlighted by the mouse or selected with the keyboard / gamepad.</summary>
    public class SelectHint : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public System.Action OnHint;
        public void OnPointerEnter(PointerEventData e) { if (OnHint != null) OnHint(); }
        public void OnSelect(BaseEventData e) { if (OnHint != null) OnHint(); }
    }
}
