# Etapa 1: Základ a jízda. Plán prací

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spustitelná zkušební plocha, na které hráč řídí tank z jednoduchých tvarů, přepíná tři role a neaktivní role za něj hraje automatická posádka.

**Architecture:** Pravidla (motor, priority povelů, výběr cíle, sledování trasy) jsou čisté třídy v `TankDestroyer.Core` a testují se bez scény. Komponenty v `TankDestroyer.Game` je jen propojují s fyzikou, vstupem a kamerami. Hráč i automat vytvářejí stejné struktury `DriveInput` a `GunInput`, takže je tank nerozlišuje.

**Tech Stack:** Unity 6000.7.1f1, URP 17.7, Input System 6.7, Cinemachine (jmenný prostor `Unity.Cinemachine`; manifest uvádí 3.1.8, editor dodává 6.7.0), AI Navigation 2.0.17, uGUI s TextMeshPro, Unity Test Framework 1.9.

**Spec:** `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md`

**Další etapy:** Etapa 2 (zkouška vzhledu) má vlastní plán `2026-12-27-etapa-2-zkouska-vzhledu.md` a běží souběžně. Etapy 3 až 8 dostanou plán vždy až po dokončení předchozí, protože závisí na tom, co se tu zjistí.

## Global Constraints

- Windows, myš a klávesnice, české texty. Texty jsou v jedné tabulce, v kódu nejsou žádné české řetězce pro hráče.
- Hodnoty pro vyvažování jsou v datových souborech (ScriptableObject), ne v kódu.
- Hráč i automatická posádka ovládají tank stejnými povely, nepřátelé používají stejný základ.
- Rozhraní hry: uGUI. Fyzika: jedno tuhé těleso, odpružení paprsky pod koly, samostatná síla na levý a pravý pás.
- Automat motor nikdy sám nenastartuje.
- Výkon: 60 snímků za sekundu v 1080p na RTX 3070.
- Jmenné prostory `TankDestroyer.Core` a `TankDestroyer.Game`. Jednotky: metry, sekundy, stupně, kg, N; rychlosti v km/h mají příponu `Kmh`.
- Unity Editor je otevřený nad touto složkou. Pracuje se ve větvi v této složce, ne v odděleném worktree.
- Testy EditMode: `unity recompile`, potom `unity command test run --mode editor --filter <Název>`. Testy PlayMode: `unity command test run --mode playmode --async-tests true --filter <Název>`, potom `unity command test status --detail failures` do dokončení. Před první prací: `unity command editor set_auto_tick --enabled true`.
- „Test selže“ v kroku 2 znamená chybu překladu CS0246/CS0103 na chybějícím typu, nebo nesplněnou kontrolu.
- Commity po úkolech, na konci zprávy `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.

**Co etapa 1 záměrně nemá** (přijde v etapě 3 a dál): průraz a poškození, druhy munice a rezerva, polní oprava, elektrický pohon jako vylepšení, odhalování skrytých cílů, mise, dílna. Pravidla priority povelů se ale píší celá hned, aby se později neměnila.

## Review Focus

1. Hráč drží klávesu nebo tlačítko při přepnutí role: vstup nesmí „protéct“ do nové role, zejména nesmí vystřelit kanón. (Úkol 7)
2. Bod trasy na nedostupném místě: přichytí se k nejbližšímu dostupnému do 15 m, jinak se odmítne s hláškou, tank nejede naslepo. (Úkol 8)
3. Automatický řidič uvízne o překážku: po 5 s bez pohybu zastaví a ohlásí to, netlačí donekonečna. (Úkol 8)
4. Sledovaný nebo označený cíl zmizí ze scény: žádná výjimka, povel skončí s důvodem. (Úkol 9)
5. Alt+Tab při držených klávesách: hra se pozastaví, po návratu tank sám nejede ani nestřílí. (Úkol 11)

## Struktura souborů

```
Assets/Game/
  Core/            TankDestroyer.Core.asmdef; čistá pravidla a datové typy
    Text/TextTable.cs
    Vehicle/EngineModel.cs  VehicleSpec.cs  DriveInput.cs  TrackForces.cs
    Vehicle/TurretMath.cs  WeaponSpec.cs  GunInput.cs
    Crew/CrewRole.cs  ChassisArbiter.cs  DriveOrders.cs  CrewSkills.cs
    Crew/RouteFollower.cs  ProgressWatch.cs  GunnerBrain.cs  TargetMarks.cs
    Crew/CrewStatus.cs  ContactReport.cs  MapProjection.cs
  Runtime/         TankDestroyer.Game.asmdef; komponenty
    Vehicle/TankChassis.cs  TankTurret.cs  Projectile.cs  Hits.cs  TankSockets.cs
    Crew/CrewStation.cs  AutoDriver.cs  AutoGunner.cs  AutoNavigator.cs  TankCrew.cs
    Player/TankInput.cs  CameraRig.cs  PauseController.cs
    World/BattleRegistry.cs  RangeTarget.cs
    UI/Hud.cs  MapView.cs
  Data/            texts.csv, *.asset s hodnotami
  Input/TankControls.inputactions
  Prefabs/TankPlaceholder.prefab
  Scenes/TestRange.unity
  Tests/EditMode/  TankDestroyer.Tests.EditMode.asmdef
  Tests/PlayMode/  TankDestroyer.Tests.PlayMode.asmdef
