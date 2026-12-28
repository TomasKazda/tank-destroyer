# Etapa 5: Mise a dílna. Plán prací

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tři mise ve třech obtížnostech, dílna, kde peníze znatelně změní tank i posádku, a postup, který přežije vypnutí hry.

**Architecture:** Co hráč vlastní a co má nasazené, drží čistá třída `Garage` v `TankDestroyer.Core`. `CampaignState` ji spojuje s penězi, splněnými úkoly a poškozením a umí se převést na `SaveData`. Mise se do bitvy dostane jako `MissionDefinition` a obtížnost, `Loadout` přenese sestavu, stupeň a výcvik na tank. Obrazovky zůstávají uGUI ovládané myší.

**Tech Stack:** beze změny (Unity 6000.7.1f1, URP 17.7, Input System, Cinemachine, AI Navigation, uGUI s TextMeshPro, Unity Test Framework). Žádné nové balíčky ani stahování.

**Spec:** `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md`, hlavně části 5, 8, 9, 13 a 16. Poznatky ze zkoušky: `docs/etapa-4-smycka/vysledek-zkousky.md`.

## Global Constraints

- Platí omezení z plánů etap 1, 3 a 4: české texty jen v `texts.csv`, vyvažovací hodnoty v datech, 60 fps v 1080p na RTX 3070, práce ve větvi v této složce, testy před kódem.
- Z žádného stavu hry se nelze dostat do slepé uličky.
- Dva neúspěchy za sebou nestojí víc než jedna splněná mise téže obtížnosti. Oprava po úspěchu nikdy nepřesáhne 40 % odměny, po neúspěchu 20 %.
- Nejdřív oprava, potom nákupy. Koupené věci hráči zůstávají a sestavu mění zdarma.
- Přepnutí role se nikdy nevynucuje. Automatická posádka zůstává použitelná, nesmí být schválně hloupá.
- Lehká obtížnost zůstává tak snadná, jak ji zahrál nováček.
- Označování kliknutím do mapy a zkušební bojiště zůstávají beze změny.
- Commity po úkolech, na konci zprávy `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.

**Co etapa 5 záměrně nemá:** výukové mise a jejich odměny, tooltipy, nastavení a změnu kláves (etapa 6), finální mapu, modely, zvuky (etapa 7).

## Rozhodnutí k posouzení

Tato rozhodnutí nejsou v návrhu a schvalují se s plánem.

1. **Co hráč umí líp než automat.** Automatický střelec míří na střed cíle, hráč si vybere pás, věž nebo bok. Automatický řidič 1. úrovně jede na 65 % rychlosti, hráč na 100 %. Na Lehké to nevadí. Střední a Těžká mají silnější čelo nepřátel a rychlejší cíl, takže se to vyplatí. Výcvik rozdíl zmenšuje, takže kdo chce velet z místa navigátora, může si to koupit.
2. **Průraz opotřebí zónu** dvakrát víc než zastavená střela, i když nezasáhne žádnou část.
3. **Ceny:**

| Položka | Cena |
|---|---|
| Stupeň 2 / 3 / 4 | 1200 / 1800 / 2400, návrat za 40 % |
| Slitina / kompozit | 400 / 900 |
| Tloušťka 2 a 3: čelo, čelo věže | 240, 210 |
| Tloušťka 2 a 3: boky, střecha, bok věže | 120 |
| Tloušťka 2 a 3: záď, záď věže | 90 |
| ERA na zónu / mříž na zónu | 200 / 120 |
| Maskování / APS | 250 / 600 |
| Výcvik role na úroveň 2 / 3 | 500 / 900, u střelce s přiblížením 4× / 8× |

Odměny jsou 1000 / 1500 / 2200, všech devět úkolů napoprvé vynese 14 100. Všechno dohromady stojí víc, takže si hráč vybírá.

4. **Stupně** zvyšují nosnost (22 / 30 / 36 / 44 t), výkon motoru (1 / 1,08 / 1,16 / 1,25) a průraznost kanónu (1 / 1,1 / 1,2 / 1,3).

## Review Focus

1. Uložený soubor je poškozený, z novější verze nebo nejde zapsat: hra se spustí, řekne, co se stalo, a starý soubor nesmaže. (Úkol 4)
2. Hra se vypne uprostřed mise nebo nákupu: žádná ztracená ani zdvojená platba, rozehraná mise se počítá jako ústup. (Úkol 4)
3. Downgrade s libovolnou sestavou, prázdným účtem a zničeným tankem: vždy platná sestava a hratelná Lehká. (Úkol 3)
4. Hráč klikne na zamčenou obtížnost, koupí dvakrát za sebou nebo složí přetížený tank: nic se nestane a obrazovka řekne proč. (Úkoly 3 a 8)
5. Prchající vozidlo uvízne, převrátí se nebo mu hráč zablokuje cestu: mise jde vždy dohrát. (Úkol 7)

## Struktura souborů

```
Assets/Game/Core/Campaign/
  Difficulty.cs          enum a to, co se podle něj mění
  Garage.cs              co hráč vlastní, stupeň, sestava, výcvik, sklad, downgrade
  GarageRules.cs         ceny a účinky stupňů (data)
  SaveData.cs            tvar uloženého postupu a převod z a do CampaignState
