using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Smoke, fire, dust and sparks. Everything comes out of six shared emitters with a fixed number of particles, so no fight,
    /// however big, can draw more than that and nothing is left behind.
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        public const int MostSmoke = 1400, MostDust = 900, MostSparks = 500, MostGlow = 60, MostClods = 500, MostFire = 300;
        const float OwnShotSeconds = .8f;

        static readonly Color SmokeGrey = new(.42f, .41f, .4f), SmokeBlack = new(.07f, .065f, .06f), Earth = new(.42f, .34f, .24f), Chalk = new(.72f, .68f, .6f), Spray = new(.8f, .85f, .88f);

        static Effects _instance;
        public static Effects Instance => _instance ? _instance : _instance = Make();

        ParticleSystem _smoke, _fire, _dust, _sparks, _glow, _clods;
        readonly Dictionary<TankChassis, VehicleTrail> _trails = new();
        readonly List<TankChassis> _gone = new();
        readonly List<(Transform at, float since, float size)> _fires = new();
        Light _flash;
        float _flashLeft;

        public int Alive => _smoke.particleCount + _fire.particleCount + _dust.particleCount + _sparks.particleCount + _glow.particleCount + _clods.particleCount;
        public int Fires => _fires.Count;
        internal ParticleSystem Smoke => _smoke;

        /// <summary>The closest wreck that still burns.</summary>
        public Vector3? NearestFire(Vector3 to)
        {
            Vector3? best = null;
            foreach (var (at, since, _) in _fires)
                if (at && Time.time - since < 70 && (best is not { } b || (at.position - to).sqrMagnitude < (b - to).sqrMagnitude)) best = at.position;
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() => _ = Instance;

        static Effects Make()
        {
            var effects = new GameObject("Effects").AddComponent<Effects>();
            DontDestroyOnLoad(effects.gameObject);
            return effects;
        }

        void Awake()
        {
            _smoke = Emitter("Smoke", "Smoke", MostSmoke, new[] { 0f, .9f, .5f, .75f, 1, 0 }, 2.6f, 2);
            _fire = Emitter("Fire", "Fire", MostFire, new[] { 0f, 1, .4f, .85f, 1, 0 }, 1.9f, 2);
            _dust = Emitter("Dust", "Smoke", MostDust, new[] { 0f, .8f, .25f, 1, 1, 0 }, 3.2f, 2);
            _clods = Emitter("Clods", "Smoke", MostClods, new[] { 0f, 1, .7f, 1, 1, 0 }, 1.1f, 2);
            _sparks = Emitter("Sparks", "Glow", MostSparks, new[] { 0f, 1, .5f, .8f, 1, 0 }, .5f, 0);
            _glow = Emitter("Glow", "Glow", MostGlow, new[] { 0f, 1, .4f, .6f, 1, 0 }, 1.25f, 0);
            Stretch(_sparks, .035f, 1.2f);
            Stretch(_clods, .02f, 1);
            foreach (var falling in new[] { _sparks, _clods })
            {
                var main = falling.main;
                main.gravityModifier = 1;
            }
            _flash = new GameObject("Flash").AddComponent<Light>();
            _flash.transform.SetParent(transform, false);
            _flash.color = new Color(1, .66f, .32f);
            _flash.shadows = LightShadows.None;
            _flash.enabled = false;
        }

        void OnEnable()
        {
            BattleEvents.Fired += OnFired;
            BattleEvents.Landed += OnLanded;
            BattleEvents.Exploded += Explosion;
            BattleEvents.Destroyed += OnDestroyed;
            SceneManager.sceneUnloaded += Forget;
        }

        void OnDisable()
        {
            BattleEvents.Fired -= OnFired;
            BattleEvents.Landed -= OnLanded;
            BattleEvents.Exploded -= Explosion;
            BattleEvents.Destroyed -= OnDestroyed;
            SceneManager.sceneUnloaded -= Forget;
        }

        void Forget(Scene _)
        {
            foreach (var emitter in new[] { _smoke, _fire, _dust, _sparks, _glow, _clods }) emitter.Clear();
            _fires.Clear();
            foreach (var trail in _trails.Values) trail.Remove();
            _trails.Clear();
            GroundMarks.Clear();
        }

        /// <param name="alpha">Pairs of time and alpha.</param>
        ParticleSystem Emitter(string name, string material, int most, float[] alpha, float grow, int tiles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop();
            var main = system.main;
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.loop = true;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(alpha[1], alpha[0]), new GradientAlphaKey(alpha[3], alpha[2]), new GradientAlphaKey(alpha[5], alpha[4]) });
            color.color = gradient;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1, 0, (grow - 1) * 2), new Keyframe(1, grow, 0, 0)));
            var slower = system.limitVelocityOverLifetime;
            slower.enabled = tiles > 0;
            slower.limit = 0;
            slower.dampen = 0;
            slower.drag = 1.1f;
            if (tiles > 0)
            {
                var pictures = system.textureSheetAnimation;
                pictures.enabled = true;
                pictures.numTilesX = pictures.numTilesY = tiles;
                pictures.frameOverTime = 0;
                pictures.startFrame = new ParticleSystem.MinMaxCurve(0, .999f);
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Effects/" + material);
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.maxParticleSize = 3;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (tiles > 0) renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent });
            system.Play();
            return system;
        }

        static void Stretch(ParticleSystem system, float bySpeed, float length)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = bySpeed;
            renderer.lengthScale = length;
        }

        static void Emit(ParticleSystem system, Vector3 at, Vector3 velocity, float size, float seconds, Color color) => system.Emit(new ParticleSystem.EmitParams
        {
            position = at, velocity = velocity, startSize = size, startLifetime = seconds, startColor = color, rotation = Chance.Range(0, 360f), angularVelocity = Chance.Range(-12f, 12f)
        }, 1);

        /// <summary>Fewer particles in the simpler picture, but at least one. Only for what hides nobody: dust, sparks and clods.</summary>
        static int Few(float count) => Mathf.Max(1, Mathf.RoundToInt(count * PictureDetail.Particles));

        static Color Clear(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

        // --- what happens ------------------------------------------------------------------
        void OnFired(BattleEvents.Shot shot)
        {
            var own = shot.Gun && shot.Gun.GetComponent<CrewStation>() is { } station && station.Role != CrewRole.Driver;
            if (shot.Ammo == AmmoType.MachineGun)
            {
                Emit(_glow, shot.Muzzle + shot.Direction * .25f, Vector3.zero, .5f, .05f, new Color(1, .7f, .35f, .8f));
                if (Chance.value < .3f && !own) Emit(_smoke, shot.Muzzle + shot.Direction * .3f, shot.Direction * 2, .25f, .7f, Clear(SmokeGrey, .16f));
                return;
            }
            var big = shot.Ammo == AmmoType.Missile ? .55f : 1;
            Emit(_glow, shot.Muzzle + shot.Direction * .9f, shot.Direction * 6, 4.2f * big, .09f, new Color(1, .72f, .4f, 1));
            Emit(_glow, shot.Muzzle + shot.Direction * 2, shot.Direction * 14, 2.4f * big, .12f, new Color(1, .55f, .22f, 1));
            Light(shot.Muzzle + shot.Direction, 26 * big, .12f);
            var seconds = own ? OwnShotSeconds : 2.6f; // the gunner needs to see where it went
            for (var i = 0; i < (own ? 12 : 26); i++)
            {
                var aside = Vector3.ProjectOnPlane(Chance.onUnitSphere, shot.Direction);
                Emit(_smoke, shot.Muzzle + shot.Direction * Chance.Range(.2f, 1.6f), shot.Direction * Chance.Range(1, 15f) * big + aside * Chance.Range(.5f, 4f), Chance.Range(.6f, 1.2f) * big, seconds * Chance.Range(.5f, 1), Clear(SmokeGrey, own ? .22f : .4f));
            }
            if (!Physics.Raycast(shot.Muzzle, Vector3.down, out var ground, 4, ~0, QueryTriggerInteraction.Ignore)) return;
            for (var i = 0; i < Few(own ? 8 : 18); i++) // the blast lifts the dust in front of the tank
            {
                var way = Quaternion.Euler(0, Chance.Range(-65f, 65f), 0) * Vector3.ProjectOnPlane(shot.Direction, Vector3.up).normalized;
                Emit(_dust, ground.point + way * Chance.Range(.5f, 3) + Vector3.up * .15f, way * Chance.Range(2, 8f) + Vector3.up * Chance.Range(.2f, 1.2f), Chance.Range(.7f, 1.4f), own ? OwnShotSeconds : Chance.Range(1.2f, 2.6f), Clear(Earth, .3f));
            }
        }

        void OnLanded(BattleEvents.Hit hit)
        {
            var out_ = Vector3.Reflect(hit.Direction, hit.Normal);
            if (hit.Ammo == AmmoType.MachineGun)
            {
                if (hit.Surface == HitSurface.Vehicle) Sparks(hit.Point, hit.Normal, out_, 3, 9);
                else if (Chance.value < .5f) Emit(_dust, hit.Point, hit.Normal * 1.6f, .3f, .7f, Clear(ColorOf(hit.Surface), .45f));
                return;
            }
            if (hit.Ammo is AmmoType.HighExplosive or AmmoType.Missile) Explosion(hit.Point + hit.Normal * .3f, 1.9f);
            switch (hit.Surface)
            {
                case HitSurface.Vehicle:
                    Emit(_glow, hit.Point, Vector3.zero, 2.6f, .1f, new Color(1, .75f, .45f, 1));
                    Light(hit.Point + hit.Normal * .5f, 14, .1f);
                    Sparks(hit.Point, hit.Normal, out_, 34, 24);
                    for (var i = 0; i < Few(6); i++) Emit(_smoke, hit.Point, hit.Normal * Chance.Range(.5f, 3) + Chance.insideUnitSphere, Chance.Range(.35f, .7f), Chance.Range(.7f, 1.5f), Clear(SmokeGrey, .35f));
                    break;
                case HitSurface.Water:
                    Fountain(hit.Point, Vector3.up, Spray, 5, 1.2f);
                    break;
                default:
                    Fountain(hit.Point, hit.Normal, ColorOf(hit.Surface), hit.Ammo == AmmoType.HighExplosive ? 8 : 5, 1);
                    if (hit.Surface == HitSurface.Ground && hit.Normal.y > .7f) GroundMarks.Burn(hit.Point, hit.Normal, hit.Ammo == AmmoType.HighExplosive ? 2.2f : 1);
                    break;
            }
        }

        static Color ColorOf(HitSurface surface) => surface switch { HitSurface.Building => Chalk, HitSurface.Water => Spray, _ => Earth };

        /// <summary>Earth or water thrown up.</summary>
        void Fountain(Vector3 at, Vector3 up, Color color, float speed, float size)
        {
            for (var i = 0; i < Few(22); i++)
                Emit(_dust, at + Chance.insideUnitSphere * .3f, up * (speed * Chance.Range(.15f, 1)) + Chance.insideUnitSphere * (speed * .28f), Chance.Range(.5f, 1.1f) * size, Chance.Range(.9f, 2.4f), Clear(color, .5f));
            for (var i = 0; i < Few(16); i++)
                Emit(_clods, at, up * (speed * Chance.Range(.7f, 1.7f)) + Chance.insideUnitSphere * (speed * .5f), Chance.Range(.08f, .2f) * size, Chance.Range(.7f, 1.5f), Clear(color * .55f, .95f));
        }

        void Sparks(Vector3 at, Vector3 normal, Vector3 way, int count, float speed)
        {
            for (var i = 0; i < Few(count); i++)
            {
                var v = (Vector3.Lerp(normal, way, Chance.value) + Chance.insideUnitSphere * .75f).normalized * (speed * Chance.Range(.2f, 1));
                Emit(_sparks, at, v, Chance.Range(.03f, .075f), Chance.Range(.15f, .55f), new Color(1, Chance.Range(.55f, .85f), .35f, 1));
            }
        }

        public void Explosion(Vector3 at, float size)
        {
            Emit(_glow, at, Vector3.zero, size * 3.4f, .13f, new Color(1, .7f, .4f, 1));
            Light(at + Vector3.up * size * .4f, 14 * size, .22f);
            for (var i = 0; i < 7 + size * 4; i++) Hot(at + Chance.insideUnitSphere * (size * .35f), Chance.insideUnitSphere * (size * 2.2f) + Vector3.up * size, Chance.Range(.5f, .95f) * size, Chance.Range(.35f, .8f));
            for (var i = 0; i < 6 + size * 5; i++)
                Emit(_smoke, at + Chance.insideUnitSphere * (size * .5f), Chance.insideUnitSphere * (size * 1.8f) + Vector3.up * (size * Chance.Range(.5f, 1.6f)), Chance.Range(.6f, 1.1f) * size, Chance.Range(1.6f, 3.4f), Clear(Color.Lerp(SmokeBlack, SmokeGrey, Chance.value * .7f), .55f));
            Sparks(at, Vector3.up, Vector3.up, Mathf.RoundToInt(12 * size), 7 * Mathf.Sqrt(size));
        }

        /// <summary>A ball of fire that cools down into dark smoke.</summary>
        void Hot(Vector3 at, Vector3 velocity, float size, float seconds) => Emit(_fire, at, velocity, size, seconds * 1.6f, new Color(.1f, .09f, .08f, .9f));

        void OnDestroyed(EnemyVehicle vehicle, bool exploded)
        {
            Explosion(vehicle.AimPoint, exploded ? 4.5f : 2.2f);
            if (exploded)
                for (var i = 0; i < 18; i++) Hot(vehicle.AimPoint + Chance.insideUnitSphere, Vector3.up * Chance.Range(4, 13f) + Chance.insideUnitSphere * 2, Chance.Range(.9f, 1.8f), Chance.Range(.5f, 1.2f));
            _fires.Add((vehicle.transform, Time.time, exploded ? 1.3f : .85f));
            GroundMarks.Burn(vehicle.transform.position, vehicle.transform.up, 4);
        }

        void Light(Vector3 at, float range, float seconds)
        {
            _flash.transform.position = at;
            _flash.range = range;
            _flash.intensity = range * 4;
            _flash.enabled = true;
            _flashLeft = seconds;
        }

        // --- every frame -------------------------------------------------------------------
        void Update()
        {
            var dt = Time.deltaTime;
            if (dt <= 0) return;
            _flashLeft -= dt;
            if (_flashLeft <= 0) _flash.enabled = false;
            else _flash.intensity *= Mathf.Exp(-dt * 9);
            Burn(dt);
            foreach (var chassis in TankChassis.All)
                if (!_trails.ContainsKey(chassis)) _trails[chassis] = new VehicleTrail(chassis);
            foreach (var (chassis, trail) in _trails)
                if (!chassis) _gone.Add(chassis);
                else trail.Tick(this, dt);
            foreach (var chassis in _gone)
            {
                _trails[chassis].Remove();
                _trails.Remove(chassis);
            }
            _gone.Clear();
        }

        /// <summary>A wreck burns for a while and smoulders for longer; then it is quiet.</summary>
        void Burn(float dt)
        {
            const float burning = 45, smouldering = 150;
            for (var i = _fires.Count - 1; i >= 0; i--)
            {
                var (at, since, size) = _fires[i];
                var age = Time.time - since;
                if (!at || age > smouldering)
                {
                    _fires.RemoveAt(i);
                    continue;
                }
                var strong = Mathf.InverseLerp(smouldering, burning, age);
                var top = at.position + Vector3.up * 1.9f;
                if (Lucky(dt * 7 * Mathf.Lerp(.35f, 1, strong)))
                    Emit(_smoke, top + Chance.insideUnitSphere * .6f, new Vector3(1.5f, 3.4f, 1.1f) + Chance.insideUnitSphere * .8f, Chance.Range(1.3f, 2.1f) * size, Chance.Range(4, 6.5f), Clear(Color.Lerp(SmokeGrey, SmokeBlack, strong), .6f * Mathf.Lerp(.4f, 1, strong)));
                if (age < burning && Lucky(dt * 16)) Hot(top + new Vector3(Chance.Range(-1f, 1), -.5f, Chance.Range(-1.4f, 1.4f)), Vector3.up * Chance.Range(1.4f, 3) + Chance.insideUnitSphere * .4f, Chance.Range(.5f, 1) * size, Chance.Range(.4f, .8f));
            }
        }

        /// <summary>True on average once in 1 / share calls.</summary>
        static bool Lucky(float share) => Chance.value < share;

        internal void Exhaust(Vector3 at, Vector3 way, float load) =>
            Emit(_smoke, at, way * 2.2f + Chance.insideUnitSphere * .3f, Chance.Range(.22f, .4f), Chance.Range(.6f, 1.3f), Clear(Color.Lerp(SmokeGrey, SmokeBlack, load), Mathf.Lerp(.1f, .34f, load)));

        internal void Dust(Vector3 at, Vector3 velocity, float strength) =>
            Emit(_dust, at, velocity + Chance.insideUnitSphere * .7f + Vector3.up * Chance.Range(.2f, 1.1f), Chance.Range(.6f, 1.2f), Chance.Range(1.2f, 3), Clear(Earth, .3f * strength));

        internal void MissileSmoke(Vector3 from, Vector3 to)
        {
            var steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / .7f), 1, 12);
            for (var i = 0; i < steps; i++) Emit(_smoke, Vector3.Lerp(from, to, (i + Chance.value) / steps), Chance.insideUnitSphere * .4f, Chance.Range(.3f, .45f), Chance.Range(1, 1.9f), Clear(Chalk, .34f));
            Emit(_glow, to, Vector3.zero, .9f, .05f, new Color(1, .7f, .4f, 1));
        }
    }

    /// <summary>Dust behind the tracks, exhaust and prints on the ground of one vehicle.</summary>
    sealed class VehicleTrail
    {
        readonly TankChassis _chassis;
        readonly Rigidbody _body;
        readonly GroundMarks.Ribbon _left, _right;
        float _dust, _exhaust, _way = 1;

        public VehicleTrail(TankChassis chassis)
        {
            _chassis = chassis;
            _body = chassis.GetComponent<Rigidbody>();
            if (chassis.HalfTrack <= 0) return;
            _left = new GroundMarks.Ribbon();
            _right = new GroundMarks.Ribbon();
        }

        internal int Printed => _left?.Count ?? 0;
        internal Vector3 NewestPrint => _left.Newest;

        public void Remove()
        {
            _left?.Remove();
            _right?.Remove();
        }

        public void Tick(Effects effects, float dt)
        {
            if (_left == null) return;
            var tank = _chassis.transform;
            var speed = Mathf.Abs(_chassis.SpeedKmh) / 3.6f;
            var tracks = Mathf.Max(Mathf.Abs(_chassis.TrackSpeed(true)), Mathf.Abs(_chassis.TrackSpeed(false)));
            var half = _chassis.HalfTrack;
            if (_chassis.GroundedWheels > 0)
            {
                if (Mathf.Abs(_chassis.SpeedKmh) > 1.5f) _way = Mathf.Sign(_chassis.SpeedKmh); // rocking on the spot does not count
                var axis = tank.forward * (_chassis.TrackLength / 2 * -_way); // the dust stays behind
                // The print grows by whole steps, under the middle of the track nobody sees them come.
                _left.Reach(tank.TransformPoint(-half, 0, 0), tank.right, half, _body);
                _right.Reach(tank.TransformPoint(half, 0, 0), tank.right, half, _body);
                _dust += dt * Mathf.Clamp(tracks - 1.5f, 0, 14) * 1.3f * PictureDetail.Particles;
                for (; _dust > 1; _dust--)
                {
                    var side = Chance.value < .5f ? -1 : 1;
                    effects.Dust(tank.TransformPoint(side * half, .25f, 0) + axis * Chance.Range(.7f, 1.1f), tank.forward * (_chassis.SpeedKmh / 3.6f * .25f), Mathf.InverseLerp(1, 11, speed + tracks * .3f));
                }
            }
            if (!_chassis.Engine.IsOn || Time.time < _exhaust) return;
            var load = Mathf.Clamp01(Mathf.Abs(_chassis.Input.Throttle) + Mathf.Abs(_chassis.Input.Steer));
            _exhaust = Time.time + Mathf.Lerp(.28f, .07f, load) / Mathf.Max(.2f, PictureDetail.Particles);
            effects.Exhaust(tank.TransformPoint(-half * .55f, 1.25f, -_chassis.TrackLength / 2 - .5f), -tank.forward + Vector3.up * .5f, load * Mathf.InverseLerp(25, 5, Mathf.Abs(_chassis.SpeedKmh)));
        }
    }
}
