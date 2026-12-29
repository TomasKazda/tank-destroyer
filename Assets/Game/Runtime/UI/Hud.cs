using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Provisional screen. Only shows state, decides nothing.</summary>
    [RequireComponent(typeof(CrewStation), typeof(TankCrew), typeof(PauseController))]
    public sealed class Hud : MonoBehaviour
    {
        const float MessageSeconds = 6, ImportantSeconds = 2;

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

        GameObject _root, _help, _crosshair;
        RectTransform _gunMarker, _leadMarker;
        TMP_Text _aim, _lead;
        TMP_Text _driver, _gunnerLine, _fireMode, _distance, _message, _hit, _end, _helpText, _keys;
        readonly TMP_Text[] _roles = new TMP_Text[3];
        RectTransform _crewBox;
        GameObject _hitBox, _messageBox, _endBox;
        RawImage _noise;
        VehicleHealth _health;
        MissionDirector _director;
        LessonDirector _lesson;
        bool _hadEnemies;
        int _shownEnds;
        float _endUntil, _messageUntil, _keepUntil = float.NegativeInfinity, _hitUntil;

        public string DriverText => _driver.text;
        public string GunnerText => _gunnerLine.text;
        public string MessageText => _message.text;
        public string HitText => _hit.text;
        public string EndText => _end.text;
        public float NoiseStrength => NoiseVisible ? _noise.color.a : 0;
        public bool NoiseVisible => _noise.gameObject.activeSelf;
        public DamagePanel Damage { get; private set; }
        public AmmoBar Ammo { get; private set; }
        public CrewPanel Crew { get; private set; }
        public RepairMenu Repair { get; private set; }
        public ObjectiveBar Objective { get; private set; }
        public PeriscopeView Periscope { get; private set; }
        public PeriscopeMap SmallMap { get; private set; }
        public TargetMarkers Targets { get; private set; }
        public PauseScreen Pause { get; private set; }
        public string AimText => _aim.text;
        /// <summary>Precisely aimed target as seen by the player at the gun: where to point the cross.</summary>
        public Vector3? LeadPoint { get; private set; }
        public string LeadText => _lead.text;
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
            _health = GetComponent<VehicleHealth>();
            Build();
        }

        void OnEnable()
        {
            _station.Announced += ShowMessage;
            _navigator.Report += ShowMessage;
            _input.HelpPressed += ToggleHelp;
            _health.WasHit += OnOwnHit;
            BattleRegistry.Active.TargetHit += OnTargetHit;
            BattleRegistry.Active.TargetKnockedOut += OnKnockOut;
        }

        void OnDisable()
        {
            _station.Announced -= ShowMessage;
            _navigator.Report -= ShowMessage;
            _input.HelpPressed -= ToggleHelp;
            _health.WasHit -= OnOwnHit;
            if (!BattleRegistry.Exists) return;
            BattleRegistry.Active.TargetHit -= OnTargetHit;
            BattleRegistry.Active.TargetKnockedOut -= OnKnockOut;
        }

        void OnDestroy()
        {
            Controls.Changed -= NameKeys;
            if (_root) Destroy(_root);
        }

        readonly string[] _seatKeys = new string[3];

        void NameKeys()
        {
            _keys.text = Texts.Get("hud.keys");
            _messageUntil = _hitUntil = 0; // what stands there may be in another language
            for (var i = 0; i < _seatKeys.Length; i++) _seatKeys[i] = Controls.Name("Common/Role" + (i + 1), Texts);
            var x = 20f;
            for (var role = CrewRole.Driver; role <= CrewRole.Navigator; role++) // side by side, however long they are in this language
            {
                var label = _roles[(int)role];
                var width = Mathf.Ceil(label.GetPreferredValues($"<b>{_seatKeys[(int)role]} {Texts.Get("role." + role.ToString().ToLowerInvariant())}</b>", 1000, 0).x) + 4;
                label.rectTransform.anchoredPosition = new Vector2(x, label.rectTransform.anchoredPosition.y);
                label.rectTransform.sizeDelta = new Vector2(width, label.rectTransform.sizeDelta.y);
                x += width + 22;
            }
        }

        public HintPanel Hint { get; private set; }
        public FirstTimeTips Tips { get; private set; }
        public TooltipLayer Notes { get; private set; }

        /// <summary>Notes at the mouse, on the map and in the pause where it is free.</summary>
        void Explain(Canvas canvas)
        {
            Notes = TooltipLayer.Add(canvas);
            for (var role = CrewRole.Driver; role <= CrewRole.Navigator; role++)
            {
                var key = "note.role." + role.ToString().ToLowerInvariant();
                Tooltip.On(_roles[(int)role], () => Texts.Get(key));
            }
            Tooltip.On(_fireMode, () => Texts.Get("note." + _gunner.Mode.ToString().ToLowerInvariant()));
            Tooltip.On(Damage.Panel, () => Texts.Get("note.vehicle"));
            Tooltip.On(Objective.Panel, () => Texts.Get("note.objective"));
            foreach (var (place, type) in Ammo.Columns) Tooltip.On(place, () => $"{AmmoBar.Describe(type, Texts)}\n{Texts.Get("note.crew_use", Texts.Get("use." + _turret.Ammo.Permission(type).ToString().ToLowerInvariant()).ToLowerInvariant())}");
        }

        /// <summary>The part of the screen a hint talks about.</summary>
        internal RectTransform Spot(HintSpot spot) => spot switch
        {
            HintSpot.Crew => _crewBox, HintSpot.Ammo => Ammo.Panel, HintSpot.Vehicle => Damage.Panel, HintSpot.Objective => Objective.Panel, _ => null
        };

        void ToggleHelp() => _help.SetActive(!_help.activeSelf);

        /// <summary>A click on the map view that belongs to a panel over it: roles, fire mode and ammunition.</summary>
        public bool TakesClick(Vector2 pixel)
        {
            bool On(Component c) => c.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)c.transform, pixel, null);
            for (var i = 0; i < _roles.Length; i++)
                if (On(_roles[i]))
                {
                    _station.SwitchTo((CrewRole)i);
                    return true;
                }
            if (On(_fireMode)) _gunner.CycleMode();
            else if (On(Ammo.Panel)) Crew.Toggle();
            else return Crew.TakesClick(pixel) || On(_crewBox) || On(Damage.Panel) || On(Repair.Panel) || On(Objective.Panel) || On(Hint.Panel) || On(Tips.Panel) || On(_help.transform);
            return true;
        }

        void ShowMessage(string text)
        {
            if (Time.time < _keepUntil && !_station.IsImportant) return;
            if (_station.IsImportant) _keepUntil = Time.time + ImportantSeconds;
            _message.text = text;
            _messageUntil = Time.time + MessageSeconds;
        }

        void OnOwnHit(HitReport hit)
        {
            if (hit.Ammo == AmmoType.MachineGun) return; // ten a second and never any harm
            ShowHit(Game.HitText.Own(hit, _health.Parts, Texts), hit.Armor.Outcome == HitOutcome.Penetrated ? DamagePanel.Bad : Ui.Bright);
        }

        void OnTargetHit(IBattleTarget target, HitReport hit)
        {
            if (hit.ShooterId == _turret.OwnerId && hit.Ammo != AmmoType.MachineGun)
                ShowHit(Game.HitText.OnTarget(hit, target.Condition, Texts), hit.Armor.Outcome == HitOutcome.Penetrated ? Ui.Accent : Ui.Bright);
        }

        void OnKnockOut(IBattleTarget target) => ShowHit(Texts.Get("target.out"), Ui.Accent);

        void ShowHit(string text, Color color)
        {
            _hit.text = text;
            _hit.color = color;
            _hitUntil = Time.time + MessageSeconds;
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

            _noise = Noise(_root.transform);
            Periscope = _root.AddComponent<PeriscopeView>();
            Periscope.Init(_station);
            Targets = _root.AddComponent<TargetMarkers>();
            Targets.Init(_station);
            SmallMap = _root.AddComponent<PeriscopeMap>();
            SmallMap.Init(_station);
            _noise.transform.SetAsFirstSibling(); // grain is in the glass, not on the mask
            var left = _crewBox = Ui.Box("Crew", _root.transform, Vector2.zero, new Vector2(24, 24), new Vector2(620, 172));
            foreach (var (role, x, width) in new[] { (CrewRole.Driver, 20, 115), (CrewRole.Gunner, 150, 145), (CrewRole.Navigator, 310, 200) }) _roles[(int)role] = Ui.Label(left, new Vector2(x, 122), width, 28, 36);
            _driver = Ui.Label(left, new Vector2(20, 82), 580, 24);
            _gunnerLine = Ui.Label(left, new Vector2(20, 48), 580, 24);
            _fireMode = Ui.Label(left, new Vector2(20, 14), 580, 24);

            Damage = _root.AddComponent<DamagePanel>();
            Damage.Init(_station);
            Ammo = _root.AddComponent<AmmoBar>();
            Ammo.Init(_station);
            Repair = _root.AddComponent<RepairMenu>();
            Repair.Init(_station);
            Crew = _root.AddComponent<CrewPanel>();
            Crew.Init(_station, Repair);

            var top = new Vector2(.5f, 1);
            (_hitBox, _hit) = Banner("Hit", top, -64, 860, 50, 30);
            (_messageBox, _message) = Banner("Message", top, -120, 860, 38, 24);
            (_endBox, _end) = Banner("End", new Vector2(.5f, .5f), 170, 900, 100, 28);

            _keys = Ui.Label(Ui.Box("Keys", _root.transform, Vector2.up, new Vector2(24, -20), new Vector2(240, 30)), new Vector2(10, -3), 224, 18, 26, Vector2.up);
            _keys.color = new Color(1, 1, 1, .8f);
            NameKeys();
            Controls.Changed += NameKeys;

            _crosshair = Ui.Rect("Crosshair", _root.transform, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero).gameObject;
            foreach (var (position, size) in new[]
                     {
                         (new Vector2(-34, 0), new Vector2(44, 2)), (new Vector2(34, 0), new Vector2(44, 2)), (new Vector2(0, -34), new Vector2(2, 44))
                     })
                Ui.Fill(Ui.Rect("Line", _crosshair.transform, new Vector2(.5f, .5f), position, size), Ui.Bright);
            _distance = Ui.Label(_crosshair.transform, new Vector2(150, -44), 200, 24, 32, new Vector2(.5f, .5f));
            _aim = Ui.Label(_crosshair.transform, new Vector2(150, -76), 360, 22, 32, new Vector2(.5f, .5f));
            _aim.rectTransform.pivot = new Vector2(.28f, .5f); // same left edge as the distance
            _aim.color = Ui.Accent;
            _leadMarker = Ui.Rect("LeadMarker", _root.transform, Vector2.zero, Vector2.zero, new Vector2(26, 26));
            _leadMarker.pivot = new Vector2(.5f, .5f);
            foreach (var (position, size) in new[] { (new Vector2(0, 12), new Vector2(26, 2)), (new Vector2(0, -12), new Vector2(26, 2)), (new Vector2(-12, 0), new Vector2(2, 26)), (new Vector2(12, 0), new Vector2(2, 26)) })
                Ui.Fill(Ui.Rect("Side", _leadMarker, new Vector2(.5f, .5f), position, size), Color.white);
            _lead = Ui.Label(_leadMarker, new Vector2(0, 26), 200, 22, 30, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            _gunMarker = Ui.Rect("GunMarker", _root.transform, Vector2.zero, Vector2.zero, new Vector2(12, 12));
            _gunMarker.pivot = new Vector2(.5f, .5f);
            _gunMarker.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Fill(_gunMarker, Ui.Accent);

            Objective = _root.AddComponent<ObjectiveBar>();
            Objective.Init(_station);
            _help = Ui.Box("Help", _root.transform, Vector2.up, new Vector2(24, -60), new Vector2(496, 520)).gameObject;
            _helpText = Ui.Label(_help.transform, new Vector2(16, 14), 470, 21, 492);
            _helpText.alignment = TextAlignmentOptions.TopLeft;
            _helpText.lineSpacing = 12;
            _help.SetActive(false);

            Hint = _root.AddComponent<HintPanel>();
            Hint.Init(_station, this);
            Tips = _root.AddComponent<FirstTimeTips>();
            Tips.Init(_station, this);
            Pause = _root.AddComponent<PauseScreen>();
            Pause.Init(_station);
            Explain(canvas);
        }

        (GameObject box, TMP_Text text) Banner(string name, Vector2 corner, float y, float width, float height, float fontSize)
        {
            var box = Ui.Box(name, _root.transform, corner, new Vector2(0, y), new Vector2(width, height));
            box.GetComponent<Image>().color = new Color(0, 0, 0, .75f);
            var text = Ui.Label(box, Vector2.zero, width - 20, fontSize, height, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            text.text = "";
            return (box.gameObject, text);
        }

        /// <summary>Grey grain over the optics when they are damaged.</summary>
        static RawImage Noise(Transform parent)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            var random = new System.Random(1);
            for (var i = 0; i < pixels.Length; i++)
            {
                var grey = (byte)random.Next(40, 200);
                pixels[i] = new Color32(grey, grey, grey, (byte)random.Next(256));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            var rect = Ui.Rect("Noise", parent, Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = new Color(1, 1, 1, .75f);
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
            return image;
        }

        void LateUpdate()
        {
            Objective.Covered = HelpOpen;
            ShowCrew();
            ShowBattle();
            ShowOptics();
            if (Time.time >= _messageUntil) _message.text = "";
            if (Time.time >= _hitUntil) _hit.text = "";
            _messageBox.SetActive(_message.text != "" && !_pause.IsPaused);
            _hitBox.SetActive(_hit.text != "" && !_pause.IsPaused);
            _endBox.SetActive(_end.text != "" && !_pause.IsPaused);
            if (HelpOpen) ShowHelp();
        }

        void ShowCrew()
        {
            for (var role = CrewRole.Driver; role <= CrewRole.Navigator; role++)
            {
                var name = $"{_seatKeys[(int)role]} {Texts.Get("role." + role.ToString().ToLowerInvariant())}";
                _roles[(int)role].text = _station.Role == role ? $"<b>{name}</b>" : name;
                _roles[(int)role].color = _station.Role == role ? Ui.Accent : Ui.Dim;
            }

            var orders = _station.Orders;
            if (orders.EndCount != _shownEnds)
            {
                _shownEnds = orders.EndCount;
                _endUntil = Time.time + MessageSeconds;
            }
            var end = Time.time < _endUntil ? orders.LastEnd : OrderEndReason.None;
            _driver.text = CrewStatus.DriverLine(_crew.Source, orders.Kind, end, _chassis.Engine.IsOn, Texts, orders.LastEndedKind, _crew.RepairState);

            _gunnerLine.text = _crew.TurretRepair.Part is { } mended && _crew.Source == ChassisSource.Repair && _crew.Repair.Requested
                ? Texts.Get("driver.repair", CrewStatus.PartName(mended, "of", Texts), Mathf.CeilToInt(_crew.TurretRepair.SecondsLeft))
                : _station.Role == CrewRole.Gunner
                ? Texts.Get("gunner.player")
                : CrewStatus.GunnerLine(_gunner.Mode, _gunner.CurrentTarget.HasValue, _turret.ReloadRemaining > 0, Texts, _gunner.Block);
            if (_crew.Abandoned) (_driver.text, _gunnerLine.text) = (Texts.Get("crew.abandoned"), "");
            _fireMode.text = Texts.Get(_gunner.Mode switch
            {
                FireMode.HoldFire => "fire.hold", FireMode.FreeFire => "fire.free", _ => "fire.defend"
            });
            _fireMode.color = Ui.Dim;
        }

        /// <summary>The battle is won, or cannot be finished any more. Either way a new one is offered.</summary>
        void ShowBattle()
        {
            _lesson = LessonDirector.Active;
            if (_lesson && _lesson.Lesson)
            {
                _end.text = !_lesson.Ended ? "" : $"{Texts.Get("lesson.finished", Texts.Get(_lesson.Lesson.TextKey + ".title"))}\n{(GameSession.LessonPaid > 0 ? Texts.Get("lesson.paid", GameSession.LessonPaid) : Texts.Get("lesson.paid_before"))}";
                return;
            }
            if (!_director) _director = FindAnyObjectByType<MissionDirector>();
            if (_director && _director.Mission)
            {
                _end.text = _director.Result == MissionEnd.None ? "" : Texts.Get("mission.end." + _director.Result.ToString().ToLowerInvariant());
                return;
            }
            var enemies = 0;
            var lightOnly = true;
            foreach (var target in BattleRegistry.Active.Targets)
            {
                if (target is not EnemyVehicle) continue;
                enemies++;
                lightOnly &= target.Kind == TargetKind.Light;
            }
            _hadEnemies |= enemies > 0;
            var reason = _crew.Abandoned ? "end.abandoned" : !_hadEnemies ? null : enemies == 0 ? "end.won" : DeadEnd.Reason(_health.Parts, _health.Kits, _turret.Ammo, lightOnly);
            _end.text = reason == null ? "" : $"{Texts.Get(reason)}\n{Texts.Get("end.new_battle")}";
        }

        void ShowOptics()
        {
            var disturbed = _rig.InOptics && _health.Parts[VehiclePart.Optics] != PartStatus.Ok;
            _noise.gameObject.SetActive(disturbed);
            _noise.color = new Color(1, 1, 1, _health.Parts.Works(VehiclePart.Optics) ? .6f : .95f);
            if (disturbed) _noise.uvRect = new Rect(Chance.value, Chance.value, Screen.width / 384f, Screen.height / 384f);
            _crosshair.SetActive(_rig.InOptics);
            ShowPreciseAim();
            var aiming = _station.Role == CrewRole.Gunner;
            var camera = Camera.main;
            _gunMarker.gameObject.SetActive(aiming && camera);
            if (!_rig.InOptics) return;
            _distance.text = (_rig.MeasuredDistance is { } metres ? Texts.Get("hud.distance", metres) + ", " : "") + Texts.Get("hud.magnification", _rig.Magnification);
            if (!aiming || !camera) return;

            // Where a shot would land now. It meets the cross once the turret has caught up.
            var distance = Vector3.Distance(_sockets.Gun.position, _rig.AimPoint);
            var drop = TurretMath.DropCompensationDeg(distance, _turret.Weapons.MuzzleSpeed);
            var landing = Quaternion.AngleAxis(drop, _sockets.Gun.right) * _sockets.Gun.forward;
            var view = camera.WorldToViewportPoint(_sockets.Gun.position + landing * distance);
            _gunMarker.gameObject.SetActive(view.z > 0);
            _gunMarker.anchorMin = _gunMarker.anchorMax = new Vector2(view.x, view.y);
        }

        /// <summary>In the periscope how the aim is doing, at the gun where to point for a hit.</summary>
        void ShowPreciseAim()
        {
            const float stuckDeg = 2;
            var aimed = _navigator.PreciseAim;
            var id = aimed.Last;
            _aim.text = _station.OnPeriscope && id is { } held ? Texts.Get("hud.precise_aim", Mathf.CeilToInt(aimed.SecondsLeft(held)))
                : _station.Role == CrewRole.Gunner && _turret.BarrelBlocked && _turret.AimErrorDeg > stuckDeg ? Texts.Get("hud.barrel_stuck") : "";

            LeadPoint = null;
            if (_station.Role == CrewRole.Gunner && _navigator.TryLead(_sockets.Gun.position, _turret.Weapons.MuzzleSpeed, out var lead, out var distance))
            {
                LeadPoint = lead;
                _lead.text = Texts.Get("hud.distance", distance);
            }
            var camera = Camera.main;
            var view = LeadPoint is { } point && camera ? camera.WorldToViewportPoint(point) : Vector3.back;
            _leadMarker.gameObject.SetActive(view.z > 0);
            _leadMarker.anchorMin = _leadMarker.anchorMax = new Vector2(view.x, view.y);
        }

        void ShowHelp()
        {
            const float space = 28;
            _helpText.text = HelpFor(_station);
            var height = _helpText.GetPreferredValues(_helpText.text, _helpText.rectTransform.sizeDelta.x, 0).y;
            _helpText.rectTransform.sizeDelta = new Vector2(470, height);
            ((RectTransform)_help.transform).sizeDelta = new Vector2(496, height + space);
        }

        static string HelpFor(CrewStation station)
        {
            var own = station.OnMap ? "help.map" : station.OnPeriscope ? "help.periscope"
                : station.Role == CrewRole.Gunner ? "help.gunner" : "help.driver";
            var help = $"{station.Texts.Get(own)} | {station.Texts.Get("help.common")}".Replace(" | ", "\n");
            if (station.Role != CrewRole.Gunner) return help;
            foreach (var type in AmmoBar.Shown) help += $"\n<size=18><color=#FFD933>{AmmoBar.Describe(type, station.Texts)}</color></size>";
            return help;
        }
    }
}
