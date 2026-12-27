using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Provisional screen of stage 1. Only shows state, decides nothing.</summary>
    [RequireComponent(typeof(CrewStation), typeof(TankCrew), typeof(PauseController))]
    public sealed class Hud : MonoBehaviour
    {
        const float MessageSeconds = 6;
        static readonly Color Panel = new(0, 0, 0, .55f), Bright = Color.white, Dim = new(1, 1, 1, .5f), Accent = new(1f, .85f, .2f);

        CrewStation _station;
        TankCrew _crew;
        TankInput _input;
        TankChassis _chassis;
        TankTurret _turret;
        TankSockets _sockets;
        AutoGunner _gunner;
        AutoNavigator _navigator;
        CameraRig _rig;
        PauseController _pause;

        GameObject _root, _help, _pauseScreen, _crosshair;
        RectTransform _gunMarker;
        TMP_Text _roles, _driver, _gunnerLine, _fireMode, _vehicle, _reload, _distance, _message, _helpText;
        int _shownEnds;
        float _endUntil, _messageUntil;

        public string DriverText => _driver.text;
        public string GunnerText => _gunnerLine.text;
        public string MessageText => _message.text;
        public bool HelpOpen => _help.activeSelf;
        TextTable Texts => _station.Texts;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _crew = GetComponent<TankCrew>();
            _input = GetComponent<TankInput>();
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
            _sockets = GetComponent<TankSockets>();
            _gunner = GetComponent<AutoGunner>();
            _navigator = GetComponent<AutoNavigator>();
            _rig = GetComponent<CameraRig>();
            _pause = GetComponent<PauseController>();
            Build();
        }

        void OnEnable()
        {
            _station.Announced += ShowMessage;
            _navigator.Report += ShowMessage;
            _input.HelpPressed += ToggleHelp;
        }

        void OnDisable()
        {
            _station.Announced -= ShowMessage;
            _navigator.Report -= ShowMessage;
            _input.HelpPressed -= ToggleHelp;
        }

        void OnDestroy() { if (_root) Destroy(_root); }

        void ToggleHelp() => _help.SetActive(!_help.activeSelf);

        void ShowMessage(string text)
        {
            _message.text = text;
            _messageUntil = Time.time + MessageSeconds;
        }

        void Build()
        {
            _root = new GameObject("Hud");
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // above the map
            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1;

            var left = Box("Crew", _root.transform, Vector2.zero, new Vector2(24, 24), new Vector2(620, 172));
            _roles = Label(left, new Vector2(20, 122), 580, 28);
            _driver = Label(left, new Vector2(20, 82), 580, 24);
            _gunnerLine = Label(left, new Vector2(20, 48), 580, 24);
            _fireMode = Label(left, new Vector2(20, 14), 580, 24);

            var right = Box("Vehicle", _root.transform, Vector2.right, new Vector2(-24, 24), new Vector2(360, 172));
            _vehicle = Label(right, new Vector2(20, 48), 320, 24, 110);
            _reload = Label(right, new Vector2(20, 14), 320, 24);

            _message = Label(_root.transform, new Vector2(0, -90), 1200, 34, 44, new Vector2(.5f, 1), TextAlignmentOptions.Center);
            var hint = Label(_root.transform, new Vector2(24, -24), 600, 20, 28, Vector2.up);
            hint.text = Texts.Get("hud.keys");
            hint.color = Dim;

            _crosshair = Rect("Crosshair", _root.transform, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero).gameObject;
            foreach (var (position, size) in new[]
                     {
                         (new Vector2(-34, 0), new Vector2(44, 2)), (new Vector2(34, 0), new Vector2(44, 2)), (new Vector2(0, -34), new Vector2(2, 44))
                     })
                Fill(Rect("Line", _crosshair.transform, new Vector2(.5f, .5f), position, size), Bright);
            _distance = Label(_crosshair.transform, new Vector2(150, -44), 200, 24, 32, new Vector2(.5f, .5f));
            _gunMarker = Rect("GunMarker", _root.transform, Vector2.zero, Vector2.zero, new Vector2(12, 12));
            _gunMarker.pivot = new Vector2(.5f, .5f);
            _gunMarker.localRotation = Quaternion.Euler(0, 0, 45);
            Fill(_gunMarker, Accent);

            _help = Box("Help", _root.transform, Vector2.up, new Vector2(24, -60), new Vector2(620, 470)).gameObject;
            _helpText = Label(_help.transform, new Vector2(20, 14), 580, 22, 442);
            _helpText.alignment = TextAlignmentOptions.TopLeft;
            _helpText.lineSpacing = 12;
            _help.SetActive(false);

            var cover = Rect("Pause", _root.transform, Vector2.zero, Vector2.zero, Vector2.zero);
            cover.anchorMax = Vector2.one;
            Fill(cover, new Color(0, 0, 0, .7f));
            Label(cover, new Vector2(0, 40), 900, 72, 90, new Vector2(.5f, .5f), TextAlignmentOptions.Center).text = Texts.Get("pause.title");
            Label(cover, new Vector2(0, -40), 900, 28, 40, new Vector2(.5f, .5f), TextAlignmentOptions.Center).text = Texts.Get("pause.resume");
            _pauseScreen = cover.gameObject;
            _pauseScreen.SetActive(false);
        }

        /// <summary>Anchor and pivot are the same corner, so position is always measured from it.</summary>
        static RectTransform Rect(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name).AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static void Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        static Transform Box(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var rect = Rect(name, parent, corner, position, size);
            Fill(rect, Panel);
            return rect;
        }

        static TMP_Text Label(Transform parent, Vector2 position, float width, float fontSize, float height = 32,
            Vector2 corner = default, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var text = Rect("Text", parent, corner, position, new Vector2(width, height)).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = Bright;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        void LateUpdate()
        {
            ShowCrew();
            ShowVehicle();
            ShowOptics();
            if (Time.time >= _messageUntil) _message.text = "";
            _pauseScreen.SetActive(_pause.IsPaused);
            if (HelpOpen) _helpText.text = HelpFor(_station);
        }

        void ShowCrew()
        {
            _roles.text = $"{Role(CrewRole.Driver, 1)}    {Role(CrewRole.Gunner, 2)}    {Role(CrewRole.Navigator, 3)}";

            var orders = _station.Orders;
            if (orders.EndCount != _shownEnds)
            {
                _shownEnds = orders.EndCount;
                _endUntil = Time.time + MessageSeconds;
            }
            var end = Time.time < _endUntil ? orders.LastEnd : OrderEndReason.None;
            _driver.text = CrewStatus.DriverLine(_crew.Source, orders.Kind, end, _chassis.Engine.IsOn, Texts, orders.LastEndedKind, _crew.RepairState);

            _gunnerLine.text = _station.Role == CrewRole.Gunner
                ? Texts.Get("gunner.player")
                : CrewStatus.GunnerLine(_gunner.Mode, _gunner.CurrentTarget.HasValue, _turret.ReloadRemaining > 0, Texts, _gunner.Block);
            _fireMode.text = Texts.Get(_gunner.Mode switch
            {
                FireMode.HoldFire => "fire.hold", FireMode.FreeFire => "fire.free", _ => "fire.defend"
            });
            _fireMode.color = Dim;

            string Role(CrewRole role, int key)
            {
                var name = $"{key} {Texts.Get("role." + role.ToString().ToLowerInvariant())}";
                return _station.Role == role ? $"<color=#FFD933><b>{name}</b></color>" : $"<color=#FFFFFF80>{name}</color>";
            }
        }

        void ShowVehicle()
        {
            var engine = _chassis.Engine;
            var mode = !engine.IsOn ? "engine.off" : engine.Overheated ? "engine.overheated" : "mode." + engine.Mode.ToString().ToLowerInvariant();
            _vehicle.text = $"<size=40>{Texts.Get("hud.speed", Mathf.RoundToInt(Mathf.Abs(_chassis.SpeedKmh)))}</size>\n"
                            + $"{Texts.Get(mode)}\n{Texts.Get("hud.heat", Mathf.RoundToInt(engine.Heat * 100))}";
            _reload.text = _turret.ReloadRemaining > 0 ? Texts.Get("hud.reload", _turret.ReloadRemaining) : Texts.Get("hud.ready");
        }

        void ShowOptics()
        {
            _crosshair.SetActive(_rig.InOptics);
            var aiming = _station.Role == CrewRole.Gunner;
            var camera = Camera.main;
            _gunMarker.gameObject.SetActive(aiming && camera);
            if (!_rig.InOptics) return;
            _distance.text = _rig.MeasuredDistance is { } metres ? Texts.Get("hud.distance", metres) : "";
            if (!aiming || !camera) return;

            // Where a shot would land now. It meets the cross once the turret has caught up.
            var distance = Vector3.Distance(_sockets.Gun.position, _rig.AimPoint);
            var drop = TurretMath.DropCompensationDeg(distance, _turret.Weapons.MuzzleSpeed);
            var landing = Quaternion.AngleAxis(drop, _sockets.Gun.right) * _sockets.Gun.forward;
            var view = camera.WorldToViewportPoint(_sockets.Gun.position + landing * distance);
            _gunMarker.gameObject.SetActive(view.z > 0);
            _gunMarker.anchorMin = _gunMarker.anchorMax = new Vector2(view.x, view.y);
        }

        static string HelpFor(CrewStation station)
        {
            var own = station.OnMap ? "help.map" : station.OnPeriscope ? "help.periscope"
                : station.Role == CrewRole.Gunner ? "help.gunner" : "help.driver";
            return $"{station.Texts.Get(own)} | {station.Texts.Get("help.common")}".Replace(" | ", "\n");
        }
    }
}