AgentScripts/      skripty pro sestavení prefabu a scény, mimo Assets
```

---

### Task 1: Základ projektu

**Files:**
- Create: `Assets/Game/Core/TankDestroyer.Core.asmdef`, `Assets/Game/Runtime/TankDestroyer.Game.asmdef`, `Assets/Game/Tests/EditMode/TankDestroyer.Tests.EditMode.asmdef`, `Assets/Game/Tests/PlayMode/TankDestroyer.Tests.PlayMode.asmdef`
- Create: `Assets/Game/Tests/EditMode/ProjectSetupTests.cs`
- Modify: `Packages/manifest.json`
- Delete: `Assets/TutorialInfo/`, `Assets/Readme.asset` (jen uvítací obsah šablony Unity)

**Interfaces:**
- Produces: čtyři assembly. `Core` nemá odkazy na balíčky. `Game` odkazuje `TankDestroyer.Core`, `Unity.InputSystem`, `Unity.Cinemachine`, `Unity.AI.Navigation`, `UnityEngine.UI`, `Unity.TextMeshPro`. Testy odkazují obě a `Unity.InputSystem.TestFramework`.

- [ ] **Step 1:** Uložit výchozí stav šablony: `git add -- .vsconfig Assets Packages ProjectSettings`, commit `Add Unity project template`. Zkontrolovat `git status --short`, že je prázdný.
- [ ] **Step 2:** Založit větev `etapy-1-2`, společnou pro obě souběžné etapy.
- [ ] **Step 3:** `unity command package add --name com.unity.ai.navigation@2.0.17 --wait true` a `unity command package add --name com.unity.test-framework@1.9.0 --wait true`. Očekává se obojí v `Packages/manifest.json`.
- [ ] **Step 4:** Smazat uvítací obsah šablony i s jeho soubory `.meta`, vytvořit složky a čtyři asmdef.
- [ ] **Step 5:** Test, který hlídá oddělení pravidel od scény:

```csharp
[Test] public void Core_does_not_reference_game_or_packages() {
    var refs = Assembly.Load("TankDestroyer.Core").GetReferencedAssemblies().Select(a => a.Name);
    Assert.That(refs, Has.None.Matches<string>(n => n == "TankDestroyer.Game" || n.StartsWith("Unity.")));
}
```

- [ ] **Step 6:** `unity recompile`, spustit `ProjectSetupTests`. Očekává se PASS a `unity command console status` bez chyb.
- [ ] **Step 7:** Commit `Set up assemblies, tests and navigation package`.

### Task 2: Tabulka textů

**Files:**
- Create: `Assets/Game/Core/Text/TextTable.cs`, `Assets/Game/Data/texts.csv`
- Test: `Assets/Game/Tests/EditMode/TextTableTests.cs`

**Interfaces:**
- Produces: `TextTable.Parse(string csv) : TextTable`, `string Get(string key, params object[] args)`, `IEnumerable<string> Keys`. Formát souboru: UTF-8, oddělovač `;`, hlavička `key;cs`, zástupné znaky `{0}`.

- [ ] **Step 1: Testy**

```csharp
[Test] public void Returns_czech_text_with_arguments() =>
    Assert.AreEqual("Nepřítel vpravo, 300 metrů",
        TextTable.Parse("key;cs\ncontact;Nepřítel {0}, {1} metrů").Get("contact", "vpravo", 300));
[Test] public void Missing_key_is_visible_not_fatal() =>
    Assert.AreEqual("#nope", TextTable.Parse("key;cs").Get("nope"));
[Test] public void Accepts_bom_crlf_and_blank_lines() =>
    Assert.AreEqual("A", TextTable.Parse("\uFEFFkey;cs\r\n\r\na;A\r\n").Get("a"));
[Test] public void Duplicate_key_throws_with_key_name() =>
    StringAssert.Contains("a", Assert.Throws<FormatException>(() => TextTable.Parse("key;cs\na;1\na;2")).Message);
