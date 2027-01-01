using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>Plays the lessons with simulated keys and mouse, the way the hints ask for it.</summary>
    public class LessonTests : InputTest
    {
        LessonDirector _lesson; VehicleHealth _health; TankCrew _crew; Hud _hud; CameraRig _rig; readonly List<string> _said = new();
        LessonProgress Progress => _lesson.Progress; string Now => Progress.Current?.Key; Vector3 At => Tank.transform.position;

        IEnumerator Open(LessonKind kind, VehicleCondition wreck = null, System.Action<CampaignState> with = null)
        {
            GameSession.Reset(); GameSession.NewGame(AssetDatabase.LoadAssetAtPath<EconomyRules>("Assets/Game/Data/EconomyRules.asset"), new[] { 30, 8, 8, 1500, 0 }, AssetDatabase.LoadAssetAtPath<GarageRules>("Assets/Game/Data/GarageRules.asset"), AssetDatabase.LoadAssetAtPath<CombatRules>("Assets/Game/Data/CombatRules.asset"));
            if (wreck != null) { var m = ScriptableObject.CreateInstance<MissionDefinition>(); m.TextKey = "mission.x"; GameSession.Campaign.Begin(m); GameSession.Campaign.Finish(new MissionResult { End = MissionEnd.NoWeapon }, wreck); } with?.Invoke(GameSession.Campaign);
            typeof(GameSession).GetProperty("Lesson").SetValue(null, AssetDatabase.LoadAssetAtPath<LessonDefinition>($"Assets/Game/Data/Lessons/{kind}.asset")); yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single)); Time.timeScale = 20;
            _lesson = Object.FindAnyObjectByType<LessonDirector>(); Station = Object.FindAnyObjectByType<CrewStation>(); Tank = Station.GetComponent<TankChassis>(); Turret = Station.GetComponent<TankTurret>(); Gunner = Station.GetComponent<AutoGunner>(); _health = Station.GetComponent<VehicleHealth>(); _crew = Station.GetComponent<TankCrew>(); _hud = Station.GetComponent<Hud>(); _rig = Station.GetComponent<CameraRig>(); _said.Clear(); Station.Announced += _said.Add; yield return Seconds(.5f); yield return Frame(); Assert.IsNotNull(_lesson.Lesson, "the lesson runs");
        }
        [TearDown] public override void TearDown() { GameSession.Reset(); base.TearDown(); var last = SceneManager.GetActiveScene(); if (!last.path.StartsWith("Assets/Game/Scenes")) return; SceneManager.CreateScene("Empty" + Time.frameCount); SceneManager.UnloadSceneAsync(last); }

        /// <summary>The next step has come up; the game slows down for it and a key wakes it again.</summary>
        IEnumerator Next(string step, float seconds = 60) { yield return Until(() => Now == step, seconds, $"step {step}, still at {Now} at {At}"); Awake(); }
        void Awake() { typeof(LessonDirector).GetMethod("NormalSpeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_lesson, null); Time.timeScale = 20; }

        /// <summary>Drives there with W, A and D only.</summary>
        IEnumerator DriveTo(Vector3 goal, float within, System.Func<bool> until = null, float seconds = 150)
        {
            for (var t = 0f; t < seconds && Flat(At, goal) > within && !(until?.Invoke() ?? false); t += .1f)
            {
                if (!_health.Parts.CanDrive && !_crew.Repair.Requested) yield return Tap(Keys.rKey); // hit on the way
                var off = Vector3.SignedAngle(Vector3.ProjectOnPlane(Tank.transform.forward, Vector3.up), Vector3.ProjectOnPlane(goal - At, Vector3.up), Vector3.up); Set(Keys.wKey, Mathf.Abs(off) < 30); Set(Keys.dKey, off > 4); Set(Keys.aKey, off < -4); yield return Seconds(.1f);
            }
            foreach (var key in new[] { Keys.wKey, Keys.aKey, Keys.dKey }) Set(key, false); Assert.IsTrue(Flat(At, goal) <= within || (until?.Invoke() ?? false), $"did not get to {goal}, stands at {At}, step {Now}");
        }
        void Set(ButtonControl key, bool down) { if (key.isPressed == down) return; if (down) Devices.Press(key); else Devices.Release(key); }

        IEnumerator ShootAt(System.Func<Vector3> place, System.Func<bool> until, float seconds = 90, bool machineGun = false)
        {
            for (var t = 0f; t < seconds && !until(); t += .2f) { _rig.LookAt(place()); var ready = Turret.AimErrorDeg < .25f && Turret.ReloadRemaining <= 0; if (machineGun) Set(Keys.spaceKey, Turret.AimErrorDeg < .6f); else if (ready) yield return Tap(Mouse.leftButton); yield return Seconds(.2f); } Set(Keys.spaceKey, false); Assert.IsTrue(until(), $"step {Now}, error {Turret.AimErrorDeg}, said {string.Join("; ", _said)}");
        }
        EnemyVehicle Target => _lesson.GetComponentsInChildren<EnemyVehicle>().Last(e => e.Alive);
        Vector3[] Places => _lesson.Lesson.Places;

        IEnumerator FinishedAndPaid(int money = 100) { yield return Until(() => _lesson.Ended, 60, $"end, still at {Now}"); Assert.AreEqual(money, GameSession.Campaign.Money); yield return Frame(); StringAssert.Contains("je dokončená", _hud.EndText); }

        [UnityTest] public IEnumerator Drive_lesson_from_start_to_end()
        {
            yield return Open(LessonKind.Drive); Assert.AreEqual("1", Now); StringAssert.Contains("Nastartuj motor", _hud.Hint.Text); StringAssert.Contains("X", _hud.Hint.Text); StringAssert.Contains("Krok 1 ze 7", _hud.Objective.Text); yield return Tap(Keys.xKey); yield return Next("2"); yield return DriveTo(Places[0], 8); yield return Next("3"); yield return DriveTo(Places[1], 6); yield return Hold(Keys.spaceKey); yield return Next("4"); yield return LetGo(Keys.spaceKey);
            yield return Tap(Keys.eKey); yield return DriveTo(Places[2], 9, () => Now == "5"); yield return Next("5"); yield return Tap(Keys.qKey); yield return Tap(Keys.qKey); Assert.AreEqual(DriveMode.Quiet, Tank.Engine.Mode); yield return DriveTo(Places[4], 9, () => Now == "6"); CollectionAssert.DoesNotContain(_said, "Hlídka tě vidí, přepni motor na Tichý chod"); yield return Next("6");
            yield return Tap(Keys.eKey); yield return Hold(Keys.wKey); yield return Until(() => Tank.SpeedKmh > 12, 20, "speed"); yield return Tap(Keys.digit3Key); yield return LetGo(Keys.wKey); yield return Next("7", 20); yield return Tap(Keys.digit1Key); yield return DriveTo(Places[5], 10, () => _lesson.Ended); yield return FinishedAndPaid();
        }

        [UnityTest] public IEnumerator Letting_the_throttle_go_first_is_explained_and_does_not_count()
        {
            yield return Open(LessonKind.Drive); Tank.Engine.Toggle(); yield return Jump("6"); yield return Hold(Keys.wKey); yield return Until(() => Tank.SpeedKmh > 35, 20, "speed"); yield return LetGo(Keys.wKey); yield return Tap(Keys.digit3Key); yield return Seconds(8); Assert.AreEqual("6", Now, "rolling to a stop is not driving on"); Assert.IsTrue(_said.Any(s => s.Contains("drž W a přitom stiskni 3")), string.Join("; ", _said));
            yield return Tap(Keys.digit1Key); yield return Hold(Keys.wKey); yield return Seconds(3); yield return Tap(Keys.digit3Key); yield return LetGo(Keys.wKey); yield return Next("7", 10);
        }

        [UnityTest] public IEnumerator Reminder_names_the_key_and_frames_the_hint()
        { yield return Open(LessonKind.Drive); yield return Frame(); Assert.IsNull(_hud.Hint.Framed, "nothing else to look at than the hint"); yield return Seconds(26); yield return Frame(); Assert.IsTrue(_said.Any(s => s.StartsWith("Nastartuj motor") && s.Contains("X")), string.Join("; ", _said)); Assert.AreSame(_hud.Hint.Panel, _hud.Hint.Framed); }

        [UnityTest] public IEnumerator Fast_tank_is_seen_by_the_lookout_and_the_step_can_still_be_done()
        {
            yield return Open(LessonKind.Drive); Tank.Engine.Toggle(); yield return Jump("5"); Assert.AreEqual(DriveMode.Normal, Tank.Engine.Mode); yield return Put(Places[4] + new Vector3(-45, 0, -15), 70); Tank.Engine.ShiftMode(1); yield return DriveTo(Places[4], 8); CollectionAssert.Contains(_said, "Hlídka tě vidí, přepni motor na Tichý chod"); Assert.AreEqual("5", Now); yield return Tap(Keys.qKey); yield return Tap(Keys.qKey); yield return DriveTo(Places[4], 8, () => Now == "6"); /* it may have rolled through meanwhile */ yield return Next("6", 5);
        }

        /// <summary>Straight to a step, its own preparation included.</summary>
        IEnumerator Jump(string step) { Time.timeScale = 20; while (Now != step) { typeof(LessonProgress).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Progress, new object[] { Progress.Index + 1 }); } yield return Seconds(.3f); Awake(); }
        IEnumerator Put(Vector3 place, float yaw) { MissionDirector.PutPlayer(_health, place, yaw); Tank.GetComponent<Rigidbody>().linearVelocity = Vector3.zero; yield return Seconds(1); }

        /// <summary>A crew without training has at most 2x: the target must not hide in front of the dark wood or behind anything.</summary>
        [UnityTest] public IEnumerator Distant_target_stands_in_the_open_and_the_hint_leads_to_the_strongest_zoom()
        {
            yield return Open(LessonKind.Shoot); var place = Places[1]; var eye = Tank.GetComponent<TankSockets>().Gun.position; Assert.That(Flat(place, At), Is.InRange(400f, 450f)); Assert.IsTrue(Physics.Raycast(place + Vector3.up * 60, Vector3.down, out var ground, 100)); Assert.IsFalse(Ballistics.LandBetween(eye, ground.point + Vector3.up, Tank.transform));
            Assert.IsEmpty(Object.FindObjectsByType<Terrain>().SelectMany(t => t.terrainData.treeInstances.Select(i => Vector3.Scale(i.position, t.terrainData.size) + t.transform.position)).Where(p => Flat(p, place) < 40), "trees around it");
            foreach (var key in new[] { "lesson.shoot.2.keys", "lesson.scout.3.keys" }) StringAssert.StartsWith("kolečko ", Languages.Czech.Get(key)); StringAssert.Contains("kolečkem", Languages.Czech.Get("lesson.shoot.2.text"));
        }

        [UnityTest] public IEnumerator Shoot_lesson_from_start_to_end()
        {
            yield return Open(LessonKind.Shoot); Tank.Engine.Toggle(); yield return Tap(Keys.digit2Key); foreach (var step in new[] { "1", "2", "3" }) { yield return Next(step); yield return ShootAt(() => Target.AimPoint, () => Now != step || Progress.Praises); }
            StringAssert.IsMatch("bez průrazu|odraz", string.Join(" ", _hud.HitText).ToLower(), "a rare shell bounces off the front"); yield return Next("4"); yield return Seconds(4); yield return ShootAt(() => Target.AimPoint, () => Now != "4" || Progress.Praises); yield return Next("5"); yield return Tap(Keys.eKey); yield return Tap(Keys.eKey); Assert.AreEqual(AmmoType.HighExplosive, Turret.Ammo.Loaded); var before = Turret.Ammo.Count(AmmoType.HighExplosive);
            yield return ShootAt(() => Target.AimPoint + Vector3.down * .6f, () => Now != "5" || Progress.Praises); Assert.AreEqual(2, before - Turret.Ammo.Count(AmmoType.HighExplosive)); yield return Next("6"); yield return ShootAt(() => Target.AimPoint, () => Now != "6" || Progress.Praises, machineGun: true); yield return Next("7"); yield return Tap(Keys.qKey); yield return Tap(Keys.qKey); Assert.AreEqual(AmmoType.ArmorPiercing, Turret.Ammo.Loaded);
            yield return Seconds(4); Assert.Greater(Target.Velocity.magnitude, 1, "it drives"); yield return ShootAt(() => Target.AimPoint + Target.Velocity * (Vector3.Distance(At, Target.AimPoint) / 900 + .15f), () => _lesson.Ended || Progress.Praises, 200); yield return FinishedAndPaid();
        }

        [UnityTest] public IEnumerator Scout_lesson_from_start_to_end()
        {
            yield return Open(LessonKind.Scout); Assert.IsTrue(Tank.Engine.IsOn); yield return Tap(Keys.digit3Key); yield return Frame(); var map = Station.GetComponent<MapView>(); Devices.Set(Mouse.position, map.WorldToScreen(Places[0])); yield return Tap(Mouse.leftButton); Assert.AreEqual(1, Station.Orders.Route.Count, "the goal is on the map in reach of a click"); yield return Next("2"); yield return Tap(Keys.tabKey); yield return Next("3"); yield return Until(() => Station.Orders.Kind == DriveOrderKind.None, 90, "at the bank");
            var site = Target; for (var i = 0; i < 40 && Now == "3" && !Progress.Praises; i++) { _rig.LookAt(site.AimPoint); yield return Seconds(.1f); } yield return Next("4"); _rig.LookAt(site.AimPoint); yield return Seconds(.1f); yield return Tap(Mouse.leftButton); yield return Next("5"); Assert.AreEqual(CrewUse.No, Turret.Ammo.Permission(AmmoType.HighExplosive)); CollectionAssert.AreEqual(new[] { "Common/CrewPanel", "Common/PanelDown", "Common/PanelLeft" }, KeyNames.In(Station.Texts.Raw("lesson.scout.5.keys")).ToArray(), "the keys that really do it"); yield return Tap(Keys.cKey); yield return Frame(); yield return Tap(Keys.downArrowKey); yield return Tap(Keys.downArrowKey); yield return Tap(Keys.leftArrowKey); Assert.AreEqual(CrewUse.MarkedOnly, Turret.Ammo.Permission(AmmoType.HighExplosive));
            yield return Until(() => Now == "6" || _lesson.Ended, 10, "step 6"); Awake(); yield return Until(() => !site.Alive, 120, "the crew destroys it"); yield return FinishedAndPaid();
        }

        [UnityTest] public IEnumerator Under_fire_lesson_from_start_to_end()
        {
            yield return Open(LessonKind.UnderFire); SetMode(FireMode.HoldFire); /* the crew could win before the player gets to shoot */ var enemy = Target; Assert.AreEqual("1", Now); yield return Until(() => enemy.SeesPlayer, 10, "the enemy sees the player"); Assert.Greater(Vector3.Angle(Tank.transform.forward, enemy.transform.position - At), 60); yield return Hold(Keys.dKey); yield return Next("2", 20); /* it breaks a track, no turning any further */ yield return LetGo(Keys.dKey);
            Assert.IsFalse(_health.Parts.Works(VehiclePart.LeftTrack)); yield return Tap(Keys.rKey); yield return Next("3", 30); Assert.IsTrue(_health.Parts.Works(VehiclePart.LeftTrack)); yield return DriveTo(Places[1], 5, () => Now == "4"); yield return Next("4"); yield return Tap(Keys.digit2Key); yield return ShootAt(() => enemy.transform.position + Vector3.up * 1.9f, () => !enemy.Alive, 200); yield return FinishedAndPaid(); CollectionAssert.DoesNotContain(_said, "Instruktor opravil tank, pokračuj");
        }

        [UnityTest] public IEnumerator Enemy_of_the_last_step_can_be_left_to_the_crew()
        { yield return Open(LessonKind.UnderFire); var enemy = Target; yield return Jump("4"); yield return Put(Places[1], 84); yield return Tap(Keys.digit3Key); yield return Until(() => Station.GetComponent<AutoNavigator>().IsSpotted(enemy.Id), 20, "spotted"); Station.Marks.Toggle(enemy.Id); yield return Until(() => !enemy.Alive, 240, "the crew wins"); yield return FinishedAndPaid(); }

        [Test] public void Weak_shells_lie_between_side_and_front([Values] ArmorMaterial material, [Values(1, 2, 3)] int side, [Values(1, 3)] int front, [Values(false, true)] bool blocks)
        {
            var rules = AssetDatabase.LoadAssetAtPath<CombatRules>("Assets/Game/Data/CombatRules.asset"); var build = new VehicleBuild { Material = material }; build.Thickness[(int)ArmorZone.HullLeft] = build.Thickness[(int)ArmorZone.HullRight] = side; build.Thickness[(int)ArmorZone.HullFront] = front; build.Era[(int)ArmorZone.HullLeft] = blocks; var mm = UnderFireLesson.WeakShellMm(build, rules);
            HitOutcome At(ArmorZone zone) => new ArmorState(build, rules).Hit(new Shot { Ammo = AmmoType.ArmorPiercing, PenetrationMm = mm, Distance = 250 }, new ZoneHit { Zone = zone }).Outcome; Assert.AreEqual(HitOutcome.Penetrated, At(ArmorZone.HullLeft)); Assert.AreEqual(HitOutcome.Stopped, At(ArmorZone.HullFront)); Assert.AreEqual(HitOutcome.Stopped, At(ArmorZone.TurretFront));
        }

        [UnityTest] public IEnumerator Enemy_without_a_gun_counts_as_beaten()
        { yield return Open(LessonKind.UnderFire); yield return Jump("4"); Target.Health.Parts.Damage(VehiclePart.Cannon, 2); yield return FinishedAndPaid(); }

        [UnityTest] public IEnumerator Lost_enemy_is_marked_and_never_runs_out_of_shells()
        { yield return Open(LessonKind.UnderFire); var enemy = Target; yield return Jump("4"); yield return Put(new Vector3(-540, 0, -300), 90); yield return Seconds(25); Assert.IsNotNull(_lesson.Goal); Assert.Less(Flat(_lesson.Goal.Value, enemy.transform.position), 5); var gun = enemy.GetComponent<TankTurret>(); while (gun.Ammo.Count(AmmoType.ArmorPiercing) > 0) gun.Ammo.TryUse(AmmoType.ArmorPiercing); yield return Seconds(.2f); Assert.Greater(gun.Ammo.Count(AmmoType.ArmorPiercing), 0); }

        [UnityTest] public IEnumerator Repair_is_taught_even_when_the_cannon_was_already_out()
        { yield return Open(LessonKind.UnderFire); _health.Kits = 1; _health.Parts.Damage(VehiclePart.Cannon, 2); yield return Jump("2"); yield return Seconds(1); Assert.AreEqual("2", Now); Assert.IsFalse(_health.Parts.Works(VehiclePart.LeftTrack)); Assert.IsTrue(_health.Parts.CannonWorks); }

        [UnityTest] public IEnumerator Destroyed_lookout_is_silent()
        { yield return Open(LessonKind.Drive); yield return Jump("5"); var lookout = Target; lookout.Health.Parts.Damage(VehiclePart.Cannon, 2); lookout.Health.Parts.Damage(VehiclePart.Engine, 2); yield return Seconds(.2f); Assert.IsFalse(lookout.Alive); _said.Clear(); yield return Put(Places[4], 80); yield return Seconds(9); CollectionAssert.DoesNotContain(_said, "Hlídka tě vidí, přepni motor na Tichý chod"); }

        [UnityTest] public IEnumerator Panels_take_the_click_on_the_map_and_stay_under_the_help()
        { yield return Open(LessonKind.Scout); yield return Tap(Keys.digit3Key); yield return Frame(); var panel = _hud.Hint.Panel; Devices.Set(Mouse.position, (Vector2)panel.TransformPoint(panel.rect.center)); yield return Tap(Mouse.leftButton); Assert.AreEqual(0, Station.Orders.Route.Count); yield return Tap(Keys.f1Key); yield return Frame(); Assert.IsFalse(_hud.Hint.IsShown, "the help has the left side on the map"); yield return Tap(Keys.f1Key); yield return Frame(); Assert.IsTrue(_hud.Hint.IsShown); Station.SwitchTo(CrewRole.Driver); yield return Tap(Keys.f1Key); yield return Frame(); Assert.IsTrue(_hud.Hint.IsShown, "elsewhere they are side by side"); }

        [UnityTest] public IEnumerator Helpless_tank_is_mended_and_the_step_goes_on()
        {
            yield return Open(LessonKind.UnderFire); yield return Jump("4"); _health.Parts.Damage(VehiclePart.Engine, 2); _health.Parts.Damage(VehiclePart.Cannon, 2); yield return Seconds(.2f); Assert.IsTrue(_health.Parts.CanDrive); Assert.IsTrue(_health.Parts.CannonWorks); CollectionAssert.Contains(_said, "Instruktor opravil tank, pokračuj"); Assert.AreEqual("4", Now); Assert.AreEqual(2, _health.Kits);
            _health.Kits = 0; _health.Parts.Damage(VehiclePart.Engine, 2); yield return Seconds(.2f); Assert.IsTrue(_health.Parts.CanDrive, "without kits too"); typeof(TankCrew).GetProperty("Abandoned").SetValue(_crew, true); yield return Seconds(.2f); Assert.IsFalse(_crew.Abandoned); Assert.IsTrue(Tank.Engine.IsOn);
        }

        [UnityTest] public IEnumerator Empty_magazine_is_refilled()
        { yield return Open(LessonKind.Shoot); while (Turret.Ammo.Count(AmmoType.HighExplosive) > 0) Turret.Ammo.TryUse(AmmoType.HighExplosive); yield return Seconds(.2f); Assert.AreEqual(8, Turret.Ammo.Count(AmmoType.HighExplosive)); CollectionAssert.Contains(_said, "Instruktor doplnil munici"); }

        [UnityTest] public IEnumerator Damaged_tank_borrows_a_mended_one_and_keeps_its_damage()
        {
            var wreck = VehicleCondition.Fresh(new[] { 30, 1, 0, 1500, 0 }); wreck.Parts[0] = PartStatus.Disabled; yield return Open(LessonKind.Drive, wreck); Assert.IsTrue(_health.Parts.CanDrive); Assert.AreEqual(8, Turret.Ammo.Count(AmmoType.Heat)); yield return Jump("7"); yield return Put(Places[5], 0); yield return FinishedAndPaid(); Assert.AreEqual(PartStatus.Disabled, GameSession.Campaign.Tank.Parts[0]); Assert.AreEqual(1, GameSession.Campaign.Tank.Ammo[1]); Assert.IsFalse(GameSession.Campaign.CanStart);
        }

        [UnityTest] public IEnumerator Hint_slows_the_game_until_a_key_or_four_seconds()
        {
            yield return Open(LessonKind.Drive); Awake(); Time.timeScale = 1; yield return Ready(1); Tank.Engine.Toggle(); for (var i = 0; i < 600 && Now != "2"; i++) yield return null; yield return null; Assert.AreEqual(.3f, Time.timeScale, .01f); yield return Ready(.6f); Assert.AreEqual(.3f, Time.timeScale, .01f); yield return Tap(Keys.wKey); yield return null; Assert.AreEqual(1, Time.timeScale, .01f);
            typeof(LessonDirector).GetMethod("SlowDown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_lesson, null); Assert.AreEqual(.3f, Time.timeScale, .01f); yield return Tap(Keys.escapeKey); var pause = Station.GetComponent<PauseController>(); Assert.IsTrue(pause.IsPaused); Assert.AreEqual(0, Time.timeScale); yield return Ready(.5f); Assert.IsFalse(_hud.Hint.IsShown, "the pause covers it"); yield return Tap(Keys.escapeKey); yield return Ready(5); Assert.AreEqual(1, Time.timeScale, .01f);
        }
        static IEnumerator Ready(float seconds) { for (var until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) yield return null; }

        static readonly (CrewRole, bool)[] Seats = { (CrewRole.Driver, false), (CrewRole.Gunner, false), (CrewRole.Navigator, false), (CrewRole.Navigator, true) };
        /// <summary>Slowly: a hundred times faster the enemy of the last lesson wins while the seats are looked at.</summary>
        IEnumerator Sit(CrewRole role, bool periscope) { Time.timeScale = 1; Station.SwitchTo(role); if (role == CrewRole.Navigator && Station.OnPeriscope != periscope) Station.ToggleNavigatorView(); yield return Frame(); yield return Frame(); }

        [UnityTest] public IEnumerator Frame_is_never_lost()
        {
            var framed = 0;
            foreach (var kind in new[] { LessonKind.Drive, LessonKind.Shoot, LessonKind.Scout, LessonKind.UnderFire })
            {
                yield return Open(kind);
                while (true)
                {
                    foreach (var (role, periscope) in Seats)
                    {
                        yield return Sit(role, periscope); if (Progress.Praises || Progress.Reminders > 0 || Progress.Current.Spot == HintSpot.None) continue; framed++; Assert.IsNotNull(_hud.Hint.Framed, $"{kind} {Now} {role}"); Assert.IsTrue(_hud.Hint.Framed.gameObject.activeInHierarchy, $"{kind} {Now} {role} {periscope}: {_hud.Hint.Framed.name}");
                        if (kind == LessonKind.Drive && (Now == "4" || Now == "5")) Assert.AreEqual(role == CrewRole.Driver ? _hud.Gauges.Panel : _hud.Seats.Panel, _hud.Hint.Framed); if (Progress.Current.Spot == HintSpot.Ammo) Assert.AreEqual(role == CrewRole.Gunner ? _hud.Ammo.Panel : Station.OnMap ? _hud.Table.Ammo.Panel : _hud.Seats.Panel, _hud.Hint.Framed);
                    }
                    if (Progress.Index == Progress.Count - 1) break; yield return Jump((Progress.Index + 2).ToString());
                }
            }
            Assert.Greater(framed, 30);
        }

        [UnityTest] public IEnumerator Panel_leaves_the_middle_and_the_tank_picture_free([Values(Language.Czech, Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            Speak(language); var problems = new System.Collections.Generic.List<string>();
            foreach (var kind in new[] { LessonKind.Drive, LessonKind.Shoot, LessonKind.Scout, LessonKind.UnderFire })
            {
                yield return Open(kind);
                while (true)
                {
                    foreach (var (role, periscope) in Seats)
                    {
                        yield return Sit(role, periscope); Canvas.ForceUpdateCanvases(); var panel = _hud.Hint.Panel; Assert.IsTrue(_hud.Hint.IsShown, $"{kind} {Progress.Index + 1} {role}, ended {_lesson.Ended}"); StringAssert.DoesNotContain("#", _hud.Hint.Text); StringAssert.DoesNotContain("?", _hud.Hint.Text); var size = ((RectTransform)panel.parent).rect.size;
                        var corners = new Vector3[4]; panel.GetLocalCorners(corners); Rect Of(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); var a = panel.parent.InverseTransformPoint(c[0]); var b = panel.parent.InverseTransformPoint(c[2]); return new Rect(a, b - a); }
                        var box = Of(panel); Assert.IsFalse(box.Overlaps(new Rect(-240, -170, 480, 340)), $"{kind} {Now}: middle"); foreach (var other in new[] { _hud.Gauges.Panel, _hud.Ammo.Panel, _hud.Table.Ammo.Panel, _hud.Periscope.ReadoutPanel }) if (other.gameObject.activeInHierarchy) Assert.IsFalse(box.Overlaps(Of(other)), $"{kind} {Now} {role}: {other.name}"); if (Station.OnMap) { Assert.IsFalse(_hud.Table.Enemies.gameObject.activeInHierarchy, "they share the place"); var c2 = new Vector3[4]; panel.GetWorldCorners(c2); Assert.LessOrEqual(c2[2].x, _hud.Table.AreaPixels.xMin); } Assert.IsFalse(box.Overlaps(Of(_hud.Damage.Panel)), $"{kind} {Now}: tank"); Assert.IsFalse(box.Overlaps(Of(_hud.Objective.Panel)), $"{kind} {Now}: objective"); if (periscope) Assert.IsFalse(box.Overlaps(Of((RectTransform)GameObject.Find("PeriscopeMap").transform)), $"{kind} {Now}: small map"); Assert.IsFalse(box.Overlaps(Of((RectTransform)GameObject.Find("Crew").transform)), $"{kind} {Now}: crew");
                        foreach (var text in panel.GetComponentsInChildren<TMPro.TMP_Text>()) { text.ForceMeshUpdate(); if (text.isTextOverflowing || text.GetRenderedValues(true).x > text.rectTransform.rect.width + 8) problems.Add($"{kind} {Progress.Index + 1}: {text.text}"); }
                    }
                    if (Progress.Index == Progress.Count - 1) break; yield return Jump((Progress.Index + 2).ToString());
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems.Distinct()));
        }

        [UnityTest] public IEnumerator Giving_up_costs_nothing_and_pays_nothing()
        { yield return Open(LessonKind.Shoot); Awake(); yield return Tap(Keys.escapeKey); yield return Tap(Keys.uKey); yield return Frame(); StringAssert.Contains("Opravdu ukončit lekci", _hud.Pause.Text); yield return Tap(Keys.uKey); for (var i = 0; i < 600 && !Object.FindAnyObjectByType<BaseScreens>(); i++) yield return null; Assert.IsNotNull(Object.FindAnyObjectByType<BaseScreens>()); Assert.AreEqual(0, GameSession.Campaign.Money); Assert.AreEqual(1, Time.timeScale); Assert.IsNull(GameSession.Lesson); }

        [UnityTest] public IEnumerator Mission_on_the_same_map_has_no_lesson()
        { GameSession.Reset(); yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single)); yield return Seconds(1); yield return Frame(); Assert.IsNull(Object.FindAnyObjectByType<LessonDirector>().Lesson); var hud = Object.FindAnyObjectByType<Hud>(); Assert.IsFalse(hud.Hint.IsShown); StringAssert.Contains("Znič skryté", hud.Objective.Text); }
    }
}
