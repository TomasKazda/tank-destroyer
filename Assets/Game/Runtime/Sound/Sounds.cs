using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Plays everything that is heard. It has a fixed number of voices: when all are busy, the one that has least left gives way.
    /// Far bangs come later than they are seen. In the pause only the signals are heard.
    /// </summary>
    public sealed class Sounds : MonoBehaviour
    {
        public const int MostVoices = 32;
        const int Shots = 13, SignalVoices = 3, OtherVehicles = 3;
        const float SpeedOfSound = 340, FarFrom = 230, MostDelay = 4;

        sealed class Voice
        {
            public AudioSource Source;
            public float Volume = 1, Ends;
            public SoundGroup Group;
            public Transform Follow;
            public bool Follows;
        }

        static Sounds _instance;
        public static Sounds Instance => _instance ? _instance : _instance = Make();

        readonly Dictionary<string, SoundBank.Entry> _bank = new();
        readonly List<Voice> _shots = new(), _signals = new(), _all = new();
        readonly Dictionary<string, int> _turns = new();
        readonly List<TankChassis> _near = new();
        VehicleSound _own;
        readonly VehicleSound[] _others = new VehicleSound[OtherVehicles];
        Voice _turret, _ownGun, _otherGun, _repair, _fire, _wind, _birds;
        float _ownGunUntil, _otherGunUntil, _radioAt, _muffled, _lastYaw, _turning;
        CrewStation _station;
        TankTurret _gun;
        VehicleHealth _health;
        MissionDirector _mission;
        LessonDirector _lesson;
        bool _lessonOver;
        AudioLowPassFilter _walls;
        AudioListener _ears;
        bool _wasLoading;
        CampaignState _campaign;
        int _money;
        int? _marked;

        /// <summary>Names of what has been started, the last ones first; for checks.</summary>
        internal readonly List<string> Heard = new();
        public int Playing => _all.FindAll(v => v.Source.isPlaying).Count;
        public int Voices => _all.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() => _ = Instance;

        static Sounds Make()
        {
            var sounds = new GameObject("Sounds").AddComponent<Sounds>();
            DontDestroyOnLoad(sounds.gameObject);
            return sounds;
        }

        // --- voices ------------------------------------------------------------------------
        void Awake()
        {
            foreach (var entry in Resources.Load<SoundBank>("Sounds").Entries) _bank[entry.Key] = entry;
            for (var i = 0; i < Shots; i++) _shots.Add(New("Shot"));
            for (var i = 0; i < SignalVoices; i++)
            {
                var voice = New("Signal");
                (voice.Source.spatialBlend, voice.Source.ignoreListenerPause, voice.Source.bypassListenerEffects) = (0, true, true);
                _signals.Add(voice);
            }
            _own = new VehicleSound(Loop("EngineIdle"), Loop("EngineDrive"), Loop("Tracks"));
            for (var i = 0; i < OtherVehicles; i++) _others[i] = new VehicleSound(null, Loop("OtherEngine"), null);
            (_turret, _ownGun, _otherGun) = (Loop("TurretLoop"), Loop("MachineGun"), Loop("MachineGun"));
            (_repair, _fire, _wind, _birds) = (Loop("Repair"), Loop("Fire"), Loop("Wind"), Loop("Birds"));
            _wind.Source.spatialBlend = _birds.Source.spatialBlend = 0;
        }

        Voice New(string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            var voice = new Voice { Source = source };
            _all.Add(voice);
            return voice;
        }

        Voice Loop(string key)
        {
            var voice = New(key);
            var entry = _bank[key];
            (voice.Source.clip, voice.Source.loop, voice.Source.volume, voice.Group) = (entry.Clips[0], true, 0, entry.Group);
            (voice.Source.minDistance, voice.Source.maxDistance) = (entry.Near, entry.Far);
            voice.Volume = entry.Volume;
            return voice;
        }

        static float Share(SoundGroup group) => group switch
        {
            SoundGroup.Battle => SettingsFile.Current.BattleVolume, SoundGroup.Surroundings => SettingsFile.Current.AmbientVolume, _ => SettingsFile.Current.SignalVolume
        };

        /// <summary>Loops go on only while they can be heard.</summary>
        static void Set(Voice voice, float loud, float pitch = 1)
        {
            if (voice == null) return;
            var volume = Mathf.Clamp01(loud) * voice.Volume * Share(voice.Group);
            voice.Source.volume = Mathf.MoveTowards(voice.Source.volume, volume, Time.unscaledDeltaTime * 4);
            voice.Source.pitch = pitch;
            if (voice.Source.volume > .001f == voice.Source.isPlaying) return;
            if (voice.Source.isPlaying) voice.Source.Pause();
            else if (volume > 0) voice.Source.Play();
        }

        AudioClip Next(SoundBank.Entry entry)
        {
            _turns.TryGetValue(entry.Key, out var turn);
            _turns[entry.Key] = turn + 1;
            return entry.Clips[turn % entry.Clips.Length];
        }

        void Note(string key)
        {
            Heard.Insert(0, key);
            if (Heard.Count > 60) Heard.RemoveAt(60);
        }

        Vector3 Ears => _ears ? _ears.transform.position : Vector3.zero;

        public void Play(string key, Vector3 at, float loud = 1, float wait = 0, float vary = .05f, Transform follow = null)
        {
            if (!_ears) return;
            var entry = _bank[key];
            var distance = Vector3.Distance(at, Ears);
            if (distance > entry.Far) return;
            Note(key);
            var voice = _shots[0];
            foreach (var other in _shots)
                if (other.Ends < voice.Ends) voice = other;
            var delay = wait + Mathf.Min(MostDelay, distance / SpeedOfSound);
            var source = voice.Source;
            source.Stop();
            source.transform.position = at;
            source.clip = Next(entry);
            (source.minDistance, source.maxDistance) = (entry.Near, entry.Far);
            source.pitch = 1 + Chance.Range(-vary, vary);
            source.volume = entry.Volume * loud * Share(entry.Group);
            source.priority = distance < 60 ? 32 : 128;
            (voice.Volume, voice.Group, voice.Follow, voice.Follows, voice.Ends) = (entry.Volume * loud, entry.Group, follow, follow, Time.unscaledTime + delay + source.clip.length);
            source.PlayDelayed(delay);
        }

        /// <summary>Clicks and messages: no place, heard in the pause as well.</summary>
        public void Signal(string key, float loud = 1)
        {
            if (!_ears) return;
            var entry = _bank[key];
            Note(key);
            var voice = _signals[0];
            foreach (var other in _signals)
                if (other.Ends < voice.Ends) voice = other;
            voice.Source.clip = Next(entry);
            voice.Source.volume = entry.Volume * loud * Share(entry.Group);
            voice.Ends = Time.unscaledTime + voice.Source.clip.length;
            voice.Source.Play();
        }

        // --- what happened -----------------------------------------------------------------
        void OnEnable()
        {
            BattleEvents.Fired += OnFired;
            BattleEvents.Landed += OnLanded;
            BattleEvents.Exploded += OnExploded;
            BattleEvents.Destroyed += OnDestroyed;
            BattleEvents.Toppled += OnToppled;
            SceneManager.sceneUnloaded += Hush;
        }

        void OnDisable()
        {
            BattleEvents.Fired -= OnFired;
            BattleEvents.Landed -= OnLanded;
            BattleEvents.Exploded -= OnExploded;
            BattleEvents.Destroyed -= OnDestroyed;
            BattleEvents.Toppled -= OnToppled;
            SceneManager.sceneUnloaded -= Hush;
            Leave();
            AudioListener.pause = false;
        }

        /// <summary>Nothing of a battle is heard after it has been left, not even a shot that is still on its way.</summary>
        void Hush(Scene _)
        {
            foreach (var voice in _shots)
            {
                voice.Source.Stop();
                (voice.Ends, voice.Follow, voice.Follows) = (0, null, false);
            }
            foreach (var gun in new[] { _ownGun, _otherGun }) gun.Source.Stop();
            _ownGunUntil = _otherGunUntil = 0;
            _whistling.Clear();
        }

        bool Far(Vector3 at) => Vector3.Distance(at, Ears) > FarFrom;

        void OnFired(BattleEvents.Shot shot)
        {
            var own = _gun && shot.Gun == _gun;
            if (shot.Ammo == AmmoType.MachineGun)
            {
                const float round = .16f; // the loop goes on until the next round is late
                if (own) _ownGunUntil = Time.time + round;
                else
                {
                    _otherGunUntil = Time.time + round;
                    _otherGun.Source.transform.position = shot.Muzzle;
                }
                return;
            }
            if (shot.Ammo == AmmoType.Missile) Play("MissileFire", shot.Muzzle);
            else Play(Far(shot.Muzzle) ? "CannonFar" : "CannonFire", shot.Muzzle);
            if (own && _gun.Weapons.Stock.Length > 0) Play("Reload", shot.Muzzle, 1, .9f, .02f, _gun.transform);
        }

        void OnLanded(BattleEvents.Hit hit)
        {
            var us = _gun && hit.Body && hit.Body.gameObject == _gun.gameObject;
            if (hit.Ammo == AmmoType.MachineGun)
            {
                if (hit.Surface == HitSurface.Vehicle && Chance.value < .5f) Play("Pebble", hit.Point, us ? 1.6f : 1, 0, .2f);
                return;
            }
            if (hit.Ammo is AmmoType.HighExplosive or AmmoType.Missile) Play(Far(hit.Point) ? "ExplosionFar" : "Explosion", hit.Point);
            switch (hit.Surface)
            {
                case HitSurface.Vehicle:
                    Play(hit.Pierced ? "Penetration" : "ArmorHit", hit.Point);
                    if (!hit.Pierced && Vector3.Angle(-hit.Direction, hit.Normal) > 40) Play("Ricochet", hit.Point, 1, .03f, .12f);
                    if (us) Play("HitInside", Ears, hit.Pierced ? 1 : .6f);
                    break;
                case HitSurface.Water: Play("Splash", hit.Point); break;
                default: Play("HitGround", hit.Point, hit.Ammo == AmmoType.HighExplosive ? .6f : 1, 0, .12f); break;
            }
        }

        void OnExploded(Vector3 at, float size) => Play(Far(at) ? "ExplosionFar" : "Explosion", at);
        void OnDestroyed(EnemyVehicle vehicle, bool exploded) => Play(exploded ? "ExplosionBig" : Far(vehicle.AimPoint) ? "ExplosionFar" : "Explosion", vehicle.AimPoint);
        void OnToppled(Vector3 at) => Play("PoleFalls", at);

        void OnSaid(string _)
        {
            if (Time.unscaledTime < _radioAt) return;
            _radioAt = Time.unscaledTime + 1.2f;
            Signal(_station.IsImportant ? "Warning" : "RadioIn");
        }

        void OnEnded(MissionEnd end) => Signal(end == MissionEnd.Success ? "Won" : "Lost");

        // --- every frame -------------------------------------------------------------------
        void Meet()
        {
            if (!_ears) _ears = FindAnyObjectByType<AudioListener>();
            var station = _station ? _station : FindAnyObjectByType<CrewStation>();
            if (station && station != _station)
            {
                Leave();
                _station = station;
                _gun = station.GetComponent<TankTurret>();
                _station.Announced += OnSaid;
                (_lastYaw, _wasLoading, _turning) = (_gun.TurretYaw, false, 0);
                _health = station.GetComponent<VehicleHealth>();
                _health.PartChanged += OnBroken;
                (_lesson, _lessonOver) = (FindAnyObjectByType<LessonDirector>(), false);
                _mission = FindAnyObjectByType<MissionDirector>();
                if (_mission) _mission.Ended += OnEnded;
            }
        }

        void Leave()
        {
            if (_station is not null)
            {
                _station.Announced -= OnSaid;
            }
            if (_health is not null) _health.PartChanged -= OnBroken;
            if (_mission is not null) _mission.Ended -= OnEnded;
            (_station, _gun, _mission, _health, _lesson) = (null, null, null, null, null);
        }

        void Update()
        {
            Meet();
            if (!_ears) // nobody to hear it, the engine would only complain in every frame
            {
                foreach (var voice in _all)
                    if (voice.Source.isPlaying) voice.Source.Stop();
                return;
            }
            AudioListener.volume = SettingsFile.Current.Volume * SettingsFile.Current.Volume; // what sounds like a half
            AudioListener.pause = Time.timeScale == 0 || !Application.isEditor && !Application.isFocused;
            foreach (var voice in _shots)
                if (voice.Follow) voice.Source.transform.position = voice.Follow.position;
            foreach (var voice in _signals)
                if (!voice.Source.isPlaying) voice.Ends = 0;
            Money();
            Marks();
            Lesson();
            Muffle();
            if (AudioListener.pause) return;
            Set(_wind, _station ? 1 : .5f);
            Set(_birds, _station ? 0 : .5f); // the same few notes again and again are tiring in a long battle
            Vehicles();
            Guns();
            Fires();
        }

        void Money()
        {
            var campaign = GameSession.Campaign;
            var money = campaign?.Money ?? 0;
            if (campaign != null && campaign == _campaign && money < _money) Signal("Buy");
            (_campaign, _money) = (campaign, money);
        }

        void Lesson()
        {
            if (!_lesson) return;
            if (_lesson.Finished && !_lessonOver) Signal("Won");
            _lessonOver = _lesson.Finished;
        }

        void OnBroken(VehiclePart part)
        {
            if (part == VehiclePart.Engine && !_health.Parts.Works(part)) Play("EngineFail", _health.transform.position, 1, .2f, .03f, _health.transform);
        }

        void Marks()
        {
            var last = _station ? _station.Marks.Last : null;
            if (last != null && last != _marked) Signal("Mark");
            _marked = last;
        }

        /// <summary>Inside the tank everything is behind thick walls.</summary>
        void Muffle()
        {
            if (!_ears) return;
            if (!_walls || _walls.gameObject != _ears.gameObject) _walls = _ears.TryGetComponent<AudioLowPassFilter>(out var there) ? there : _ears.gameObject.AddComponent<AudioLowPassFilter>();
            var inside = _station && _station.Role != CrewRole.Driver;
            _muffled = Mathf.MoveTowards(_muffled, inside ? 1 : 0, Time.unscaledDeltaTime * 5);
            _walls.cutoffFrequency = Mathf.Lerp(22000, 2300, Mathf.Sqrt(_muffled));
        }

        /// <summary>The engine and the tracks of our own tank: the quiet mode has to sound quiet.</summary>
        static (float engine, float tracks) Loudness(DriveMode mode) => mode switch
        {
            DriveMode.Quiet => (.2f, .4f), DriveMode.Normal => (.7f, .85f), _ => (1, 1)
        };

        void Vehicles()
        {
            var own = _station ? _station.GetComponent<TankChassis>() : null;
            var (engine, tracks) = own ? Loudness(own.Engine.Mode) : (1, 1);
            var inside = own && _station.Role != CrewRole.Driver ? .8f : 1;
            _own.Tick(this, own, inside * engine, inside * tracks);
            _near.Clear();
            foreach (var chassis in TankChassis.All)
                if (chassis != own && chassis.HalfTrack > 0) _near.Add(chassis);
            _near.Sort((a, b) => (a.transform.position - Ears).sqrMagnitude.CompareTo((b.transform.position - Ears).sqrMagnitude));
            for (var i = 0; i < OtherVehicles; i++) _others[i].Tick(this, i < _near.Count ? _near[i] : null, 1, 1);
        }

        void Guns()
        {
            if (_gun)
            {
                var yaw = _gun.TurretYaw;
                var speed = Mathf.Abs(Mathf.DeltaAngle(_lastYaw, yaw)) / Mathf.Max(Time.deltaTime, 1e-4f);
                _lastYaw = yaw;
                var turns = speed > 1.2f;
                if (!turns && _turning > .35f) Play("TurretStop", _gun.transform.position);
                _turning = turns ? _turning + Time.deltaTime : 0;
                _turret.Source.transform.position = _ownGun.Source.transform.position = _gun.transform.position + Vector3.up * 2;
                Set(_turret, turns ? Mathf.InverseLerp(0, 12, speed) * .6f + .4f : 0, Mathf.Lerp(.8f, 1.15f, speed / 30));
                var loads = _gun.ReloadRemaining > 0;
                if (_wasLoading && !loads && _gun.CannonWorks) Play("ReloadDone", _gun.transform.position + Vector3.up * 1.5f, 1, 0, .02f, _gun.transform);
                _wasLoading = loads;
                var crew = _gun.GetComponent<TankCrew>();
                _repair.Source.transform.position = _gun.transform.position;
                Set(_repair, crew.Repair.Running || crew.TurretRepair.Running ? 1 : 0);
            }
            else
            {
                Set(_turret, 0);
                Set(_repair, 0);
            }
            Burst(_ownGun, _gun ? _ownGunUntil : 0);
            Burst(_otherGun, _otherGunUntil);
        }

        /// <summary>A burst starts and ends at once, without a fade.</summary>
        void Burst(Voice gun, float until)
        {
            var on = Time.time < until;
            gun.Source.volume = gun.Volume * Share(gun.Group);
            if (on == gun.Source.isPlaying) return;
            if (on) gun.Source.Play();
            else
            {
                gun.Source.Stop();
                Play("MachineGunEnd", gun.Source.transform.position);
            }
        }

        void Fires()
        {
            var nearest = Effects.Instance.NearestFire(Ears);
            if (nearest is { } fire) _fire.Source.transform.position = fire;
            Set(_fire, nearest == null ? 0 : 1);
            foreach (var missile in Missile.InFlight)
                if (!_whistling.Contains(missile) && Vector3.Distance(missile.transform.position, Ears) < _bank["MissileFly"].Far)
                {
                    _whistling.Add(missile);
                    Play("MissileFly", missile.transform.position, 1, .1f, .06f, missile.transform);
                }
            _whistling.RemoveWhere(m => !m);
            foreach (var voice in _shots)
                if (voice.Follows && !voice.Follow && voice.Source.isPlaying) voice.Source.volume = Mathf.MoveTowards(voice.Source.volume, 0, Time.deltaTime * 6); // its missile is gone
        }

        readonly HashSet<Missile> _whistling = new();

        /// <summary>Engine and tracks of one vehicle.</summary>
        sealed class VehicleSound
        {
            readonly Voice _idle, _drive, _tracks;
            TankChassis _chassis;
            bool _wasOn;
            float _revs;

            public VehicleSound(Voice idle, Voice drive, Voice tracks) => (_idle, _drive, _tracks) = (idle, drive, tracks);

            public void Tick(Sounds sounds, TankChassis chassis, float loud, float tracks)
            {
                if (chassis != _chassis)
                {
                    _chassis = chassis;
                    _wasOn = chassis && chassis.Engine.IsOn;
                    _revs = 0;
                }
                if (!chassis)
                {
                    Set(_idle, 0);
                    Set(_drive, 0);
                    Set(_tracks, 0);
                    return;
                }
                var place = chassis.transform.position + Vector3.up;
                if (_idle != null) _idle.Source.transform.position = place;
                if (_drive != null) _drive.Source.transform.position = place;
                if (_tracks != null) _tracks.Source.transform.position = place;
                var on = chassis.Engine.IsOn;
                if (on != _wasOn && _idle != null) sounds.Play(on ? "EngineStart" : "EngineStop", place, loud, 0, .02f, chassis.transform);
                _wasOn = on;
                var load = Mathf.Clamp01(Mathf.Abs(chassis.Input.Throttle) + Mathf.Abs(chassis.Input.Steer));
                var speed = Mathf.Max(Mathf.Abs(chassis.TrackSpeed(true)), Mathf.Abs(chassis.TrackSpeed(false)));
                var fast = Mathf.InverseLerp(0, Mathf.Max(5, chassis.Spec.MaxSpeedKmh / 3.6f), speed);
                _revs = Mathf.Lerp(_revs, on ? Mathf.Clamp01(load * .45f + fast * .7f) : 0, 1 - Mathf.Exp(-Time.deltaTime * 2.5f));
                Set(_idle, on ? loud * Mathf.Lerp(1, .15f, _revs * 1.6f) : 0, Mathf.Lerp(.9f, 1.35f, _revs));
                Set(_drive, on ? loud * (_idle == null ? Mathf.Lerp(.45f, 1, _revs) : Mathf.Clamp01(_revs * 1.7f - .05f)) : 0, Mathf.Lerp(.72f, 1.32f, _revs));
                Set(_tracks, tracks * Mathf.InverseLerp(.4f, 7, speed), Mathf.Lerp(.65f, 1.3f, fast));
            }
        }
    }
}