```

- [ ] **Step 2:** Spustit, očekává se FAIL. **Step 3:** Implementovat. **Step 4:** Spustit, PASS.
- [ ] **Step 5:** Commit `Add text table`.

### Task 3: Motor a jízdní režimy

**Files:**
- Create: `Assets/Game/Core/Vehicle/EngineModel.cs`, `Assets/Game/Core/Vehicle/VehicleSpec.cs`
- Test: `Assets/Game/Tests/EditMode/EngineModelTests.cs`

**Interfaces:**
- Produces:

```csharp
public enum DriveMode { Quiet, Normal, Power }
[Serializable] public sealed class EngineTuning {
    public float QuietSpeed = .35f, NormalSpeed = .75f, PowerSpeed = 1f;
    public float QuietPower = .5f, NormalPower = .8f, PowerPower = 1f;
    public float HeatSeconds = 25f, CoolSeconds = 40f, OverheatedPower = .6f, RecoverHeat = .5f;
}
public sealed class EngineModel {
    public EngineModel(EngineTuning tuning);          // začíná vypnutý, režim Normal
    public bool IsOn { get; } public DriveMode Mode { get; }
    public float Heat { get; }                        // 0..1
    public bool Overheated { get; }
    public float PowerFactor { get; }                 // 0 při vypnutém motoru
    public float SpeedLimitFactor { get; }
    public void Toggle(); public void ShiftMode(int step);   // bez přetáčení přes konec
    public void Tick(float dt, float load01);
}
[CreateAssetMenu] public sealed class VehicleSpec : ScriptableObject {
    public float MassKg = 45000, MaxSpeedKmh = 55, ReverseSpeedKmh = 20;
    public float DriveForceN = 270000, BrakeForceN = 320000, PivotDegPerSec = 32, ElectricPivotDegPerSec = 6;
    public float TurretDegPerSec = 36, TurretDegPerSecEngineOff = 9, GunMinDeg = -8, GunMaxDeg = 20;
    public EngineTuning Engine = new();
}
```

- [ ] **Step 1: Testy:** `Starts_off_with_zero_power`; `Shift_mode_stops_at_ends` (z Normal `ShiftMode(1)` dvakrát = Power, `ShiftMode(-1)` čtyřikrát = Quiet); `Power_mode_overheats_after_25_s_of_full_load` (`Overheated == true`, `PowerFactor == .6f`); `Overheated_engine_recovers_below_half_heat` (po 19 s chlazení stále přehřátý, po 21 s ne); `Normal_mode_never_heats` (60 s zátěže, `Heat == 0`); `Turning_off_keeps_mode_and_cools`.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat; teplo roste jen v režimu Power úměrně `load01`, jinak klesá o `dt / CoolSeconds`. **Step 4:** PASS.
- [ ] **Step 5:** Commit `Add engine model and vehicle spec`.

### Task 4: Priorita povelů a rozkazy řidiči

**Files:**
- Create: `Assets/Game/Core/Crew/CrewRole.cs`, `ChassisArbiter.cs`, `DriveOrders.cs` (stejná složka)
- Test: `Assets/Game/Tests/EditMode/ChassisArbiterTests.cs`, `DriveOrdersTests.cs`

**Interfaces:**
- Produces:

```csharp
public enum CrewRole { Driver, Gunner, Navigator }
public enum ChassisSource { Repair, Player, EngineOff, HoldPosition, Order, LastDirection, DefensiveTurn, Idle }
public enum DriveOrderKind { None, Route, Follow }
public enum OrderEndReason { None, ManualDrive, Completed, Blocked, TargetLost, TargetDestroyed, Unmarked, Cancelled }
public struct ChassisContext {
    public bool Repairing, EngineOn, ElectricDrive, HoldPosition, HasLastDirection, Stationary, UnderFire;
    public CrewRole PlayerRole; public DriveOrderKind Order;
}
public static class ChassisArbiter { public static ChassisSource Resolve(in ChassisContext c); }

