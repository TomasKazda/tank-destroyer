# Etapa 4: Zkouška celé smyčky. Plán prací

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hra od hlavního menu přes základnu, dvě mise, vyhodnocení a opravu až k dalšímu pokusu, kterou dokáže odehrát člověk bez výkladu.

**Architecture:** Pravidla mise, účet za opravu a stav tažení jsou čisté třídy v `TankDestroyer.Core`. `GameSession` drží stav mezi scénami, `MissionDirector` v misi postaví nepřátele podle datového souboru `MissionDefinition` a každý fyzikální krok se zeptá pravidel, zda mise skončila. Obrazovky mimo misi jsou uGUI ovládané myší.

**Tech Stack:** beze změny (Unity 6000.7.1f1, URP 17.7, Input System, Cinemachine, AI Navigation, uGUI s TextMeshPro, Unity Test Framework). Žádné nové balíčky ani stahování.

**Spec:** `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md`, hlavně části 3, 6, 8, 9 a 16.

## Global Constraints

- Platí omezení z plánů etap 1 a 3: české texty jen v `texts.csv`, vyvažovací hodnoty v datech, 60 fps v 1080p na RTX 3070, práce ve větvi v této složce, testy před kódem.
- Mise nikdy nekončí smrtí. Neúspěch vždy vysvětlí důvod a nabídne další pokus.
- Z žádného stavu se nelze dostat do slepé uličky: i s nulou na účtu jde tank opravit a Lehká mise hrát s 30 průbojnými střelami zdarma.
- Odměna se připisuje před opravou. Oprava po úspěchu stojí nejvýš 40 % odměny mise, po neúspěchu polovinu.
- Podmínky misí: „vyřazený nepřítel“ a „splněný cíl“ jsou dvě různé věci.
- Označování kliknutím do mapy zůstává beze změny.
- Zkušební bojiště z etapy 3 zůstává dostupné z menu včetně výběru sestav.
- Commity po úkolech, na konci zprávy `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.

**Co etapa 4 záměrně nemá:** ukládání na disk, stupně vozidla a downgrade, nákup vylepšení a pancíře, výcvik posádky, Střední a Těžkou obtížnost, misi Pronásledování, tutoriál, zvuky a finální vzhled. Tank je v obou misích v základní oceli.

## Review Focus

1. Mise skončí ve chvíli, kdy je hráč v pauze, v mapě, uprostřed opravy nebo s otevřeným panelem: vyhodnocení se ukáže, kurzor je volný, čas běží správně. (Úkoly 4 a 6)
2. Dvě věci ve stejném kroku, například hlavní tank přejede most a zároveň je vyřazen: výsledek je jednoznačný, jen jeden a vyplacený jednou. (Úkoly 2 a 4)
3. Vlna uvízne nebo se nepřítel převrátí: mise jde vždy dohrát, další vlna přijede po časovém limitu. (Úkol 5)
4. Hráč odejde z mise, zavře okno nebo klikne dvakrát na tlačítko: žádná dvojí odměna, žádná ztracená oprava. (Úkoly 3 a 6)
5. Účet je na nule a tank zničený: základna to vysvětlí a jedním tlačítkem pustí hráče do další mise. (Úkol 3)

## Struktura souborů

```
Assets/Game/Core/Campaign/
  MissionDefinition.cs   ScriptableObject: cíl, start, skupiny nepřátel, bezpečná trasa, odměna
  MissionRules.cs        kdy mise končí a proč
  WaveSchedule.cs        kdy přijede další vlna
  VehicleCondition.cs    poškození a zásoby přenesené mezi misemi
  Economy.cs             EconomyRules (data), účet za opravu, nouzová oprava, doplnění munice
  CampaignState.cs       peníze, stav vozidla, splněné mise, poslední výsledek
Assets/Game/Runtime/Campaign/
  GameSession.cs         stav mezi scénami, přechody
  MissionDirector.cs     staví misi, hlídá konec
  BridgeLine.cs          čára za mostem
  RouteOffer.cs          bezpečná trasa od navigátora
  PlayLog.cs             záznam průběhu zkoušky do souboru