Assets/Game/Runtime/Campaign/
  SaveFile.cs            čtení a bezpečný zápis na disk
  Loadout.cs             nasadí sestavu, stupeň a výcvik na tank
  PursuitWatch.cs        úseky prchajícího vozidla
Assets/Game/Runtime/UI/Screens/
  WorkshopScreen.cs, WorkshopArmor.cs, WorkshopExtras.cs, WorkshopCrew.cs, WorkshopVehicle.cs
Assets/Game/Data/GarageRules.asset, Data/Missions/Pursuit.asset
AgentScripts/PlayMissions.cs     automatická posádka odehraje mise a změří je
AgentScripts/SimulateCampaign.cs náhodné průchody ekonomikou
```

---

### Task 1: Průraz něco stojí a mise se dají měřit

**Files:** Modify `Core/Combat/ArmorState.cs`, `CombatRules.cs`; Create `AgentScripts/PlayMissions.cs`, `Tests/PlayMode/MissionPlaythrough.cs` (kategorie `Measure`, mimo běžnou sadu); Test `EditMode/ArmorTests.cs`

**Interfaces — Produces:** `CombatRules.PenetrationWear = 2` (násobek `WearPerHit`); `PlayMissions.Run` zapíše `Temp/missions.txt`: mise, obtížnost, výsledek, čas, zásahy, průrazy, cena opravy.

- [ ] **Step 1: Testy:** průraz oceli sníží zónu o 10 %, zastavená střela dál o 5 %, odraz o nic; dolní mez opotřebení platí; tank po jednom průrazu bez zasažené části potřebuje opravu.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS. **Step 5:** Změřit obě dnešní mise, výsledek je výchozí bod pro úkol 6. **Step 6:** Commit `Let penetrations wear the armor and measure missions`.

### Task 2: Obtížnosti a odemykání

**Files:** Create `Difficulty.cs`; Modify `MissionDefinition.cs`, `CampaignState.cs`, `GameSession.cs`, `MissionDirector.cs`, `BuildMissionMap.cs`; Test `EditMode/CampaignTests.cs`

**Interfaces — Produces:**

```csharp
public enum Difficulty { Easy, Medium, Hard }
[Serializable] public sealed class DifficultySetup { public EnemyGroup[] Enemies; public int Reward; public float WaveTimeout = 150; public float EnemyPenetration = 1; public int EnemyArmorLevel = 1; }
// MissionDefinition: public DifficultySetup[] Setups; public DifficultySetup At(Difficulty difficulty);
// CampaignState: bool IsDone(MissionDefinition, Difficulty); bool IsUnlocked(MissionDefinition, Difficulty); int RewardFor(MissionDefinition, Difficulty);
// GameSession: static Difficulty Difficulty; static void StartMission(MissionDefinition, Difficulty);
```

- [ ] **Step 1: Testy:** Lehká je odemčená u všech misí, Střední až po splnění Lehké téže mise, Těžká po Střední; neúspěch ani ústup neodemkne nic; první splnění vyplatí 1000 / 1500 / 2200, opakované polovinu, a to pro každou obtížnost zvlášť; spustit zamčenou nejde; dnešní dvě mise se na Lehké chovají stejně jako dřív.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS. **Step 5:** Commit `Add difficulties and unlocking`.

### Task 3: Garáž: vlastnictví, stupně, downgrade

**Files:** Create `Garage.cs`, `GarageRules.cs`, `Data/GarageRules.asset`; Modify `CampaignState.cs`, `Economy.cs`; Test `EditMode/GarageTests.cs`

**Interfaces — Produces:**

```csharp
public enum BuyResult { Ok, NoMoney, RepairFirst, LevelTooLow, AlreadyOwned }
public sealed class Garage {
    public int Level { get; } public int HighestLevel { get; } public VehicleBuild Build { get; } public int[] Training { get; }  // podle CrewRole, 1 až 3
    public bool Owns(ArmorMaterial material); public int OwnedThickness(ArmorZone zone); public bool OwnsEra(ArmorZone zone); public bool OwnsSlats(ArmorZone zone); public bool OwnsAps { get; } public bool OwnsCamouflage { get; }
    public bool TryUse(VehicleBuild build);               // false = nevlastní, nedovoluje stupeň, nebo neunese
    public IReadOnlyList<string> Downgrade();             // klíče textů, co se změnilo
    public int LevelPrice { get; } }