public sealed class DriveOrders {
    public DriveOrderKind Kind { get; } public IReadOnlyList<Vector3> Route { get; }
    public int FollowTargetId { get; }                // -1, když nic nesleduje
    public bool HoldPosition { get; } public Vector3? LastDirection { get; }
    public OrderEndReason LastEnd { get; }
    public void AddWaypoint(Vector3 p); public void RemoveLastWaypoint(); public void ClearRoute();
    public void CompleteWaypoint();                   // poslední bod: End(Completed)
    public void Follow(int targetId);
    public void End(OrderEndReason reason);           // nemění HoldPosition
    public void ToggleHold();
    public void ReportManualDrive(float dt, bool driving);   // 0,5 s bez přerušení: End(ManualDrive)
    public void LeaveDriverSeat(Vector3 heading, float throttle);
    public void ClearLastDirection();
}
```

- [ ] **Step 1: Testy arbitru,** jeden `[TestCase]` na řádek tabulky priorit v části 4 návrhu a tyto křížové případy:

| Kontext | Výsledek |
|---|---|
| Repairing + Driver + Order | Repair |
| Driver, motor vypnutý | Player |
| Gunner, motor vypnutý, Order Route | EngineOff |
| Gunner, motor vypnutý, pod palbou, ElectricDrive, stojí | DefensiveTurn |
| totéž a Hold | EngineOff |
| totéž bez ElectricDrive | EngineOff |
| motor běží, Hold + Follow | HoldPosition |
| motor běží, Route + pod palbou | Order |
| motor běží, HasLastDirection, pod palbou | LastDirection |
| motor běží, stojí, pod palbou | DefensiveTurn |
| motor běží, jede setrvačností, pod palbou | Idle |

- [ ] **Step 2: Testy rozkazů:** `New_order_replaces_the_older_one` (trasa, pak Follow: `Route` prázdná, a naopak); `Hold_survives_new_orders_and_end`; `Manual_drive_cancels_after_half_a_second` (0,4 s jízdy, pauza, 0,4 s: povel trvá; 0,5 s souvisle: `LastEnd == ManualDrive`); `Leaving_seat_while_driving_forward_sets_last_direction` (throttle 1), `..._standing_or_reversing_does_not` (0 a -1); `Leaving_seat_with_active_order_does_not_set_last_direction`; `New_order_clears_last_direction`; scénář z části 16 návrhu: trasa, Follow, ToggleHold, `End` se nevolá, ToggleHold: `Kind == Follow`, `HoldPosition == false`.
- [ ] **Step 3:** FAIL. **Step 4:** Implementovat. **Step 5:** PASS.
- [ ] **Step 6:** Commit `Add chassis command priorities and drive orders`.

### Task 5: Jízda tanku a zkušební plocha

**Files:**
- Create: `Assets/Game/Core/Vehicle/DriveInput.cs`, `TrackForces.cs`; `Assets/Game/Runtime/Vehicle/TankChassis.cs`, `TankSockets.cs`
- Create: `AgentScripts/BuildTankPrefab.cs`, `AgentScripts/BuildTestRange.cs`, `Assets/Game/Data/PlayerTank.asset`
- Produces assets: `Assets/Game/Prefabs/TankPlaceholder.prefab`, `Assets/Game/Scenes/TestRange.unity`
- Test: `Assets/Game/Tests/EditMode/TrackForcesTests.cs`, `Assets/Game/Tests/PlayMode/TankChassisTests.cs`

**Interfaces:**
- Consumes: `EngineModel`, `VehicleSpec`.
- Produces:

```csharp
public struct DriveInput { public float Throttle, Steer; public bool Brake; }   // -1..1
public static class TrackForces {
    public static (float left, float right) Compute(DriveInput input, float forwardSpeedKmh,
        float yawRateDeg, VehicleSpec spec, float powerFactor, float speedLimitFactor);   // N na pás
}
public sealed class TankChassis : MonoBehaviour {
    public VehicleSpec Spec; public DriveInput Input; public bool ElectricDrive;
    public EngineModel Engine { get; } public float SpeedKmh { get; } public bool Stationary { get; }  // pod 1 km/h
    public int GroundedWheels { get; }
}
public sealed class TankSockets : MonoBehaviour {
    public Transform Turret, Gun, Muzzle, CoaxMuzzle, Periscope, CameraTarget; public Transform[] WheelsLeft, WheelsRight;
}
```

Rozměry prefabu, závazné i pro model v etapě 2: korba 7,0 × 3,6 m, světlá výška 0,45 m, celková výška 2,5 m, 7 kol na stranu o poloměru 0,35 m, osa vpřed +Z, počátek na zemi uprostřed. Názvy objektů: `Hull`, `Turret`, `Gun`, `Muzzle`, `CoaxMuzzle`, `Periscope`, `CameraTarget`, `Wheel_L_01`..`07`, `Wheel_R_01`..`07`.

- [ ] **Step 1: Testy sil:** `Full_throttle_drives_both_tracks_equally` (obě > 0 a shodné); `Pivot_drives_tracks_in_opposite_directions` (Throttle 0, Steer 1: levý > 0, pravý < 0); `No_drive_force_above_speed_limit`; `Zero_power_gives_no_drive_force`; `Brake_opposes_motion` (při +20 km/h obě < 0).
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat `TrackForces`. **Step 4:** PASS.
- [ ] **Step 5:** Napsat `BuildTankPrefab.cs` (vstupní bod `BuildTankPrefab.Run`) z krychlí a válců a `BuildTestRange.cs` (`BuildTestRange.Run`): plocha 400 × 400 m, rampy 10°, 20° a 30°, zeď, zástavba z krychlí se slepou uličkou, `NavMeshSurface` s agentem o poloměru 2,2 m, zapečený voláním `BuildNavMesh()`. Spustit přes `unity command script run --file AgentScripts/... --entry ...`. Opakované spuštění musí výsledek přepsat, ne zdvojit.
- [ ] **Step 6: Testy PlayMode** (tank z prefabu na rovině, motor zapnutý):

```csharp
Settles_within_3_s            // GroundedWheels == 14, |rychlost| < 0.1 km/h
Reaches_35_kmh_in_10_s        // Throttle 1, režim Normal
Never_exceeds_mode_limit      // Normal: <= 0.75 * 55 + 1 km/h po 20 s
Pivots_90_deg_within_6_s      // Steer 1, posun středu < 1.5 m
Holds_on_20_deg_slope         // bez vstupu, posun < 0.3 m za 5 s
Climbs_20_deg_slope           // Throttle 1, převýšení 3 m do 15 s
Engine_off_ignores_throttle   // posun < 0.1 m za 3 s
Electric_drive_turns_with_engine_off  // ElectricDrive, Steer 1: 15 až 21 stupňů za 3 s, posun < 0.3 m
Survives_ramp_jump            // sjezd z rampy plnou rychlostí, po 5 s osa nahoru > 0.7
```

- [ ] **Step 7:** FAIL. **Step 8:** Implementovat `TankChassis`: 14 paprskových pružin s tlumičem, síly pásů v bodech dotyku, boční tření, kola se vizuálně otáčejí a pruží. Ladit hodnoty ve `VehicleSpec`, ne v testech. **Step 9:** PASS.
- [ ] **Step 10:** Commit `Add tank chassis physics and test range`.

### Task 6: Věž, kanón a kulomet

**Files:**
- Create: `Assets/Game/Core/Vehicle/GunInput.cs`, `TurretMath.cs`, `WeaponSpec.cs`; `Assets/Game/Runtime/Vehicle/TankTurret.cs`, `Projectile.cs`, `Hits.cs`; `Assets/Game/Data/PlayerWeapons.asset`
- Test: `Assets/Game/Tests/EditMode/TurretMathTests.cs`, `Assets/Game/Tests/PlayMode/TankTurretTests.cs`

**Interfaces:**
- Consumes: `VehicleSpec`, `TankSockets`, `TankChassis.Engine`.
- Produces:

```csharp
public struct GunInput { public Vector3 AimPoint; public bool FireCannon, FireMachineGun; }
[CreateAssetMenu] public sealed class WeaponSpec : ScriptableObject {
    public float MuzzleSpeed = 900, ReloadSeconds = 6, SpreadDeg = .05f;
    public float MgRoundsPerSecond = 10, MgRange = 800, MgSpreadDeg = .25f;
}
public static class TurretMath {
    public static float StepAngle(float current, float target, float degPerSec, float dt);  // nejkratší cestou
    public static float ClampElevation(float deg, VehicleSpec spec);
    public static float DropCompensationDeg(float distance, float muzzleSpeed);  // 0.5 * asin(g*d/v^2)
}
public struct HitInfo { public Vector3 Point, Normal, Direction; public bool MachineGun; public int ShooterId; }
public interface IHittable { void OnHit(in HitInfo hit); }
public sealed class TankTurret : MonoBehaviour {
    public WeaponSpec Weapons; public GunInput Input;
    public float SpreadFactor, DelayFactor;           // 1 = hráč
    public float ReloadRemaining { get; } public float AimErrorDeg { get; }
    public event Action CannonFired;
}
```

Zaměřovač sám vyrovnává pokles střely podle vzdálenosti bodu pod křížem, předsazení na pohyblivý cíl volí hráč.

- [ ] **Step 1: Testy výpočtů:** `StepAngle(350, 10, 36, 0.1f) == 353.6f`; `StepAngle(0, 2, 36, 1) == 2`; `ClampElevation(30) == 20`, `ClampElevation(-15) == -8`; `DropCompensationDeg(1000, 900) == 0.347f ± 0.001f`.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS.
- [ ] **Step 5: Testy PlayMode:** `Hits_target_at_300_and_1000_m` (rozptyl 0, odchylka do 0,5 m); `Fast_projectile_does_not_tunnel_through_thin_wall` (stěna 0,1 m); `Cannot_fire_before_reload` (dva pokusy v rozmezí 5 s = 1 výstřel, 6,1 s = 2); `Delay_factor_2_doubles_reload`; `Turret_turns_slower_with_engine_off` (za 1 s nejvýš 9,5°); `Never_hits_own_tank` (cíl za vlastní korbou, vlastní tank bez zásahu).
- [ ] **Step 6:** FAIL. **Step 7:** Implementovat; střela se posouvá po krocích fyziky s paprskem mezi polohami, kulomet zasahuje okamžitě. **Step 8:** PASS.
- [ ] **Step 9:** Commit `Add turret, cannon and machine gun`.

### Task 7: Role, ovládání a kamery

**Files:**
- Create: `Assets/Game/Input/TankControls.inputactions`; `Assets/Game/Runtime/Crew/CrewStation.cs`, `TankCrew.cs`; `Assets/Game/Runtime/Player/TankInput.cs`, `CameraRig.cs`
- Modify: `AgentScripts/BuildTestRange.cs`
- Test: `Assets/Game/Tests/PlayMode/RoleInputTests.cs`

**Interfaces:**
- Consumes: `CrewRole`, `DriveOrders`, `TankChassis`, `TankTurret`.
- Produces:

```csharp
public enum NavigatorView { Map, Periscope }
public sealed class CrewStation : MonoBehaviour {
    public CrewRole Role { get; } public NavigatorView View { get; }   // začíná Driver, Map
    public DriveOrders Orders { get; }
    public event Action<CrewRole, CrewRole> RoleChanged;
    public TextTable Texts { get; }                   // načte texts.csv z přiřazeného TextAsset
    public void SwitchTo(CrewRole role); public void ToggleNavigatorView();
}
public sealed class TankInput : MonoBehaviour {
    public DriveInput PlayerDrive { get; }            // nulový, když hráč není řidič
    public GunInput PlayerGun { get; }                // bez palby, když hráč není střelec
    public event Action FollowPressed, HoldPressed, FireModePressed, PausePressed, HelpPressed;
}
public sealed class TankCrew : MonoBehaviour {        // jediné místo, které zapisuje do Chassis.Input a Turret.Input
    public ChassisSource Source { get; } public bool UnderFire { get; }  // 5 s od posledního výstřelu na tank
    public void ReportIncomingShot(int shooterId, Vector3 from);
}
```

V tomto úkolu `TankCrew` předává jen povely hráče podle `ChassisArbiter`; automatický řidič se připojí v úkolu 8 a střelec v úkolu 9.

Mapy akcí: `Common`, `Driver`, `Gunner`, `Map`, `Periscope`, s klávesami přesně podle tabulky ovládání v části 4 návrhu. Klávesy C, R a druh munice na Q/E u střelce se přidají v etapě 3.

- [ ] **Step 1: Testy** (třída dědí z `InputTestFixture`): `Keys_1_2_3_switch_roles`; `Tab_toggles_view_only_as_navigator`; `X_toggles_engine_in_every_role`; `W_drives_only_as_driver`; `Held_fire_button_does_not_fire_after_switching_to_gunner` (levé tlačítko držené před stiskem 2: 0 výstřelů, po uvolnění a novém stisku 1); `Held_W_does_not_pan_map_until_released`; `Leaving_driver_while_driving_keeps_last_direction`; `Right_button_in_periscope_never_marks`.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. Mapa akcí nové role ignoruje ovladače stisknuté v okamžiku přepnutí, dokud je hráč neuvolní. Kamery: řidič `CinemachineOrbitalFollow` (6 až 16 m, výchozí 10) s `CinemachineDeoccluder`; střelec a periskop pevně na `Gun` a `Periscope`, zorné pole 40° / 12° / 5° (pravé tlačítko zapíná přiblížení, kolečko volí stupeň). Kurzor je volný jen na mapě a v pauze. **Step 4:** PASS.
- [ ] **Step 5:** Spustit TestRange, projet a vystřelit ve všech rolích, uložit snímek každého pohledu (`unity command capture game_view`) a prohlédnout ho.
- [ ] **Step 6:** Commit `Add crew roles, controls and cameras`.

### Task 8: Automatický řidič

**Files:**
- Create: `Assets/Game/Core/Crew/CrewSkills.cs`, `RouteFollower.cs`, `ProgressWatch.cs`; `Assets/Game/Runtime/Crew/AutoDriver.cs`; `Assets/Game/Data/CrewSkills.asset`
- Modify: `Assets/Game/Runtime/Crew/TankCrew.cs`
- Test: `Assets/Game/Tests/EditMode/RouteFollowerTests.cs`, `CrewSkillsTests.cs`; `Assets/Game/Tests/PlayMode/AutoDriverTests.cs`

**Interfaces:**
- Consumes: `ChassisArbiter`, `DriveOrders`, `TankChassis`, `TankInput`, `CrewStation`, `TankCrew`.
- Produces:

```csharp
[CreateAssetMenu] public sealed class CrewSkills : ScriptableObject {
    public float[] GunnerSpread = { 2f, 1.6f, 1.25f }, GunnerDelay = { 2f, 1.5f, 1.2f };
    public float[] DriverSpeed = { .65f, .78f, .9f }, NavigatorRange = { .6f, .75f, .9f };
    public int DriverLevel = 1, GunnerLevel = 1, NavigatorLevel = 1;   // 1..3
    public static float At(float[] table, int level);
}
public static class RouteFollower {
    public const float ArriveRadius = 4f;
    public static DriveInput Steer(Vector3 position, Vector3 forward, float speedKmh, Vector3 corner, bool isLast, float maxSpeedKmh);
}
public sealed class ProgressWatch {
    public ProgressWatch(float seconds = 5f, float minMeters = 1.5f);
    public bool Tick(float dt, Vector3 position, bool wantsToMove);    // true = uvízl
}
public sealed class AutoDriver : MonoBehaviour {
    public bool TryAddWaypoint(Vector3 world);        // přichycení do 15 m, jinak false a žádná změna trasy
    public DriveInput Compute(ChassisSource source);
}
```

- [ ] **Step 1: Testy výpočtů:** cíl přímo vpředu 50 m: `Throttle > .9`, `|Steer| < .05`; cíl vpravo 90°: `Throttle == 0`, `Steer == 1`; poslední bod 8 m vpředu při 40 km/h: `Brake == true`; do 4 m od posledního bodu nulový plyn a brzda; `At(DriverSpeed, 1) == .65f`, úroveň 0 a 4 se ořízne na 1 a 3; `ProgressWatch` hlásí uvíznutí po 5 s pod 1,5 m, ne když tank jet nechce.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS.
- [ ] **Step 5: Testy PlayMode:**

```csharp
Drives_route_around_wall                 // dorazí do 4 m od cíle, bez dotyku zdi
Level_1_driver_stays_at_65_percent       // vůči limitu režimu, tolerance 2 km/h
Waypoint_inside_building_snaps_or_is_refused   // do 15 m přichytit, dál false a trasa beze změny
Last_direction_stops_before_wall         // zastaví 2 až 8 m před zdí
Blocked_driver_gives_up_after_5_s        // překážka mimo NavMesh: LastEnd == Blocked, tank stojí
Hold_pauses_and_resumes_route
Engine_off_keeps_route_waiting           // stojí; po Toggle dojede
Player_sitting_down_pauses_route_and_leaving_resumes_it
Turns_front_to_threat_when_hit_standing  // střela zprava: do 8 s čelo do 10 stupňů
```

- [ ] **Step 6:** FAIL. **Step 7:** Implementovat; cesta se počítá přes `NavMesh.CalculatePath`, neúplná cesta se odmítne. **Step 8:** PASS.
- [ ] **Step 9:** Commit `Add automatic driver`.

### Task 9: Automatický střelec, cíle a sledování

**Files:**
- Create: `Assets/Game/Core/Crew/GunnerBrain.cs`, `TargetMarks.cs`; `Assets/Game/Runtime/Crew/AutoGunner.cs`, `AutoNavigator.cs`; `Assets/Game/Runtime/World/BattleRegistry.cs`, `RangeTarget.cs`
- Modify: `AutoDriver.cs` (sledování), `TankCrew.cs`, `AgentScripts/BuildTestRange.cs` (čtyři cíle: pevný, mířící, střílející slepými, pojízdný po okruhu)
- Test: `Assets/Game/Tests/EditMode/GunnerBrainTests.cs`, `TargetMarksTests.cs`; `Assets/Game/Tests/PlayMode/AutoGunnerTests.cs`, `FollowTests.cs`

**Interfaces:**
- Consumes: `TankTurret`, `CrewSkills`, `DriveOrders`, `TankCrew.ReportIncomingShot`.
- Produces:

```csharp
public enum FireMode { HoldFire, Defend, FreeFire }
public struct TargetView { public int Id; public Vector3 Position; public float Distance; public bool Spotted, Marked, FiredAtUs, AimingAtUs; }
public static class GunnerBrain { public static int? Choose(IReadOnlyList<TargetView> targets, FireMode mode); }
public sealed class TargetMarks {
    public int? Last { get; } public bool IsMarked(int id); public void Toggle(int id); public void Remove(int id);
}
public interface IBattleTarget { int Id { get; } Vector3 AimPoint { get; } Vector3 Velocity { get; } bool AimingAtPlayer { get; } bool Alive { get; } }
public sealed class BattleRegistry : MonoBehaviour {
    public IReadOnlyList<IBattleTarget> Targets { get; } public event Action<int> Removed;
    public void Register(IBattleTarget t); public void Unregister(IBattleTarget t);
}
public sealed class AutoNavigator : MonoBehaviour {   // zde jen spatření, hlášení přidá úkol 10
    public const float BaseSpotRange = 600f; public bool IsSpotted(int id);   // dosah podle úrovně a přímá viditelnost
}
public sealed class AutoGunner : MonoBehaviour { public FireMode Mode { get; } public void CycleMode(); public int? CurrentTarget { get; } public GunInput Compute(); }
```

- [ ] **Step 1: Testy výběru:** pořadí označený, pak ten, kdo střílel, pak mířící; uvnitř skupiny nejbližší; `HoldFire` nevrátí nic ani pro označený; `Defend` nevrátí pouze spatřený cíl; `FreeFire` ano; nespatřený cíl se nevybere nikdy. Značky: druhé `Toggle` zruší, `Last` po odebrání vrátí předchozí dosud označený.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS.
- [ ] **Step 5: Testy PlayMode:** `Defend_shoots_only_threats` (neškodný spatřený cíl 0 zásahů, střílející aspoň 1 do 30 s); `Does_not_fire_through_wall`; `Level_1_reload_takes_12_s`; `Hits_moving_target_at_200_m` (aspoň 1 z 5 ran na cíl jedoucí 20 km/h); `Player_gunner_is_never_overridden`; `Follow_keeps_distance` (pojízdný cíl, po 40 s vzdálenost 40 až 80 m); `Follow_without_mark_does_nothing_and_reports`; `Removed_target_ends_follow_without_exception` (`LastEnd == TargetDestroyed`); `Lost_target_drives_to_last_seen_point_and_stops`; `Unmarking_ends_follow`.
- [ ] **Step 6:** FAIL. **Step 7:** Implementovat; automat střílí při `AimErrorDeg < 0.3` a volné dráze, předsazení počítá z `Velocity`; „střílel na nás“ platí 10 s; odstup při sledování 60 m. **Step 8:** PASS.
- [ ] **Step 9:** Commit `Add automatic gunner, targets and follow order`.

### Task 10: Navigátor

**Files:**
- Create: `Assets/Game/Core/Crew/MapProjection.cs`, `ContactReport.cs`; `Assets/Game/Runtime/UI/MapView.cs`
- Modify: `Assets/Game/Runtime/Crew/AutoNavigator.cs`, `Assets/Game/Data/texts.csv`, `AgentScripts/BuildTestRange.cs`
- Test: `Assets/Game/Tests/EditMode/MapProjectionTests.cs`, `ContactReportTests.cs`; `Assets/Game/Tests/PlayMode/NavigatorTests.cs`

**Interfaces:**
- Consumes: `BattleRegistry`, `TargetMarks`, `AutoDriver.TryAddWaypoint`, `CrewStation`, `CrewSkills`, `TextTable`.
- Produces:

```csharp
public struct MapProjection { public Vector2 Center; public float MetersPerView;   // výška pohledu v metrech
    public Vector2 WorldToView(Vector3 world, float aspect); public Vector3 ViewToWorld(Vector2 view01, float aspect); }
