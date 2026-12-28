using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Pointer-hold button helper supporting touch drag/hold release cleanly on Android, iOS, and mouse.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsPressed { get; private set; }
        public System.Action OnTapDown;

        public void OnPointerDown(PointerEventData eventData)
        {
            IsPressed = true;
            OnTapDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData) => IsPressed = false;
        public void OnPointerExit(PointerEventData eventData) => IsPressed = false;

        private void OnDisable() => IsPressed = false;
    }

    /// <summary>
    /// On-screen mobile touch controls overlaid on the HUD Canvas:
    /// LEFT / RIGHT steering on the bottom-left, GAS / BRAKE / REV / HORN on the bottom-right.
    /// </summary>
    public class MobileTouchControls : MonoBehaviour
    {
        public VehicleInput input;
        public bool alwaysShow = true;

        private HoldButton _leftBtn;
        private HoldButton _rightBtn;
        private HoldButton _gasBtn;
        private HoldButton _brakeBtn;
        private HoldButton _revBtn;

        public void Initialize(Canvas targetCanvas, VehicleInput vehicleInput)
        {
            input = vehicleInput;
            if (targetCanvas == null) return;
            if (!alwaysShow && !Application.isMobilePlatform) return;

            GameHudController.EnsureEventSystem();
            Font font = MaterialFactory.GetDefaultFont();

            // Left cluster: Steering arrows
            var steerGroup = GameHudController.CreatePanel(targetCanvas.transform, "TouchSteerGroup",
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 20f), new Vector2(196f, 84f), new Color(0f, 0f, 0f, 0f));

            _leftBtn = CreateHoldPad(steerGroup.transform, font, "<", new Vector2(0f, 0f),
                new Vector2(92f, 82f), new Color(0.08f, 0.14f, 0.22f, 0.72f));
            _rightBtn = CreateHoldPad(steerGroup.transform, font, ">", new Vector2(102f, 0f),
                new Vector2(92f, 82f), new Color(0.08f, 0.14f, 0.22f, 0.72f));

            // Right cluster: GAS / BRAKE / REV / HORN
            var pedalGroup = GameHudController.CreatePanel(targetCanvas.transform, "TouchPedalGroup",
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-20f, 20f), new Vector2(296f, 138f), new Color(0f, 0f, 0f, 0f));
            pedalGroup.pivot = new Vector2(1f, 0f);

            var hornBtn = CreateHoldPad(pedalGroup.transform, font, "HORN", new Vector2(198f, 86f),
                new Vector2(94f, 48f), new Color(0.85f, 0.56f, 0.12f, 0.80f));
            hornBtn.OnTapDown += () => input?.OnHorn?.Invoke();

            _revBtn = CreateHoldPad(pedalGroup.transform, font, "REV", new Vector2(0f, 0f),
                new Vector2(88f, 74f), new Color(0.24f, 0.28f, 0.36f, 0.78f));
            _brakeBtn = CreateHoldPad(pedalGroup.transform, font, "BRAKE", new Vector2(96f, 0f),
                new Vector2(94f, 74f), new Color(0.76f, 0.18f, 0.18f, 0.82f));
            _gasBtn = CreateHoldPad(pedalGroup.transform, font, "GAS", new Vector2(198f, 0f),
                new Vector2(94f, 80f), new Color(0.10f, 0.58f, 0.34f, 0.84f));
        }

        private void Update()
        {
            if (input == null) return;
            float steer = 0f;
            if (_leftBtn != null && _leftBtn.IsPressed) steer -= 1f;
            if (_rightBtn != null && _rightBtn.IsPressed) steer += 1f;

            input.touchSteer = steer;
            input.touchThrottle = (_gasBtn != null && _gasBtn.IsPressed) ? 1f : 0f;
            input.touchBrake = (_brakeBtn != null && _brakeBtn.IsPressed) ? 1f : 0f;
            input.touchReverse = (_revBtn != null && _revBtn.IsPressed) ? 1f : 0f;
            input.touchHandbrake = (_brakeBtn != null && _brakeBtn.IsPressed);
        }

        private static HoldButton CreateHoldPad(
            Transform parent, Font font, string label, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            var go = new GameObject($"Touch_{label}");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var hold = go.AddComponent<HoldButton>();

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(go.transform, false);
            var tr = txtGo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            var txt = txtGo.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = label.Length == 1 ? 30 : 16;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.text = label;

            return hold;
        }
    }
}
