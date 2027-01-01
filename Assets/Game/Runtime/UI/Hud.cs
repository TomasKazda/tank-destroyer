using System.Collections.Generic;
using System.Linq;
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
        TMP_Text _distance, _message, _hit, _end, _helpText, _keys;
        RectTransform _keysBox;
        GameObject _hitBox, _messageBox, _endBox;
        Image _hitStripe, _messageStripe;
        RawImage _noise;
        VehicleHealth _health;
        MissionDirector _director;
        LessonDirector _lesson;
        bool _hadEnemies;
        int _shownEnds;
        float _endUntil, _messageUntil, _keepUntil = float.NegativeInfinity, _hitUntil;

        public string DriverText => Seats.LineOf(CrewRole.Driver);
        public string GunnerText => Seats.LineOf(CrewRole.Gunner);
        public string MessageText => _message.text;
        public string HitText => _hit.text;
        public string EndText => _end.text;
        public float NoiseStrength => NoiseVisible ? _noise.color.a : 0;
        public bool NoiseVisible => _noise.gameObject.activeSelf;
        public DamagePanel Damage { get; private set; }
        public CrewBox Seats { get; private set; }
        public DriverGauges Gauges { get; private set; }
        /// <summary>What is in the gun, or why it cannot fire.</summary>
        public string LoadedText => CrewStatus.LoadedLine(_health.Parts.CannonWorks, _turret.Ammo.Loaded, _turret.Ammo.Count(_turret.Ammo.Loaded), _turret.ReloadRemaining, Texts);
        /// <summary>The scale of this tank in the chosen mode, with its damage and with whoever drives it now.</summary>
        public SpeedScale Speed => SpeedScale.Of(_chassis.Spec, _chassis.MassKg, _chassis.EngineBoost, _chassis.Engine.Mode, _chassis.CanMove ? _chassis.SpeedFactor : 0,
            _station.Role == CrewRole.Driver ? 1 : CrewSkills.At(_station.Skills.DriverSpeed, _station.Skills.DriverLevel));
        /// <summary>The large panels seen now.</summary>
        internal IEnumerable<RectTransform> ShownPanels => new[] { Seats.Panel, Gauges.Panel, Ammo.Panel, Damage.Panel, Objective.Panel }.Where(p => p.gameObject.activeInHierarchy);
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

        /// <summary>Names that do not change while playing. Again after a change of the keys or of the language.</summary>
        void NameKeys()
        {
            _keys.text = Texts.Get("hud.keys");
            var width = Mathf.Ceil(_keys.GetPreferredValues(_keys.text, 1000, 0).x);
            _keys.rectTransform.sizeDelta = new Vector2(width, _keys.rectTransform.sizeDelta.y);
            _keysBox.sizeDelta = new Vector2(width + 20, _keysBox.sizeDelta.y);
            _messageUntil = _hitUntil = 0; // what stands there may be in another language
            Seats.NameAll();
            Damage.NameAll();
            Gauges.NameAll();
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
                Tooltip.On(Seats.Place(role), () => Texts.Get(key));
            }
            for (var mode = FireMode.HoldFire; mode <= FireMode.FreeFire; mode++)
            {
                var key = "note." + mode.ToString().ToLowerInvariant();
                Tooltip.On(Seats.Fire.Place((int)mode), () => Texts.Get(key));
            }
            Tooltip.On(Damage.Panel, () => Texts.Get("note.vehicle"));
            Tooltip.On(Objective.Panel, () => Texts.Get("note.objective"));
            foreach (var (place, type) in Ammo.Columns) Tooltip.On(place, () => $"{AmmoBar.Describe(type, Texts)}\n{Texts.Get("note.crew_use", Texts.Get("use." + _turret.Ammo.Permission(type).ToString().ToLowerInvariant()).ToLowerInvariant())}");
        }

        /// <summary>The part of the screen a hint talks about.</summary>
        internal RectTransform Spot(HintSpot spot)
        {
            var place = spot switch
            {
                HintSpot.Crew => Seats.Panel, HintSpot.Ammo => Ammo.Panel, HintSpot.Vehicle => Damage.Panel, HintSpot.Objective => Objective.Panel, _ => null
            };
            return !place || place.gameObject.activeInHierarchy ? place : Seats.Panel; // another seat has it, and there the seats are changed
        }

        void ToggleHelp() => _help.SetActive(!_help.activeSelf);

        /// <summary>A click on the map view that belongs to a panel over it: roles, fire mode and ammunition.</summary>
        public bool TakesClick(Vector2 pixel)
        {
            bool On(Component c) => Ui.Contains(c, pixel);
            if (Crew.TakesClick(pixel) || Seats.TakesClick(pixel)) return true;
            if (!On(Ammo.Panel)) return On(Damage.Panel) || On(Repair.Panel) || On(Objective.Panel) || On(Hint.Panel) || On(Tips.Panel) || On(_help.transform);
            Crew.Toggle();
            return true;
        }

        void ShowMessage(string text)
        {
            if (Time.time < _keepUntil && !_station.IsImportant) return;
            if (_station.IsImportant) _keepUntil = Time.time + ImportantSeconds;
            Put(_messageBox, _message, text);
            _messageStripe.color = _station.IsImportant ? Ui.Warn : Ui.Dim;
            _messageUntil = Time.time + MessageSeconds;
        }

        void OnOwnHit(HitReport hit)
        {
            if (hit.Ammo == AmmoType.MachineGun) return; // ten a second and never any harm
            ShowHit(Game.HitText.Own(hit, _health.Parts, Texts), hit.Armor.Outcome == HitOutcome.Penetrated ? Ui.Bad : Ui.Dim);
        }

        void OnTargetHit(IBattleTarget target, HitReport hit)
        {
            if (hit.ShooterId == _turret.OwnerId && hit.Ammo != AmmoType.MachineGun)
                ShowHit(Game.HitText.OnTarget(hit, target.Condition, Texts), hit.Armor.Outcome == HitOutcome.Penetrated ? Ui.Bright : Ui.Dim);
        }

        void OnKnockOut(IBattleTarget target) => ShowHit(Texts.Get("target.out"), Ui.Bright);

        void ShowHit(string text, Color color)
        {
            Put(_hitBox, _hit, text);
            _hitStripe.color = color;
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
            _noise.transform.SetAsFirstSibling(); // grain is in the glass, not on the mask
            BuildSight(_root.transform);

            var panels = HudPanels.Add(_root.transform).gameObject; // over the picture
            SmallMap = panels.AddComponent<PeriscopeMap>();
            SmallMap.Init(_station);
            Seats = panels.AddComponent<CrewBox>();
            Seats.Init(_station);
            Gauges = panels.AddComponent<DriverGauges>();
            Gauges.Init(_station);
            Damage = panels.AddComponent<DamagePanel>();
            Damage.Init(_station);
            Ammo = panels.AddComponent<AmmoBar>();
            Ammo.Init(_station);
            Repair = panels.AddComponent<RepairMenu>();
            Repair.Init(_station);
            Crew = panels.AddComponent<CrewPanel>();
            Crew.Init(_station, Repair);

            var top = new Vector2(.5f, 1);
            (_hitBox, _hit, _hitStripe) = Banner("Hit", panels.transform, top, -64, 860, 50, 26);
            (_messageBox, _message, _messageStripe) = Banner("Message", panels.transform, top, -122, 860, 42, 22);
            (_endBox, _end, _) = Banner("End", panels.transform, new Vector2(.5f, .5f), 170, 900, 100, 28);

            _keysBox = Ui.Box("Keys", panels.transform, Vector2.one, new Vector2(-24, -24), new Vector2(240, 30));
            _keys = Ui.Label(_keysBox, new Vector2(10, -2), 220, 18, 26, Vector2.up);
            NameKeys();
            Controls.Changed += NameKeys;

            Objective = panels.AddComponent<ObjectiveBar>();
            Objective.Init(_station);
            _help = Ui.Pane("Help", panels.transform, Vector2.up, new Vector2(24, -24), new Vector2(496, 520)).gameObject;
            _helpText = Ui.Label(_help.transform, new Vector2(16, 14), 470, 21, 492);
            _helpText.alignment = TextAlignmentOptions.TopLeft;
            _helpText.lineSpacing = 12;
            _help.SetActive(false);

            Hint = panels.AddComponent<HintPanel>();
            Hint.Init(_station, this);
            Tips = panels.AddComponent<FirstTimeTips>();
            Tips.Init(_station, this);
            Pause = _root.AddComponent<PauseScreen>();
            Pause.Init(_station);
            Explain(canvas);
        }

        void BuildSight(Transform picture)
        {
            _crosshair = Ui.Rect("Crosshair", picture, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero).gameObject;
            foreach (var (position, size) in new[]
                     {
                         (new Vector2(-34, 0), new Vector2(44, 2)), (new Vector2(34, 0), new Vector2(44, 2)), (new Vector2(0, -34), new Vector2(2, 44))
                     })
                Ui.Fill(Ui.Rect("Line", _crosshair.transform, new Vector2(.5f, .5f), position, size), Ui.Bright);
            _distance = Ui.Label(_crosshair.transform, new Vector2(150, -44), 200, 24, 32, new Vector2(.5f, .5f));
            _aim = Ui.Label(_crosshair.transform, new Vector2(150, -76), 360, 22, 32, new Vector2(.5f, .5f));
            _aim.rectTransform.pivot = new Vector2(.28f, .5f); // same left edge as the distance
            _aim.color = Ui.Accent;
            _leadMarker = Ui.Rect("LeadMarker", picture, Vector2.zero, Vector2.zero, new Vector2(26, 26));
            _leadMarker.pivot = new Vector2(.5f, .5f);
            foreach (var (position, size) in new[] { (new Vector2(0, 12), new Vector2(26, 2)), (new Vector2(0, -12), new Vector2(26, 2)), (new Vector2(-12, 0), new Vector2(2, 26)), (new Vector2(12, 0), new Vector2(2, 26)) })
                Ui.Fill(Ui.Rect("Side", _leadMarker, new Vector2(.5f, .5f), position, size), Color.white);
            _lead = Ui.Label(_leadMarker, new Vector2(0, 26), 200, 22, 30, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            _gunMarker = Ui.Rect("GunMarker", picture, Vector2.zero, Vector2.zero, new Vector2(12, 12));
            _gunMarker.pivot = new Vector2(.5f, .5f);
            _gunMarker.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Fill(_gunMarker, Ui.Accent);
        }

        /// <summary>The box is as wide as what it says, the stripe tells how bad it is.</summary>
        static (GameObject box, TMP_Text text, Image stripe) Banner(string name, Transform parent, Vector2 corner, float y, float width, float height, float fontSize)
        {
            var box = Ui.Pane(name, parent, corner, new Vector2(0, y), new Vector2(width, height));
            var text = Ui.Label(box, Vector2.zero, width - 20, fontSize, height, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            text.text = "";
            var stripe = Ui.Rect("Stripe", box, Vector2.zero, Vector2.zero, new Vector2(8, height));
            return (box.gameObject, text, Ui.Fill(stripe, Ui.Dim));
        }

        static void Put(GameObject box, TMP_Text label, string text)
        {
            label.text = text;
            var rect = (RectTransform)box.transform;
            rect.sizeDelta = new Vector2(Mathf.Min(label.rectTransform.sizeDelta.x + 20, label.GetPreferredValues(text, 10000, 0).x + 52), rect.sizeDelta.y);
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
            var orders = _station.Orders;
            if (orders.EndCount != _shownEnds)
            {
                _shownEnds = orders.EndCount;
                _endUntil = Time.time + MessageSeconds;
            }
            var end = Time.time < _endUntil ? orders.LastEnd : OrderEndReason.None;
            var driver = CrewStatus.DriverLine(_crew.Source, orders.Kind, end, _chassis.Engine.IsOn, Texts, orders.LastEndedKind, _crew.RepairState);

            var gunner = _crew.TurretRepair.Part is { } mended && _crew.Source == ChassisSource.Repair && _crew.Repair.Requested
                ? Texts.Get("driver.repair", CrewStatus.PartName(mended, "of", Texts), Mathf.CeilToInt(_crew.TurretRepair.SecondsLeft))
                : _station.Role == CrewRole.Gunner
                ? Texts.Get("gunner.player")
                : CrewStatus.GunnerLine(_gunner.Mode, _gunner.CurrentTarget.HasValue, _turret.ReloadRemaining > 0, Texts, _gunner.Block);
            var spotted = 0;
            foreach (var target in BattleRegistry.Active.Targets)
                if (_navigator.IsSpotted(target.Id)) spotted++;
            var navigator = CrewStatus.NavigatorLine(_station.OnMap, _station.OnPeriscope, _health.Parts.Works(VehiclePart.Optics), spotted, Texts);
            if (_crew.Abandoned) (driver, gunner, navigator) = (Texts.Get("crew.abandoned"), "", "");
            Seats.Show(driver, gunner, navigator);
            var (speed, driving) = (Speed, _station.Role == CrewRole.Driver);
            Damage.Show(speed, !driving);
            Gauges.Show(driving, speed, _chassis.SpeedKmh, LoadedText);
            Ammo.Panel.gameObject.SetActive(!driving);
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