public static class ContactReport { public static string Format(Vector3 from, Vector3 forward, Vector3 target, TextTable texts); }
public sealed class AutoNavigator {           // přibude k členům z úkolu 9, ve stejném souboru
    public const float PeriscopeFactor = 1.5f; public event Action<string> Report;   // jednou při prvním spatření, znovu po 20 s bez dohledu
}
```

Hlášení má čtyři směry po 90° (`vpředu`, `vpravo`, `vzadu`, `vlevo`) a vzdálenost zaokrouhlenou na 50 m.

- [ ] **Step 1: Testy:** převod tam a zpět do 0,01 m pro poměr stran 16:9 a 21:9; cíl 290 m vpravo: `Nepřítel vpravo, 300 metrů`; 10 m vpředu: `50 metrů`, nikdy `0`.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS.
- [ ] **Step 5: Testy PlayMode:** `Left_click_on_ground_adds_waypoint`; `Left_click_on_enemy_marks_and_adds_no_waypoint` (do 14 px od značky); `Right_click_removes_last_waypoint`; `Space_clears_route`; `Unspotted_enemy_is_not_on_map`; `Level_1_reports_at_360_m_not_at_380_m`; `Player_on_periscope_spots_at_890_m_not_at_910_m`; `Periscope_left_click_marks_target_under_crosshair` (do 1,5°); `Periscope_measures_distance` (odchylka do 1 m); `Refused_waypoint_shows_message`.
- [ ] **Step 6:** FAIL. **Step 7:** Implementovat; mapa je pohled svislé kamery do textury, přiblížení 150 až 600 m, svislá kamera kreslí jen při otevřené mapě. **Step 8:** PASS.
- [ ] **Step 9:** Commit `Add navigator map, periscope and contact reports`.

### Task 11: Obrazovka, stavové řádky a pauza

**Files:**
- Create: `Assets/Game/Core/Crew/CrewStatus.cs`; `Assets/Game/Runtime/UI/Hud.cs`; `Assets/Game/Runtime/Player/PauseController.cs`
- Modify: `Assets/Game/Data/texts.csv`, `AgentScripts/BuildTestRange.cs`
- Import: TMP Essentials voláním `TMP_PackageResourceImporter.ImportResources(true, false, false)`
- Test: `Assets/Game/Tests/EditMode/CrewStatusTests.cs`, `TextCoverageTests.cs`; `Assets/Game/Tests/PlayMode/PauseTests.cs`

**Interfaces:**
- Consumes: všechny předchozí stavy.
- Produces: `CrewStatus.DriverLine(ChassisSource source, DriveOrderKind order, OrderEndReason lastEnd, bool engineOn, TextTable t) : string`; `CrewStatus.GunnerLine(FireMode mode, bool hasTarget, bool reloading, TextTable t) : string`; `PauseController.IsPaused`, `Pause()`, `Resume()`.

Obrazovka je v této etapě provizorní: role, rychlost, režim a teplota motoru, řádek řidiče, řádek střelce, režim palby, nabíjení, vzdálenost, poslední hlášení, nápověda F1 s klávesami aktuální role. Finální podoba se zadavateli ukáže v pozdější etapě.

- [ ] **Step 1: Testy textů:** Hold + Route: `Trasa čeká: držet pozici`; EngineOff + Route: `Trasa čeká: motor stojí, X ho nastartuje`; konec ManualDrive: `Trasa zrušena ruční jízdou`; Blocked: `Cesta je zablokovaná`; HoldFire: `Nestřílí: zakázaná palba`; Defend bez cíle: `Hlídá okolí`. Pokrytí: každá kombinace `ChassisSource` × `DriveOrderKind` × `OrderEndReason` vrátí neprázdný text bez `#`; každý znak v `texts.csv` umí zobrazit použité písmo (`TMP_FontAsset.HasCharacters` včetně náhradních písem).
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS.
- [ ] **Step 5: Testy PlayMode:** `Esc_pauses_and_resumes`; `Losing_focus_pauses`; `Held_keys_do_not_act_after_focus_returns` (W držené při ztrátě ohniska: po pokračování plyn 0 do nového stisku); `Paused_game_ignores_fire_and_role_keys`.
- [ ] **Step 6:** FAIL. **Step 7:** Implementovat. **Step 8:** PASS.
- [ ] **Step 9:** Snímky obrazovky pro všechny role v 1920 × 1080 prohlédnout: nic se nepřekrývá, diakritika je čitelná.
- [ ] **Step 10:** Commit `Add HUD, crew status lines and pause`.

