using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ShadowProtocol.Combat;

namespace ShadowProtocol.Player
{
    public sealed class TouchControls : MonoBehaviour
    {
        private static Vector2 movement;
        public static Vector2 Movement => movement;

        private void Awake()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            Canvas canvas = new GameObject("Touch HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            CreateButton(canvas.transform, "FIRE", new Vector2(0.87f, 0.24f), () => TouchCombatInput.SetFire(true), () => TouchCombatInput.SetFire(false));
            CreateButton(canvas.transform, "RELOAD", new Vector2(0.88f, 0.09f), TouchCombatInput.RequestReload, null);
            CreateButton(canvas.transform, "FORWARD", new Vector2(0.13f, 0.19f), () => movement = new Vector2(movement.x, 1f), () => movement = Vector2.zero);
            CreateButton(canvas.transform, "BACK", new Vector2(0.13f, 0.07f), () => movement = new Vector2(movement.x, -1f), () => movement = Vector2.zero);
            CreateButton(canvas.transform, "LEFT", new Vector2(0.045f, 0.13f), () => movement = new Vector2(-1f, movement.y), () => movement = Vector2.zero);
            CreateButton(canvas.transform, "RIGHT", new Vector2(0.215f, 0.13f), () => movement = new Vector2(1f, movement.y), () => movement = Vector2.zero);
        }

        private static void CreateButton(Transform parent, string label, Vector2 anchor, System.Action down, System.Action up)
        {
            GameObject go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(HoldButton));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(150f, 100f);
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.08f, 0.1f, 0.13f, 0.68f);
            Button button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            HoldButton hold = go.GetComponent<HoldButton>();
            hold.Configure(down, up);

            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(go.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            Text text = textObject.GetComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 25;
            text.color = Color.white;
        }
    }

    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private System.Action onDown;
        private System.Action onUp;

        public void Configure(System.Action down, System.Action up)
        {
            onDown = down;
            onUp = up;
        }

        public void OnPointerDown(PointerEventData eventData) => onDown?.Invoke();
        public void OnPointerUp(PointerEventData eventData) => onUp?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => onUp?.Invoke();
    }
}