Assets/Game/Runtime/UI/Screens/
  MenuScreen.cs, BaseScreen.cs, BriefingScreen.cs, DebriefScreen.cs, ObjectiveBar.cs, UiButton.cs
Assets/Game/Data/Missions/FindAndDestroy.asset, HoldTheBridge.asset; Data/EconomyRules.asset
Assets/Game/Scenes/Base.unity, Mission.unity
AgentScripts/BuildMissionMap.cs, BuildBaseScene.cs
```

---

### Task 1: Dluhy z etapy 3

Šest položek z `docs/etapa-3-boj/odlozene.md`.

**Files:** Modify `PathDriver.cs`, `EnemyDriver.cs`, `VehicleHealth.cs`, `PreciseAim.cs`, `DamagePanel.cs`, `TankCrew.cs`; Test `PlayMode/LeftoverTests.cs`, `EditMode/PreciseAimTests.cs`

- [ ] **Step 1: Testy:** po neúspěšném hledání cesty `TryDrive` vrací `false` i v dalších krocích; nepřítel v rohu mapy najde jiný úhel a cestu hledá nejvýš jednou za 0,5 s; 2000 ran z kulometu stanoviště nepoškodí; po zničení posledního zaměřeného cíle zůstane `Last` na dřívějším, který platí; bez střel kanónu panel ukazuje „Bez střel“; s vyřazeným kanónem nebo zakázanou palbou řidič nenatáčí tank za kanónem.
- [ ] **Step 2:** FAIL. **Step 3:** Opravit. **Step 4:** Celé sady, PASS. **Step 5:** Commit `Clear stage 3 leftovers`.

### Task 2: Pravidla mise

**Files:** Create `Core/Campaign/MissionDefinition.cs`, `MissionRules.cs`, `WaveSchedule.cs`; Test `EditMode/MissionRulesTests.cs`, `WaveScheduleTests.cs`

**Interfaces — Produces:**

```csharp
public enum MissionGoal { DestroySite, HoldBridge }
public enum MissionEnd { None, Success, NoMovement, NoWeapon, Abandoned, BridgeCrossed, Withdrawn }
public struct MissionView {
    public bool SiteDestroyed, MainTankOut, MainTankImmobile, MainTankRetreats, MainTankCrossed, Abandoned, Withdrawn;
    public bool EngineWorks, CannonWorks, MachineGunWorks; public int Kits, Shells; public float DistanceToSite; }
public static class MissionRules { public const float FireRange = 600;
    public static MissionEnd Evaluate(MissionGoal goal, in MissionView view); }
[Serializable] public sealed class EnemyGroup { public GameObject Prefab; public Vector3[] Path; public int Wave; public bool MainTank; }
public sealed class MissionDefinition : ScriptableObject { public string TextKey; public MissionGoal Goal; public Vector3 PlayerStart; public float PlayerYaw;
    public EnemyGroup[] Enemies; public Vector3[] SafeRoute; public int Reward; public float WaveTimeout; }
