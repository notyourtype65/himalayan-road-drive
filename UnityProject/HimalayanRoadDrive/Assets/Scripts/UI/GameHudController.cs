using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Builds a clean runtime Canvas HUD (using LegacyRuntime.ttf and UnityEngine.UI only):
    /// town/elevation/distance telemetry, quick action buttons, speedometer, gear badge,
    /// damage bar, and physics cannon score pill.
    /// </summary>
    public class GameHudController : MonoBehaviour
    {
        public Canvas RootCanvas { get; private set; }

        private ArcadeVehicleController _vehicle;
        private CameraRigController _cameraRig;
        private DayNightWeatherController _atmosphere;
        private RouteSpline _route;
        private PhysicsCannonMiniGame _cannon;

        private Text _townText;
        private Text _metaText;
        private Text _speedText;
        private Text _gearText;
        private Text _damageText;
        private Image _damageFill;
        private Text _cannonText;
        private Text _camBtnLabel;
        private Text _timeBtnLabel;
        private Text _weatherBtnLabel;

        public void Initialize(
            ArcadeVehicleController vehicle,
            CameraRigController cameraRig,
            DayNightWeatherController atmosphere,
            RouteSpline route,
            PhysicsCannonMiniGame cannon)
        {
            _vehicle = vehicle;
            _cameraRig = cameraRig;
            _atmosphere = atmosphere;
            _route = route;
            _cannon = cannon;

            EnsureEventSystem();
            BuildCanvas();
        }

        public static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("HimalayanHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            RootCanvas = canvas;

            Font font = MaterialFactory.GetDefaultFont();

            // Top-left route & elevation card
            var topLeft = CreatePanel(canvasGo.transform, "RouteCard", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -18f), new Vector2(280f, 74f), new Color(0.06f, 0.09f, 0.14f, 0.72f));
            _townText = CreateText(topLeft.transform, "TownText", font, 20, FontStyle.Bold, TextAnchor.UpperLeft,
                new Color(0.96f, 0.97f, 0.99f), new Vector2(14f, -10f), new Vector2(252f, 28f), "SHIMLA");
            _metaText = CreateText(topLeft.transform, "MetaText", font, 14, FontStyle.Normal, TextAnchor.UpperLeft,
                new Color(0.75f, 0.85f, 0.95f), new Vector2(14f, -40f), new Vector2(252f, 24f), "2205 m  |  62.0 km to Narkanda");

            // Top-right compact utility action bar (two clean rows)
            var barTop = CreatePanel(canvasGo.transform, "TopActions", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -18f), new Vector2(452f, 82f), new Color(0.06f, 0.09f, 0.14f, 0.0f));

            _camBtnLabel = CreateActionButton(barTop.transform, font, "CAM: CHASE", 0, 0, 114f, () => _cameraRig?.CycleMode());
            _timeBtnLabel = CreateActionButton(barTop.transform, font, "DUSK", 120f, 0, 100f, () => _atmosphere?.CycleTimeOfDay());
            _weatherBtnLabel = CreateActionButton(barTop.transform, font, "CLEAR", 226f, 0, 100f, () => _atmosphere?.CycleWeather());
            CreateActionButton(barTop.transform, font, "RESET", 332f, 0, 108f, () => _vehicle?.ResetToRoad());

            CreateActionButton(barTop.transform, font, "< IND", 0, -40f, 78f, () => _vehicle?.ToggleIndicator(-1));
            CreateActionButton(barTop.transform, font, "IND >", 84f, -40f, 78f, () => _vehicle?.ToggleIndicator(1));
            CreateActionButton(barTop.transform, font, "DOOR", 168f, -40f, 76f, () => _vehicle?.ToggleDoor());
            CreateActionButton(barTop.transform, font, "FIRE", 250f, -40f, 92f, () => _cannon?.FireCannon(),
                new Color(0.76f, 0.24f, 0.12f, 0.88f));
            CreateActionButton(barTop.transform, font, "TARGETS", 348f, -40f, 92f, () => _cannon?.ResetTargets());

            // Cannon mini-game score pill (top-left underneath route card)
            var scorePill = CreatePanel(canvasGo.transform, "CannonScore", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -100f), new Vector2(210f, 34f), new Color(0.14f, 0.10f, 0.08f, 0.72f));
            _cannonText = CreateText(scorePill.transform, "CannonLabel", font, 14, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.82f, 0.42f), new Vector2(12f, -4f), new Vector2(186f, 26f), "CANNON: 0 / 6 [F]");

            // Bottom-center digital cluster: speed, gear, damage bar
            var cluster = CreatePanel(canvasGo.transform, "SpeedCluster", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(290f, 92f), new Color(0.05f, 0.08f, 0.12f, 0.78f));
            cluster.pivot = new Vector2(0.5f, 0f);

            _speedText = CreateText(cluster.transform, "SpeedValue", font, 40, FontStyle.Bold, TextAnchor.MiddleRight,
                Color.white, new Vector2(16f, -10f), new Vector2(115f, 48f), "0");
            CreateText(cluster.transform, "SpeedUnit", font, 13, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Color(0.65f, 0.78f, 0.90f), new Vector2(138f, -30f), new Vector2(54f, 22f), "KM/H");

            var gearBadge = CreatePanel(cluster.transform, "GearBadge", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -12f), new Vector2(58f, 44f), new Color(0.09f, 0.48f, 0.35f, 0.92f));
            _gearText = CreateText(gearBadge.transform, "GearText", font, 24, FontStyle.Bold, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0f, 0f), new Vector2(58f, 44f), "N");

            // Damage indicator bar
            _damageText = CreateText(cluster.transform, "DamageLabel", font, 12, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Color(0.84f, 0.88f, 0.92f), new Vector2(18f, -64f), new Vector2(96f, 18f), "DMG 0%");

            var barBg = CreatePanel(cluster.transform, "DamageBarBg", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(114f, -67f), new Vector2(158f, 12f), new Color(0.20f, 0.22f, 0.26f, 0.9f));
            var barFillGo = new GameObject("DamageBarFill");
            barFillGo.transform.SetParent(barBg.transform, false);
            var fillRect = barFillGo.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            _damageFill = barFillGo.AddComponent<Image>();
            _damageFill.color = new Color(0.18f, 0.80f, 0.44f);
        }

        private void Update()
        {
            if (_vehicle != null)
            {
                _speedText.text = Mathf.RoundToInt(_vehicle.SpeedKmh).ToString();
                _gearText.text = _vehicle.GearLabel;

                int dmg = Mathf.RoundToInt(_vehicle.DamagePercent);
                _damageText.text = $"DMG {dmg}%";
                if (_damageFill != null)
                {
                    float frac = Mathf.Clamp01(_vehicle.DamagePercent / 100f);
                    _damageFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.02f, frac), 1f);
                    _damageFill.color = frac < 0.35f
                        ? new Color(0.18f, 0.80f, 0.44f)
                        : frac < 0.70f
                            ? new Color(0.95f, 0.68f, 0.14f)
                            : new Color(0.92f, 0.24f, 0.20f);
                }

                if (_route != null)
                {
                    TownInfo town = _route.GetNearestTown(_vehicle.CurrentDistance, out float kmLeft);
                    _townText.text = town.name;
                    _metaText.text = $"{town.elevationMeters} m  |  {kmLeft:0.0} km to Narkanda";
                }
            }

            if (_cameraRig != null && _camBtnLabel != null)
                _camBtnLabel.text = $"CAM: {_cameraRig.GetModeLabel()}";
            if (_atmosphere != null)
            {
                if (_timeBtnLabel != null) _timeBtnLabel.text = _atmosphere.CurrentTimePreset.ToString().ToUpperInvariant();
                if (_weatherBtnLabel != null) _weatherBtnLabel.text = _atmosphere.CurrentWeather.ToString().ToUpperInvariant();
            }
            if (_cannon != null && _cannonText != null)
                _cannonText.text = $"CANNON: {_cannon.KnockedDownCount} / {_cannon.TotalTargets} [F]";
        }

        public static RectTransform CreatePanel(
            Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            return rect;
        }

        private static Text CreateText(
            Transform parent, string name, Font font, int size, FontStyle style,
            TextAnchor align, Color color, Vector2 pos, Vector2 dims, string content)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = dims;
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.text = content;
            return txt;
        }

        private static Text CreateActionButton(
            Transform parent, Font font, string label, float x, float y, float width,
            UnityEngine.Events.UnityAction onClick, Color? bgOverride = null)
        {
            var go = new GameObject($"Btn_{label}");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, 34f);

            var img = go.AddComponent<Image>();
            img.color = bgOverride ?? new Color(0.08f, 0.12f, 0.18f, 0.84f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            return CreateText(go.transform, "Label", font, 12, FontStyle.Bold, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, new Vector2(width, 34f), label);
        }
    }
}
