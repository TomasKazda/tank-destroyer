using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace TankDestroyer.Trailer
{
    /// <summary>
    /// The shots by name. Every one has about a second to spare at both ends for the cut.
    /// The sun stands in the south, so most cameras look north.
    /// </summary>
    public static class Shots
    {
        const string Bridge = "HoldTheBridge", Site = "FindAndDestroy", Pursuit = "Pursuit";

        public static readonly Dictionary<string, Shot> All = new()
        {
            ["fire"] = new Shot { Mission = Bridge, Seconds = 4, Action = Fire },
            ["boom"] = new Shot { Mission = Bridge, Seconds = 6, Action = Boom, Check = _ => Destroyed(1) },
            ["drive"] = new Shot { Mission = Pursuit, Seconds = 7, Setup = DriveSetup, Action = Drive },
            ["roles"] = new Shot { Mission = Bridge, Seconds = 18, PlayerView = true, Setup = RolesSetup, Action = Roles, Check = _ => Destroyed(2) },
            ["armour"] = new Shot { Mission = Bridge, Seconds = 5, Action = Armour },
            ["repair"] = new Shot { Mission = Bridge, Seconds = 24, PlayerView = true, Setup = RepairSetup, Action = Repair },
            ["workshop"] = new Shot { Seconds = 9, PlayerView = true, Setup = WorkshopSetup, Action = Workshop, Check = _ => GameSession.Campaign.Garage.Data.Training[(int)CrewRole.Gunner] > 1 ? null : "the last purchase is missing" },
            ["site"] = new Shot { Mission = Site, Seconds = 7, Action = LaunchSite, Check = _ => Destroyed(1) },
            ["bridge"] = new Shot { Mission = Bridge, Seconds = 7, Setup = CrossingSetup, Action = Crossing },
            ["pursuit"] = new Shot { Mission = Pursuit, Seconds = 7, Setup = ChaseSetup, Action = Chase },
            ["end"] = new Shot { Mission = Bridge, Seconds = 8, Action = End }
        };

        static string Destroyed(int wanted)
        {
            var out_ = Object.FindObjectsByType<EnemyVehicle>().Count(e => !e.Alive);
            return out_ >= wanted ? null : $"destroyed {out_} of {wanted}";
        }

        // --- without the controls on the screen --------------------------------------------

        static IEnumerator Fire(Film film)
        {
            film.TakeOver();
            Film.Put(film.Tank, 60, -190, 90);
            film.FieldOfView = 38;
            while (true)
            {
                var tank = film.Tank.transform;
                film.Turret.Input = new GunInput { AimPoint = new Vector3(600, 14, -190), FireCannon = film.Now > 1.6f && film.Now < 1.8f };
                film.Look(tank.position + new Vector3(Mathf.Lerp(8, 9, film.Now / 4), 1.5f, -8.5f), tank.position + new Vector3(3.2f, 2, 0));
                yield return null;
            }
        }

        static IEnumerator Boom(Film film)
        {
            film.TakeOver();
            Film.Put(film.Tank, -160, -110, 90);
            var enemy = Film.Enemy("EnemyTank", 20, -92, 100);
            var way = new List<Vector3> { new(120, 0, -104), new(230, 0, -150) };
            film.FieldOfView = 36;
            while (true)
            {
                if (enemy.Alive) Film.Drive(enemy.GetComponent<TankChassis>(), way, .7f);
                Film.Aim(film.Turret, enemy.AimPoint, enemy.Alive ? enemy.Velocity : Vector3.zero, film.Now > 2.4f && enemy.Alive);
                film.Look(new Vector3(56, 2.2f, -110), enemy.transform.position + Vector3.up * 2);
                yield return null;
            }
        }

        static readonly List<Vector3> Road = new();

        static IEnumerator DriveSetup(Film film)
        {
            film.TakeOver();
            Road.Clear();
            Film.Put(film.Tank, 124, -106, 112);
            Road.AddRange(new Vector3[] { new(230, 0, -150), new(410, 0, -170) });
            for (var until = Time.time + 5; Time.time < until;)
            {
                Film.Drive(film.Tank, Road);
                BesideTheRoad(film);
                yield return null;
            }
        }

        static void BesideTheRoad(Film film)
        {
            var tank = film.Tank.transform;
            film.FieldOfView = 42;
            film.Look(tank.position + new Vector3(Mathf.Lerp(13, 5, film.Now / 7), 1.3f, -9), tank.position + new Vector3(.5f, 1.5f, 0));
        }

        static IEnumerator Drive(Film film)
        {
            while (true)
            {
                Film.Drive(film.Tank, Road);
                BesideTheRoad(film);
                yield return null;
            }
        }

        static IEnumerator Armour(Film film)
        {
            film.TakeOver();
            Film.Put(film.Tank, 60, -190, 90);
            var enemy = Film.Enemy("EnemyTank", 190, -196, -90);
            var gun = enemy.GetComponent<TankTurret>();
            gun.PenetrationFactor = .25f; // the front holds
            gun.DelayFactor = .15f;
            film.FieldOfView = 40;
            while (true)
            {
                var tank = film.Tank.transform;
                film.Turret.Input = new GunInput { AimPoint = enemy.AimPoint };
                Film.Aim(gun, tank.TransformPoint(film.Now < 2 ? new Vector3(-.6f, 1.25f, 3) : new Vector3(.5f, 2, 1)), Vector3.zero, film.Now > 1.2f && film.Now < 3.4f);
                film.Look(tank.position + new Vector3(8, 1.8f, -5), tank.position + new Vector3(2.4f, 1.6f, 0));
                yield return null;
            }
        }

        static IEnumerator LaunchSite(Film film)
        {
            film.TakeOver();
            Film.Put(film.Tank, 160, -270, 60);
            var site = Film.Enemy("EnemyLauncher", 330, -80, -140);
            site.Health.StructureStrength = .05f; // one hit is enough for the trailer
            var gun = site.GetComponent<TankTurret>();
            film.FieldOfView = 40;
            while (true)
            {
                if (site.Alive) gun.Input = new GunInput { AimPoint = film.Tank.transform.position + Vector3.up * 9, FireCannon = film.Now > 1.5f && film.Now < 1.8f };
                Film.Aim(film.Turret, site.AimPoint, Vector3.zero, film.Now > 3.8f && site.Alive);
                film.Look(site.transform.position + new Vector3(-6, 1.8f, -8), site.transform.position + new Vector3(-1, 1.8f, 0));
                yield return null;
            }
        }

        static readonly List<(EnemyVehicle vehicle, List<Vector3> way)> Column = new();

        static void MoveColumn(float throttle)
        {
            foreach (var (vehicle, way) in Column) Film.Drive(vehicle.GetComponent<TankChassis>(), way, throttle);
        }

        static IEnumerator CrossingSetup(Film film)
        {
            film.TakeOver();
            Column.Clear();
            foreach (var (name, z) in new[] { ("EnemyMainTank", 112f), ("EnemyTank", 131f), ("EnemyScout", 148f) })
                Column.Add((Film.Enemy(name, 40, z, 180), new List<Vector3> { new(40, 0, 30), new(48, 0, -76) }));
            OnTheBank(film);
            for (var until = Time.time + 2; Time.time < until;)
            {
                MoveColumn(.7f);
                yield return null;
            }
        }

        static void OnTheBank(Film film)
        {
            film.FieldOfView = 30;
            film.Look(new Vector3(Mathf.Lerp(47, 45.5f, film.Now / 7), 1, 38), new Vector3(40, 3, 95));
        }

        static IEnumerator Crossing(Film film)
        {
            while (true)
            {
                MoveColumn(.7f);
                OnTheBank(film);
                yield return null;
            }
        }

        static IEnumerator ChaseSetup(Film film)
        {
            film.TakeOver();
            Column.Clear();
            Column.Add((Film.Enemy("EnemyCommand", 158, -120, 112), new List<Vector3> { new(230, 0, -150), new(410, 0, -170) }));
            Film.Put(film.Tank, 126, -107, 112);
            Road.Clear();
            Road.AddRange(new Vector3[] { new(230, 0, -150), new(410, 0, -170) });
            for (var until = Time.time + 4; Time.time < until;)
            {
                MoveColumn(.75f);
                Film.Drive(film.Tank, Road);
                BehindThePrey(film);
                yield return null;
            }
        }

        static void BehindThePrey(Film film)
        {
            var prey = Column[0].vehicle.transform;
            film.FieldOfView = 40;
            film.Look(prey.position + prey.forward * 10 + Vector3.up * 2 + Vector3.back * 6, Vector3.Lerp(prey.position, film.Tank.transform.position, .35f) + Vector3.up * 1.6f);
        }

        static IEnumerator Chase(Film film)
        {
            var prey = Column[0].vehicle;
            while (true)
            {
                MoveColumn(.75f);
                Film.Drive(film.Tank, Road);
                // Just past it: the chase goes on.
                Film.Aim(film.Turret, prey.AimPoint + new Vector3(-2, 0, 7), prey.Velocity, film.Now > 2.5f && film.Now < 2.8f);
                BehindThePrey(film);
                yield return null;
            }
        }

        static IEnumerator End(Film film)
        {
            film.TakeOver();
            Film.Put(film.Tank, 60, -190, 90);
            film.FieldOfView = 45;
            while (true)
            {
                var tank = film.Tank.transform;
                film.Turret.Input = new GunInput { AimPoint = tank.position + Quaternion.Euler(0, 95 + film.Now * 4, 0) * Vector3.forward * 500 + Vector3.up * 45 };
                film.Look(tank.position + new Vector3(9 - film.Now * .15f, 1.1f, -11), tank.position + new Vector3(1, 4.4f, 0)); // room for the title above
                yield return null;
            }
        }

        // --- what the player sees ------------------------------------------------------------

        static EnemyVehicle _first, _second;

        static IEnumerator RolesSetup(Film film)
        {
            film.TakeOver(true);
            Film.Put(film.Tank, 60, -190, 0);
            film.Station.Train(new[] { 3, 3, 3 });
            film.Turret.SelectAmmo(AmmoType.Heat); // what the crew would choose too, so nobody has to change it
            _first = Film.Enemy("EnemyTank", 52, -38, 215, true);
            _second = Film.Enemy("EnemyMainTank", 16, -52, 150, true);
            while (film.Turret.ReloadRemaining > 0) yield return null;
        }

        static IEnumerator Turn(Film film, Vector3 to, float seconds)
        {
            var from = film.Rig.SightDirection;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                film.Rig.LookAt(film.Rig.SightOrigin + Vector3.Slerp(from, (to - film.Rig.SightOrigin).normalized, Mathf.SmoothStep(0, 1, t / seconds)) * 100);
                yield return null;
            }
        }

        static IEnumerator Steps(params IEnumerator[] steps)
        {
            foreach (var step in steps)
                while (step.MoveNext())
                    yield return null;
        }

        static IEnumerator Until(Film film, float moment)
        {
            while (film.Now < moment) yield return null;
        }

        static IEnumerator Do(System.Action action)
        {
            action();
            yield return null;
        }

        /// <summary>The target is marked directly, a click on the map would depend on where the real mouse lies.</summary>
        static IEnumerator Roles(Film film)
        {
            var middle = new Vector2(960, 540);
            return Steps(
                Do(() => Film.Hold(Key.W)), Until(film, 2), Do(() => Film.Hold(Key.W, Key.D)), Until(film, 2.8f), Do(() => Film.Hold(Key.W)), Until(film, 4.6f),
                Do(() => Film.Hold(Key.Space)), Until(film, 5),
                Film.Tap(Key.Digit2), Later(() => Turn(film, _first.AimPoint, 1)), Film.Scroll(1), Until(film, 6.6f), Film.Scroll(1),
                Later(() => Turn(film, _first.AimPoint, .8f)), Until(film, 8), Film.Click(MouseButton.Left, middle), Until(film, 10.2f),
                Film.Tap(Key.Digit3), Until(film, 12),
                Do(() => film.Station.Marks.Toggle(_second.Id)), Until(film, 13),
                Film.Tap(Key.Tab), Later(() => Turn(film, _second.AimPoint, .5f)), Film.Scroll(1), Film.Scroll(1));
        }

        /// <summary>Asks where things are only when its turn comes.</summary>
        static IEnumerator Later(System.Func<IEnumerator> step)
        {
            var inner = step();
            while (inner.MoveNext()) yield return null;
        }

        static IEnumerator RepairSetup(Film film)
        {
            film.TakeOver(true);
            Film.Put(film.Tank, 60, -190, 20);
            _first = Film.Enemy("EnemyTank", 40, -60, 170);
            yield return Film.Wait(1);
        }

        static IEnumerator Repair(Film film)
        {
            var gun = _first.GetComponent<TankTurret>();
            gun.DelayFactor = 0;
            gun.PenetrationFactor = .25f; // the front holds, the track does not
            var asked = false;
            while (true)
            {
                var track = film.Tank.transform.TransformPoint(1.6f, .5f, 3);
                Film.Aim(gun, track, film.Tank.GetComponent<Rigidbody>().linearVelocity, film.Now > 1.5f && !asked && film.Health.Parts.Works(VehiclePart.RightTrack));
                if (asked) Film.Hold(film.Health.Parts.Works(VehiclePart.RightTrack) ? new[] { Key.W } : System.Array.Empty<Key>());
                else if (film.Now > 4)
                {
                    asked = true;
                    film.Station.GetComponent<TankCrew>().StartRepair();
                }
                else Film.Hold(film.Health.Parts.Works(VehiclePart.RightTrack) ? new[] { Key.W } : System.Array.Empty<Key>());
                yield return null;
            }
        }

        static IEnumerator WorkshopSetup(Film film)
        {
            GameSession.Campaign.FinishLesson("trailer", 9000);
            Object.FindAnyObjectByType<BaseScreens>().Show(BaseScreens.Page.Workshop);
            yield return Film.Wait(1);
        }

        static IEnumerator Workshop(Film film)
        {
            foreach (var (moment, button) in new[] { (1.2f, "Do"), (2.2f, "Tab_Vehicle"), (3.2f, "Do"), (4.2f, "Tab_AddOns"), (5.2f, "Do"), (6.2f, "Tab_Crew"), (7.2f, "Do") })
            {
                while (film.Now < moment) yield return null;
                System.Threading.Thread.Sleep(500); // the screens ignore double clicks by the real clock, the recording runs faster
                var found = Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name == button);
                if (!found) throw new System.InvalidOperationException($"no button {button}");
                if (found.interactable) found.onClick.Invoke();
            }
        }
    }
}