public sealed class WaveSchedule { public WaveSchedule(int waves, float timeout, float pause); public int Current { get; } public bool Tick(float dt, int aliveInWave); }  // true = přijíždí další
```

Rozhodnutí:
- Pořadí vyhodnocení: přejetí mostu, splněný cíl, opuštěný tank, ústup hráče, zbraň, pohyb. Přejezd a vyřazení ve stejném kroku je tedy neúspěch.
- `DestroySite` vyžaduje jízdu, dokud je stanoviště dál než 600 m. `HoldBridge` jízdu nevyžaduje nikdy.
- Zbraní na povinný cíl je jen kanón se střelami. Vyřazený kanón se sadou neúspěch není.

- [ ] **Step 1: Testy podle tabulky v části 16 návrhu**

```csharp
[Test] public void Broken_track_without_kits_goes_on();            // DestroySite, sady 0 → None
[Test] public void Stopped_engine_goes_on();
[Test] public void Lost_engine_far_from_the_site_fails();          // 700 m, sady 0 → NoMovement
[Test] public void Lost_engine_within_600_m_goes_on_while_the_cannon_works();
[Test] public void Lost_engine_at_the_bridge_goes_on_with_a_cannon();
[Test] public void Immobile_main_tank_that_still_fires_is_success();
[Test] public void Main_tank_out_is_success_even_with_the_missile_carrier_left();
[Test] public void Retreating_main_tank_is_success();
[Test] public void Crossing_and_knock_out_in_one_step_is_failure();
[Test] public void No_shells_fails_and_a_broken_cannon_with_a_kit_does_not();
[Test] public void Withdrawal_and_abandoned_tank_have_their_own_reasons();
[Test] public void Every_end_has_an_explanation_and_advice_in_texts();
```

- [ ] **Step 2: Testy vln:** další vlna přijede 8 s po vyřazení předchozí; nebo po limitu 150 s, i když předchozí žije; po poslední vlně už žádná; `Current` jde 1 až počet vln.
- [ ] **Step 3:** FAIL. **Step 4:** Implementovat. **Step 5:** PASS. **Step 6:** Commit `Add mission rules and waves`.

### Task 3: Stav vozidla, oprava a peníze

**Files:** Create `VehicleCondition.cs`, `Economy.cs`, `CampaignState.cs`; Modify `ArmorState.cs`, `PartsState.cs`, `AmmoRack.cs`, `VehicleHealth.cs`; `Data/EconomyRules.asset`; Test `EditMode/EconomyTests.cs`, `CampaignTests.cs`, `PlayMode/ConditionTests.cs`

**Interfaces — Produces:**

```csharp
[Serializable] public sealed class VehicleCondition { public float[] Zones; public PartStatus[] Parts; public int[] Ammo;
    public static VehicleCondition Fresh(int[] stock); public bool NeedsRepair { get; } }
// VehicleHealth: public VehicleCondition Capture(); public void Restore(VehicleCondition condition);
public sealed class EconomyRules : ScriptableObject { public int FixedCost = 100, DamagedPart = 40, DisabledPart = 80, PerTenPercentWear = 20;
    public float MostOfReward = .4f, AfterFailure = .5f, RepeatedReward = .5f; public int HeatPrice = 20, HighExplosivePrice = 15; }
public static class Economy {
    public static int RepairCost(VehicleCondition condition, int missionReward, bool failed, EconomyRules rules);
    public static int RefillCost(VehicleCondition condition, int[] stock, EconomyRules rules); }
public sealed class CampaignState {
    public int Money { get; } public VehicleCondition Tank { get; } public MissionResult LastResult { get; }
    public void Finish(MissionDefinition mission, MissionEnd end, VehicleCondition tank);   // jednou za spuštění mise
    public int RepairPrice { get; } public bool EmergencyRepair { get; }                     // peníze nestačí
    public void Repair(); public bool Refill(); public bool CanStart { get; } }
