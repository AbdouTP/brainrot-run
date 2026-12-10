using UnityEngine;
using UnityEngine.EventSystems;

namespace BrainrotRun
{
    /// <summary>Invisible UI area: drag to spin the 3D character, tap to make it dance.</summary>
    public class StageDragArea : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public System.Action onTap;
        private bool _dragged;

        public void OnBeginDrag(PointerEventData e)
        {
            _dragged = true;
            if (CharacterStage.Instance != null) CharacterStage.Instance.BeginDrag();
        }

        public void OnDrag(PointerEventData e)
        {
            if (CharacterStage.Instance != null) CharacterStage.Instance.Drag(e.delta.x);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (CharacterStage.Instance != null) CharacterStage.Instance.EndDrag();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (_dragged) { _dragged = false; return; }
            if (onTap != null) onTap();
            else if (CharacterStage.Instance != null) CharacterStage.Instance.Dance();
        }

        public static StageDragArea Create(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var rt = UIFactory.Rect("StageDragArea", parent);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            return rt.gameObject.AddComponent<StageDragArea>();
        }
    }
}