### Task 12: Spustitelná verze a zkouška

**Files:**
- Modify: `ProjectSettings/EditorBuildSettings.asset` (jen `TestRange.unity`), `Assets/Settings/PC_RPAsset.asset` (stíny do 150 m)
- Create: `docs/etapa-1-zkouska.md`

- [ ] **Step 1:** Spustit všechny testy EditMode a PlayMode. Očekává se 0 selhání.
- [ ] **Step 2:** `unity command build run --target StandaloneWindows64 --output-path Builds/Etapa1/TankDestroyer.exe --confirm true`, sledovat `build status`. Spustit vytvořený soubor, projet trasu a vystřelit; v záznamu `Player.log` nejsou výjimky.
- [ ] **Step 3:** Změřit snímkovou frekvenci 60 s v 1080p za jízdy. Zapsat průměr a nejhorší 1 %. Cíl je 60.
- [ ] **Step 4:** Do `docs/etapa-1-zkouska.md` napsat krátký návod pro zadavatele a otázky: Baví samotná jízda? Je jasné, kdo právě řídí? Je střelec 1. úrovně užitečný, ale horší než ty? Chtěl jsi sám od sebe použít mapu nebo periskop?
- [ ] **Step 5:** Commit `Finish stage 1 build`. Zadavatel verzi vyzkouší; jeho odpovědi jsou vstupem pro plán etapy 3.