```

Hráč začíná s nulou. Odměna: Najdi a znič 1000, Uzavři průjezd 1000. Průbojné střely a pásy do kulometu se doplní vždy zdarma. Doplnění kumulativních a tříštivotrhavých je dobrovolné. Opravné sady jsou v každé misi znovu dvě.

- [ ] **Step 1: Testy:** cena je 0 bez poškození; po úspěchu nikdy přes 400, po neúspěchu nikdy přes 200, pro 1000 náhodných poškození; odměna se připíše před opravou, takže po úspěchu na ni vždy stačí; druhé splnění vynese polovinu; druhé volání `Finish` pro stejné spuštění nic nezmění; s nulou a zničeným tankem je oprava nouzová, stojí 0 a `CanStart` je potom `true`; s 50 na účtu a cenou 200 stojí nouzová oprava 50; neopravený tank nejde vyslat; doplnění bez peněz vrátí `false` a nic nezmění.
- [ ] **Step 2: Test PlayMode:** `Restored_tank_has_the_same_damage_and_ammunition` (zóny, části i vliv na jízdu; oprava v poli vrátí část jen na „poškozeno“ a to se přenese).
- [ ] **Step 3:** FAIL. **Step 4:** Implementovat. **Step 5:** PASS. **Step 6:** Commit `Add repairs, rewards and tank condition between missions`.

### Task 4: Mise ve scéně

**Files:** Create `GameSession.cs`, `MissionDirector.cs`, `BridgeLine.cs`, `UI/Screens/ObjectiveBar.cs`; Modify `Hud.cs`, `PauseController.cs`, `EnemyVehicle.cs`, `EnemyDriver.cs`, `EnemySpec.cs`, `BattleRegistry.cs`; Test `PlayMode/MissionDirectorTests.cs`

**Interfaces**
- Consumes: vše z úkolů 2 a 3.
- Produces: `MissionDirector.Begin(MissionDefinition)`, `event Action<MissionEnd> Ended` (nejvýš jednou), `MissionEnd Result`, `EnemyVehicle MainTank`, `int Wave`; `EnemyStyle.Advance`: jede po cestě ke konci, před střelbou zastaví nejvýš na 10 s, potom pokračuje.

Po konci mise hra 4 s doběhne, vstup hráče se vypne a otevře se vyhodnocení. V pauze přibude „Ústup z mise“ s potvrzením (klávesa U, podruhé potvrdí).

- [ ] **Step 1: Testy:** zničené stanoviště ukončí misi úspěchem, i když ostatní žijí; hlavní tank za čárou ukončí misi neúspěchem; znehybněný hlavní tank je úspěch; další vlna přijede po vyřazení předchozí i po limitu; `Advance` dojede bez hráče na konec a s hráčem v dohledu střílí a přesto pokračuje; převrácený hlavní tank je úspěch; konec přijde jen jednou, i když ve stejném kroku nastane víc věcí; konec v pauze, v mapě a během opravy nechá čas i kurzor v pořádku; ústup vyžaduje potvrzení.
- [ ] **Step 2: Test ukazatele cíle:** vlevo nahoře cíl mise, u mostu číslo vlny a stav hlavního tanku („ještě nepřijel“, „blíží se“, „znehybněný“).
- [ ] **Step 3:** FAIL. **Step 4:** Implementovat. **Step 5:** PASS. **Step 6:** Commit `Run missions with goals and waves`.

### Task 5: Hrubá mapa a dvě mise

**Files:** Create `AgentScripts/BuildMissionMap.cs`, `Scenes/Mission.unity`, `Data/Missions/*.asset`; Test `PlayMode/MissionMapTests.cs`

Mapa 1200 × 1200 m postupem ze zkušebního bojiště: pole, les z hotových jedlí, kopec s výhledem, vesnice a řeka, kterou tank projede jen po mostě. Řeka je na mapě modrá.

| Mise (Lehká) | Nepřátelé | Průběh |
|---|---|---|
| Najdi a znič | skryté stanoviště, lehké vozidlo na obchůzce | stanoviště náhodně na jednom ze tří míst, start asi 900 m od nich |
| Uzavři průjezd | 1. vlna lehké vozidlo; 2. vlna tank a z dálky zřídka střílející raketové vozidlo; 3. vlna hlavní tank | start u mostu, vlny ze dvou směrů, na přejetí má hlavní tank asi 2 minuty |

- [ ] **Step 1: Testy:** ke každému místu stanoviště vede cesta i s dostřelem; řeku nejde přejet mimo most a hráč v ní nemůže uvíznout; bezpečná trasa je delší než přímá a do 500 m od stanoviště na ní hráče nikdo nevidí; všechny cesty vln vedou přes most a hlavní tank dojede bez hráče za čáru; na startu hráče nikdo nevidí; obě mise jdou dokončit základní průbojnou municí (výpočet jako v etapě 3).
- [ ] **Step 2:** FAIL. **Step 3:** Sestavit. **Step 4:** PASS, snímky mapy zkontrolovat. **Step 5:** Commit `Add rough mission map and two missions`.

### Task 6: Menu, základna a vyhodnocení

Podoba: [základna](../../etapa-4-smycka/zakladna-navrh.png), [vyhodnocení](../../etapa-4-smycka/vyhodnoceni-navrh.png). Schvaluje se spolu s tímto plánem.

**Files:** Create `UI/Screens/*.cs`, `AgentScripts/BuildBaseScene.cs`, `Scenes/Base.unity`; Modify `ConfigureBuild.cs`, `texts.csv`; Test `PlayMode/ScreensTests.cs`

Obrazovky: menu (Pokračovat, Nová hra, Zkušební bojiště, Konec), základna (dvě karty misí, stav tanku, oprava, munice), zadání mise (cíl, tři krátké rady, Vyrazit), vyhodnocení (výsledek a důvod, rada, odměna, seznam poškození, Zpět na základnu, Zkusit znovu). Pokračovat funguje jen do vypnutí hry; Nová hra se před smazáním postupu zeptá.

- [ ] **Step 1: Testy kliknutím simulované myši:** celý okruh menu, základna, zadání, mise, neúspěch, vyhodnocení, nouzová oprava, mise znovu; totéž s úspěchem a běžnou opravou; „Vyrazit“ s neopraveným tankem nejde a karta říká proč; dvojklik na opravu ani na odchod z vyhodnocení nic nezdvojí; po neúspěchu je vidět důvod i rada; zkušební bojiště má dál výběr sestav a z pauzy se jde vrátit do menu; obrazovky se vejdou v 1280 × 720, 1920 × 1080 a 2560 × 1080.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS. **Step 5:** Snímky všech obrazovek porovnat s návrhem. **Step 6:** Commit `Add menu, base and debriefing`.

### Task 7: Navigátor nabízí bezpečnou trasu

**Files:** Create `RouteOffer.cs`; Modify `MapView.cs`, `TankInput.cs`, `TankControls.inputactions` (mapa: G), `texts.csv`; Test `PlayMode/RouteOfferTests.cs`

- [ ] **Step 1: Testy:** v misi Najdi a znič je na mapě přerušovaně bezpečná trasa k oblasti cíle a hláška „Navigátor navrhuje bezpečnou trasu, v mapě ji G přijme“; G ji převezme jako běžnou trasu; vlastní bod trasy nabídku schová a smazání trasy ji vrátí; nabídka nikdy neukazuje přesné místo stanoviště; bez nabídky klávesa nic nedělá.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS. **Step 5:** Commit `Let the navigator offer a safe route`.

### Task 8: Záznam zkoušky, sestavení a návod

**Files:** Create `PlayLog.cs`, `docs/etapa-4-smycka/zkouska.md`; Modify `Benchmark.cs`, `BuildPlayer.cs`; Test `EditMode/PlayLogTests.cs`

Záznam je prostý text ve složce hry `Zaznamy/`, nikam se neposílá. Obsahuje časy, přepnutí rolí, zásahy, opravy, konec mise a důvod, útratu. Neobsahuje jméno hráče ani údaje o počítači.

- [ ] **Step 1: Testy:** pořadí a tvar řádků; souhrn „čas v rolích“; nemožnost zapsat soubor hru nezastaví.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS.
- [ ] **Step 5:** Automatická posádka odehraje každou misi třikrát: každá skončí výsledkem do 15 minut herního času, bez výjimky. Délku a výsledky zapsat do `zkouska.md`.
- [ ] **Step 6:** Celé sady testů, sestavení `Builds/Etapa4/TankDestroyer.exe`, spuštění s `-benchmark`: průměr i nejhorší 1 % nad 60 fps, konec s kódem 0, žádná výjimka.
- [ ] **Step 7:** `zkouska.md` ve dvou částech. Pro pozorovatele: nevysvětlovat, jen sledovat, potom se zeptat: Kdo právě řídil? Proč automat nestřílel? Proč mise skončila? Jak jsi znovu vyjel/a s nulou na účtu? Přepnul/a ses na navigátora sám/sama, a proč? Pro hráče: jediná věta „Zahraj si dvě mise“.
- [ ] **Step 8:** Commit `Finish stage 4 build`.

## Po etapě

Zkoušku potřebuje aspoň jeden člověk, který hru nezná. Etapa 5 nezačne, dokud nebudou odpovědi na otázky z části 16 návrhu.
