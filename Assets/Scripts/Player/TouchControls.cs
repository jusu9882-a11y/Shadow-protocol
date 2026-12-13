using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ShadowProtocol.Combat;

namespace ShadowProtocol.Player
{
    public sealed class TouchControls : MonoBehaviour
    {
        private static bool forwardHeld;
        private static bool backHeld;
        private static bool leftHeld;
        private static bool rightHeld;
        public static bool CrouchHeld { get; private set; }
        public static bool SprintHeld { get; private set; }
        public static bool CoverPressed { get; private set; }

        public static Vector2 Movement => Vector2.ClampMagnitude(new Vector2(
            (rightHeld ? 1f : 0f) - (leftHeld ? 1f : 0f),
            (forwardHeld ? 1f : 0f) - (backHeld ? 1f : 0f)), 1f);

        private void Awake()
        {
            ResetMovement();
            CrouchHeld = false;
            SprintHeld = false;
            CoverPressed = false;

            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Canvas canvas = new GameObject("Touch HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            CreateButton(canvas.transform, "AIM", new Vector2(0.87f, 0.40f),
                () => TouchCombatInput.SetAim(true), () => TouchCombatInput.SetAim(false));
            CreateButton(canvas.transform, "FIRE", new Vector2(0.87f, 0.24f),
                () => TouchCombatInput.SetFire(true), () => TouchCombatInput.SetFire(false));
            CreateButton(canvas.transform, "RELOAD", new Vector2(0.88f, 0.09f),
                TouchCombatInput.RequestReload, null);
            CreateButton(canvas.transform, "SWITCH", new Vector2(0.70f, 0.37f),
                TouchCombatInput.RequestWeaponSwitch, null);
            CreateButton(canvas.transform, "CROUCH", new Vector2(0.70f, 0.09f),
                () => CrouchHeld = true, () => CrouchHeld = false);
            CreateButton(canvas.transform, "COVER", new Vector2(0.70f, 0.22f),
                () => CoverPressed = true, () => CoverPressed = false);
            CreateButton(canvas.transform, "SPRINT", new Vector2(0.13f, 0.31f),
                () => SprintHeld = true, () => SprintHeld = false);
            CreateButton(canvas.transform, "FORWARD", new Vector2(0.13f, 0.19f),
                () => forwardHeld = true, () => forwardHeld = false);
            CreateButton(canvas.transform, "BACK", new Vector2(0.13f, 0.07f),
                () => backHeld = true, () => backHeld = false);
            CreateButton(canvas.transform, "LEFT", new Vector2(0.045f, 0.13f),
                () => leftHeld = true, () => leftHeld = false);
            CreateButton(canvas.transform, "RIGHT", new Vector2(0.215f, 0.13f),
                () => rightHeld = true, () => rightHeld = false);
        }

        private void OnDisable()
        {
            ResetMovement();
            CrouchHeld = false;
            SprintHeld = false;
            CoverPressed = false;
            TouchCombatInput.Reset();
        }

        public static void ResetAllInput()
        {
            ResetMovement();
            CrouchHeld = false;
            SprintHeld = false;
            CoverPressed = false;
            TouchCombatInput.Reset();
        }

        private static void ResetMovement()
        {
            forwardHeld = backHeld = leftHeld = rightHeld = false;
        }

        private static void CreateButton(Transform parent, string label, Vector2 anchor, System.Action down, System.Action up)
        {
            GameObject go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(HoldButton));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(150f, 100f);
            go.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.13f, 0.68f);
            go.GetComponent<Button>().transition = Selectable.Transition.None;
            go.GetComponent<HoldButton>().Configure(down, up);

            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(go.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            Text text = textObject.GetComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 25;
            text.color = Color.white;
            text.raycastTarget = false;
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