// CampaignState: Garage Garage; BuyResult BuyLevel(); BuyResult Buy(Item item); int SellPrice(Item item); bool Sell(Item item);
//                int SafeReserve; bool CanDowngrade; IReadOnlyList<string> RepairByDowngrade();
```

`Item` je hodnota `(ItemKind Kind, int Index)`: stupeň, materiál, tloušťka zóny, ERA, mříž, APS, maskování, výcvik. Prodat jde jen to, co není nasazené a není základní.

- [ ] **Step 1: Testy nákupu:** neopravený tank nic nekoupí; bez peněz se nic nezmění; druhý stejný nákup vrátí `AlreadyOwned` a nic nestojí; kompozit až od stupně 3, ERA od 2, APS od 4; prodej vrací polovinu a neprodá nasazené; doporučená rezerva je dvojnásobek nejdražší opravy po neúspěchu na nejvyšší odemčené obtížnosti.
- [ ] **Step 2: Testy downgradu podle části 9 návrhu:** nabídne se jen, když peníze nestačí a stupeň je vyšší než 1; pořadí odebírání APS, ERA, mříže, maskování, potom tloušťky od zádi po čelo věže; výcvik a peníze zůstanou; po návratu na stupeň je vybavení zpátky ve skladu; návrat stojí 40 %.
- [ ] **Step 3: Test vlastnosti:** 5000 náhodných sestav, stupňů a poškození: po downgradu i po nouzové opravě je sestava platná, unese ji podvozek a `CanStart` je `true`.
- [ ] **Step 4:** FAIL. **Step 5:** Implementovat. **Step 6:** PASS. **Step 7:** Commit `Add garage with levels, purchases and downgrade`.

### Task 4: Ukládání

**Files:** Create `SaveData.cs`, `SaveFile.cs`; Modify `CampaignState.cs`, `GameSession.cs`, `MenuScreen.cs`, `texts.csv`; Test `EditMode/SaveTests.cs`, `PlayMode/ScreensTests.cs`

**Interfaces — Produces:**

```csharp
[Serializable] public sealed class SaveData { public const int Current = 1; public int Version; /* peníze, splněné úkoly, garáž, poškození, rozehraná mise */ }
public enum LoadResult { Nothing, Ok, FromBackup, Damaged, Newer }
public static class SaveFile { public static string Folder { get; set; }  // Application.persistentDataPath, v testech dočasná složka
    public static LoadResult Load(out SaveData data); public static bool Save(SaveData data); public static void Erase(); }
