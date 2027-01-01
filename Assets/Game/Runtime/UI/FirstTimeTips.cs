using System.Collections.Generic;
using System.Linq;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>One piece of advice when something happens to the player for the first time. Each only once, never two at a time and none in the lessons.</summary>
    public sealed class FirstTimeTips : MonoBehaviour
    {
        public const float ApartSeconds = 20, ShownSeconds = 9;
        const float StaleSeconds = 12, BarrelSeconds = 3, Width = 470, Margin = 24, Top = 64;

        readonly List<(string tip, float at)> _waiting = new();
        CrewStation _station;
        VehicleHealth _health;
        TankCrew _crew;
        TankTurret _turret;
        TankChassis _chassis;
        AutoGunner _gunner;
        Hud _hud;
        RectTransform _box;
        TMP_Text _title, _text;
        LessonDirector _lesson;
        float _until, _nextAt, _barrelFor;
        int _stopped, _delays;

        /// <summary>The key of the advice, for the record.</summary>
        public event System.Action<string> Given;

        public bool IsShown => _box.gameObject.activeSelf;
        public string Text => $"{_title.text}\n{_text.text}";
        public RectTransform Panel => _box;

        public void Init(CrewStation station, Hud hud)
        {
            Controls.Changed += Write;
            _station = station;
            _hud = hud;
            _health = station.GetComponent<VehicleHealth>();
            _crew = station.GetComponent<TankCrew>();
            _turret = station.GetComponent<TankTurret>();
            _chassis = station.GetComponent<TankChassis>();
            _gunner = station.GetComponent<AutoGunner>();
            _box = Ui.Pane("Tip", transform, Vector2.one, new Vector2(-Margin, -Top), new Vector2(Width, 120));
            _box.GetComponent<Image>().color = new Color(.05f, .06f, .05f, .9f);
            _title = Ui.Label(_box, new Vector2(24, -14), Width - 48, 25, 34, Vector2.up, TextAlignmentOptions.TopLeft);
            _title.color = Ui.Accent;
            _text = Ui.Label(_box, new Vector2(24, -52), Width - 48, 20, 60, Vector2.up, TextAlignmentOptions.TopLeft);
            _text.lineSpacing = 6;
            _box.gameObject.SetActive(false);
            _health.PartChanged += OnPart;
            _health.WasHit += OnOwnHit;
            BattleRegistry.Active.TargetHit += OnTargetHit;
        }

        void OnDestroy()
        {
            Controls.Changed -= Write;
            if (_health)
            {
                _health.PartChanged -= OnPart;
                _health.WasHit -= OnOwnHit;
            }
            if (BattleRegistry.Exists) BattleRegistry.Active.TargetHit -= OnTargetHit;
        }

        static bool Seen(string tip) => SettingsFile.Current.Seen.Contains(tip);

        /// <summary>Waits for its turn; what is no longer true by then is not said.</summary>
        void Offer(string tip)
        {
            if (!SettingsFile.Current.Tips || Seen(tip)) return;
            var known = _waiting.FindIndex(w => w.tip == tip);
            if (known >= 0) _waiting[known] = (tip, Time.time);
            else _waiting.Add((tip, Time.time));
        }

        void OnPart(VehiclePart part)
        {
            if (_health.Parts.Works(part)) return;
            if (part is VehiclePart.LeftTrack or VehiclePart.RightTrack) Offer("track");
            else if (part == VehiclePart.AmmoRack) Offer("rack");
            else if (part is VehiclePart.Engine or VehiclePart.Cannon or VehiclePart.TurretDrive) Offer(_health.Kits > 0 ? "kit" : "no_kits");
        }

        void OnOwnHit(HitReport hit)
        {
            if (hit.Armor.EraUsed) Offer("era");
            if (hit.Ammo == AmmoType.Missile && hit.Armor.Outcome == HitOutcome.Penetrated) Offer("missile");
            if (hit.Armor.Outcome == HitOutcome.Penetrated && hit.Ammo != AmmoType.MachineGun && (_crew.Repair.Requested || _crew.TurretRepair.Requested) && ++_delays >= 2) Offer("repair_under_fire");
        }

        void OnTargetHit(IBattleTarget target, HitReport hit)
        {
            if (hit.ShooterId != _turret.OwnerId || hit.Ammo == AmmoType.MachineGun || target.Kind != TargetKind.Tank) return;
            _stopped = hit.Armor.Outcome == HitOutcome.Penetrated ? 0 : _stopped + 1;
            if (_stopped >= 2) Offer("strong_front");
        }

        void Watch()
        {
            if (_gunner.Block == GunnerBlock.SavingReserve) Offer("reserve");
            if (_chassis.Engine.Overheated) Offer("overheated");
            _barrelFor = _turret.BarrelBlocked && _turret.AimErrorDeg is > 5 and < 180 ? _barrelFor + Time.deltaTime : 0;
            if (_barrelFor > BarrelSeconds) Offer("barrel");
        }

        void LateUpdate()
        {
            _lesson = LessonDirector.Active;
            if (_lesson && _lesson.Lesson || _crew.Abandoned)
            {
                _box.gameObject.SetActive(false);
                _waiting.Clear();
                return;
            }
            Watch();
            _waiting.RemoveAll(w => Time.time - w.at > StaleSeconds);
            var covered = _hud.HelpOpen && _station.OnPeriscope || _hud.Pause.IsOpen;
            if (Time.time >= _nextAt && _waiting.Count > 0 && !covered)
            {
                Show(_waiting[0].tip);
                _waiting.RemoveAt(0);
            }
            var shown = Time.time < _until && !covered;
            _box.gameObject.SetActive(shown);
            if (!shown) return;
            var left = _station.Role == CrewRole.Navigator; // the small map or the ammunition has the right side
            _box.anchorMin = _box.anchorMax = _box.pivot = left ? Vector2.up : Vector2.one;
            _box.anchoredPosition = left ? new Vector2(Margin, -190) : new Vector2(-Margin, -Top);
        }

        void Show(string tip)
        {
            Given?.Invoke("tip." + tip);
            _until = Time.time + ShownSeconds;
            _nextAt = Time.time + ApartSeconds;
            _tip = tip;
            Write();
            SettingsFile.Current.Seen = SettingsFile.Current.Seen.Append(tip).ToArray();
            SettingsFile.Save();
        }

        string _tip;

        /// <summary>Again after a change of the keys or of the language.</summary>
        void Write()
        {
            if (_tip == null) return;
            var tip = _tip;
            _title.text = $"<b>{_station.Texts.Get("tip." + tip)}</b>";
            var text = _text.text = _station.Texts.Get($"tip.{tip}.text");
            var height = _text.GetPreferredValues(text, Width - 48, 0).y;
            _text.rectTransform.sizeDelta = new Vector2(Width - 48, height);
            _box.sizeDelta = new Vector2(Width, height + 74);
        }
    }
}