```

Jeden profil v JSON. Zapisuje se do dočasného souboru, starý se stane zálohou a nový ho nahradí. Ukládá se po misi, po každé změně na základně a při vyražení. Uložená rozehraná mise se při načtení vyhodnotí jako ústup se stavem tanku z vyražení.

- [ ] **Step 1: Testy:** uložený a načtený postup je shodný pro 500 náhodných stavů; uříznutý soubor se načte ze zálohy; obojí poškozené vrátí `Damaged` a soubory zůstanou; novější verze vrátí `Newer`, nic nepřepíše a hra to oznámí; nezapisovatelná složka vrátí `false` a hra běží dál s upozorněním; vypnutí uprostřed mise se po načtení počítá jednou jako ústup.
- [ ] **Step 2: Test obrazovek:** po restartu hry je „Pokračovat“ aktivní a základna stejná; „Nová hra“ se zeptá i na uložený postup; otázka při ukončení o ztrátě postupu zmizí.
- [ ] **Step 3:** FAIL. **Step 4:** Implementovat. **Step 5:** PASS. **Step 6:** Commit `Save progress safely`.

### Task 5: Sestava a výcvik v bitvě

**Files:** Create `Loadout.cs`; Modify `CrewStation.cs` (vlastní kopie `CrewSkills`), `VehicleHealth.cs`, `TankTurret.cs`, `TankChassis.cs`, `MissionDirector.cs`; Test `PlayMode/LoadoutTests.cs`

**Interfaces — Produces:** `Loadout.Apply(VehicleHealth tank, Garage garage, VehicleCondition condition, GarageRules rules)`.

- [ ] **Step 1: Testy:** pancíř, doplňky a hmotnost odpovídají garáži; stupeň 2 zvedne výkon o 8 % a průraznost o 10 % a zpřístupní elektrický pohon, stupeň 1 ho nemá; výcvik mění rychlost řidiče, rozptyl a prodlevu střelce, přiblížení 4× a 8× a dohled navigátora na 450 / 540 / 630 m; soubor `CrewSkills.asset` se za hry nezmění; ERA a APS jsou po opravě nové; zkušební bojiště garáž ignoruje.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS. **Step 5:** Commit `Bring the chosen build and crew into the mission`.

### Task 6: Střední a Těžká a důvod měnit roli

**Files:** Modify `BuildMissionMap.cs`, `BuildEnemies.cs`, `EnemyDriver.cs`, `Data/Missions/*.asset`; Test `PlayMode/MissionMapTests.cs`, `PlayMode/RoleValueTests.cs`

| Mise | Střední | Těžká |
|---|---|---|
| Najdi a znič | stanoviště, lehké vozidlo, jeden tank; střely 150 mm | navíc druhý tank a raketové vozidlo; 180 mm, čela na úrovni 3 |
| Uzavři průjezd | 2. vlna dva tanky, raketové vozidlo nabíjí běžně, hlavní tank má čelo 170 mm | 3. vlna s doprovodným tankem, hlavní tank s čelem 220 mm a ERA na čele |

Od Střední nepřátelský tank, kterého dvakrát zasáhnou, zajede za nejbližší kryt a střílí odtud.

- [ ] **Step 1: Testy ceny role** (stejný nepřítel, stejné místo): na čelo hlavního tanku ze Střední automatický střelec 1. úrovně nestačí šesti průbojnými, hráč ho dvěma zásahy do pásu znehybní; hráč na místě řidiče ujede 400 m aspoň o třetinu rychleji než řidič 1. úrovně, proti 3. úrovni je rozdíl do 15 %.
- [ ] **Step 2: Testy map:** každá trojice cest a míst projde testy z etapy 4; po dvou zásazích nepřítel stojí do 40 s v krytu a dál střílí; každý úkol jde dokončit základní průbojnou municí.
- [ ] **Step 3:** FAIL. **Step 4:** Implementovat. **Step 5:** PASS.
- [ ] **Step 6: Měření** `PlayMissions`: automat bez pomoci hráče, základní tank, každý úkol čtyřikrát. Cíl: Lehká aspoň 3 ze 4, Střední 1 až 3 ze 4, Těžká nejvýš 1 ze 4; se stupněm 3 a výcvikem 2 Těžká aspoň 2 ze 4. Hodnoty v datech upravit, výsledek zapsat do `docs/etapa-5-dilna/mereni.md`.
- [ ] **Step 7:** Commit `Add medium and hard missions`.

### Task 7: Pronásledování

**Files:** Create `PursuitWatch.cs`, `Data/Missions/Pursuit.asset`; Modify `MissionRules.cs`, `MissionDirector.cs`, `EnemySpec.cs` (`EnemyStyle.Flee`), `EnemyDriver.cs`, `ObjectiveBar.cs`, `MapPainter.cs`, `BuildMissionMap.cs`, `texts.csv`; Test `EditMode/MissionRulesTests.cs`, `PlayMode/PursuitTests.cs`

**Interfaces — Produces:** `MissionGoal.Pursuit`, `MissionEnd.TargetEscaped`; `PursuitWatch.Leg` (1 až 3), `PursuitWatch.Escaped`.

Cíl je velitelské vozidlo na podvozku raketového vozidla, bez zbraně. Jede po cestách ve třech úsecích a mezi nimi 40 s stojí u doprovodu. Mapa ukazuje, kterou cestou odjelo, ne kde právě je. Průměrná rychlost je na Lehké 45 %, na Střední 60 % a na Těžké 70 % rychlosti hráčova tanku. Doprovod: Lehká jedno lehké vozidlo; Střední lehké vozidlo a tank; Těžká dva tanky a raketové vozidlo.

- [ ] **Step 1: Testy pravidel:** vyřazení nebo znehybnění cíle je úspěch; opuštění mapy je neúspěch s radou; vyřazený doprovod úspěch není; motor vyřazený bez sady je neúspěch.
- [ ] **Step 2: Testy ve scéně:** cíl objede všechny tři úseky a odjede; řidič 1. úrovně po zkratce dorazí ke druhému zastavení včas; zablokovaná cesta ho donutí objet; převrácení je úspěch; uvíznutí na 60 s se počítá jako znehybnění.
- [ ] **Step 3:** FAIL. **Step 4:** Implementovat. **Step 5:** PASS. **Step 6:** Změřit jako v úkolu 6. **Step 7:** Commit `Add the pursuit mission`.

### Task 8: Základna a dílna

Podoba: [základna](../../etapa-5-dilna/zakladna-navrh.png), [dílna](../../etapa-5-dilna/dilna-navrh.png). Schvaluje se spolu s tímto plánem.

**Files:** Create `Workshop*.cs`; Modify `BaseScreen.cs`, `BaseScreens.cs` (`Page.Workshop`, `Page.DowngradeQuestion`), `DebriefScreen.cs`, `BriefingScreen.cs`, `TankPicture.cs` (klikatelné zóny), `BuildBaseScene.cs`, `texts.csv`; Test `PlayMode/WorkshopTests.cs`, `ScreensTests.cs`

Čtyři záložky: Pancíř, Doplňky, Posádka, Vozidlo. Vpravo vždy obrázek tanku a srovnání „teď a po nákupu“: hmotnost, nosnost, rychlost a u zóny tloušťka. Pod ním věty, co změna znamená proti nepřátelům nejvyšší odemčené obtížnosti; počítá je `ArmorState`, ne ručně psaný text. Neplatná volba jde vybrat, ale ne potvrdit, a tlačítko říká proč. Vyhodnocení a základna nabídnou opravu za downgrade, když peníze nestačí, a ukážou, co se odloží do skladu.

- [ ] **Step 1: Testy myší:** celý okruh mise, oprava, nákup, nasazení, druhá mise s novou sestavou; dvojklik koupí jednou; nákup pod doporučenou rezervu se zeptá, ale dovolí; přetížená sestava nejde potvrdit; zamčená obtížnost jen vysvětlí proč; downgrade se nejdřív zeptá a ukáže změny; věty o boji odpovídají výsledku `ArmorState` pro všechny materiály a tloušťky; všechno se vejde v 1280 × 720, 1920 × 1080 a 2560 × 1080.
- [ ] **Step 2:** FAIL. **Step 3:** Implementovat. **Step 4:** PASS. **Step 5:** Snímky porovnat s návrhem. **Step 6:** Commit `Add the workshop and three missions to the base`.

### Task 9: Ekonomika, záznam, sestavení

**Files:** Create `AgentScripts/SimulateCampaign.cs`, `docs/etapa-5-dilna/zkouska.md`, `rozhodnuti.md`; Modify `PlayLogBook.cs`, `Benchmark.cs`, `BuildPlayer.cs` (`Builds/Etapa5`); Test `EditMode/PlayLogTests.cs`, `CampaignTests.cs`

- [ ] **Step 1: Test:** pro všechny obtížnosti platí, že dva neúspěchy nestojí víc než jedna odměna a návrat na stupeň stojí víc než oprava, které se hráč vyhnul.
- [ ] **Step 2: Simulace** 20 000 průchodů pro slabšího, průměrného a dobrého hráče: počet misí do stupně 4, počet downgradů, peníze na konci. Cíl: průměrný hráč dosáhne stupně 3 po 7 až 10 misích a downgrade ho potká nejvýš jednou.
- [ ] **Step 3:** Záznam doplnit o obtížnost, sestavu, nákupy a **podíl času v rolích po misích**.
- [ ] **Step 4:** Celé sady testů, sestavení `Builds/Etapa5/TankDestroyer.exe`, spuštění s `-benchmark` nad 60 fps, konec s kódem 0, žádná výjimka. Postup se uloží a po novém spuštění načte přímo v sestavené hře.
- [ ] **Step 5:** `zkouska.md`: hrají se aspoň tři mise na Střední a jeden nákup. Otázky: Kdy ses přepnul/a na jiné místo a proč? Co sis koupil/a jako první a bylo to v boji znát? Hrály se dvě sestavy jinak? Co by ses bál/a zkusit? Cíl ze záznamu: na Střední nejvýš 80 % času v jedné roli.
- [ ] **Step 6:** Nezávislá kontrola celé větve, opravy, commit `Finish stage 5 build`.

## Po etapě

Zkouška podle `docs/etapa-5-dilna/zkouska.md`, nejlépe zadavatel a jeden další hráč. Jednou schválně prohrát s prázdným účtem, protože tuto otázku zkouška etapy 4 nezodpověděla. Etapa 6 (tutoriál a srozumitelnost) vychází z odpovědí.
