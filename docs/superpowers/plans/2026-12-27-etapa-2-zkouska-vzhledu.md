# Etapa 2: Zkouška vzhledu. Plán prací

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tři snímky ze hry (celek, detail, pohled řidiče) s realistickým tankem v kousku krajiny, podle kterých zadavatel rozhodne, jestli model stačí.

**Architecture:** Tank se modeluje v Blenderu jako sada pojmenovaných částí, které odpovídají zónám pancíře a prefabu z etapy 1. Do Unity jde jako FBX a nahradí jen vzhled, ne fyziku. Krajina 200 × 200 m je samostatná scéna.

**Tech Stack:** Blender 5.3 přes Blender MCP, Unity 6000.7.1f1 s URP 17.7, CC0 povrchy z Poly Haven a ambientCG.

**Spec:** `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md` (části 5, 10, 12)

**Souběh s etapou 1:** potřebuje z ní jen rozměry a názvy částí (etapa 1, úkol 5). Úkoly 1 až 4 nesahají na žádný soubor etapy 1. Úkol 5 začne až po dokončení úkolu 7 etapy 1. Obě etapy sdílejí větev `etapy-1-2`, protože Unity Editor má otevřenou jednu složku.

## Global Constraints

- Realistické prostředí ve směru World of Tanks, žádné „low poly“.
- Vozidlo je fiktivní moderní tank, bez skutečných znaků.
- Povrchy pocházejí z CC0 zdrojů. Každé stahování se předem ohlásí se zdrojem a velikostí a zadavatel ho odsouhlasí. Původ se zapisuje do `Assets/CREDITS.md`.
- Rozměry: korba 7,0 × 3,6 m, světlá výška 0,45 m, celková výška 2,5 m, 7 kol na stranu o poloměru 0,35 m, vpřed +Z v Unity, počátek na zemi uprostřed.
- 60 snímků za sekundu v 1080p na RTX 3070 s 8 GB paměti.
- Binární soubory jdou do Git LFS. Commity končí `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.

**Potřebuji od zadavatele:** spuštěný Blender se zapnutým MCP serverem (úkol 1), souhlas se stahováním (úkol 3), rozhodnutí (úkol 6).

## Review Focus

1. Model je v Unity pootočený nebo stokrát menší: kontrola rozměrů a osy po importu. (Úkol 5)
2. Otočení věže nebo zdvih kanónu kolem špatného bodu: kontrola otočných bodů a průniků v krajních polohách. (Úkol 2 a 5)
3. Tank vypadá dobře zblízka, ale zdálky bliká nebo ztrácí tvar: snímek ze 150 m. (Úkol 5)
4. Povrch se na krajině viditelně opakuje: kontrola celkového snímku. (Úkol 4)
5. Chybí licence k souboru: každý stažený soubor má řádek v `CREDITS.md`. (Úkol 3)

## Struktura souborů

```
ArtSource/tank.blend                      zdrojový model (LFS), mimo Assets
ArtSource/scripts/check_tank.py           kontrola modelu v Blenderu
Assets/Art/Tank/Tank.fbx, Materials/, Textures/
Assets/Art/Environment/                   povrchy, stromy, tráva, zřícenina
Assets/Art/Scenes/LookTest.unity
Assets/CREDITS.md
docs/etapa-2-vzhled/                      tři snímky a vyhodnocení
```

## Názvy částí tanku

`Hull`, `Turret`, `Gun`, `Muzzle`, `CoaxMuzzle`, `Periscope`, `CameraTarget`, `Wheel_L_01`..`07`, `Wheel_R_01`..`07`, `Sprocket_L`, `Sprocket_R`, `Idler_L`, `Idler_R`, `Track_L`, `Track_R`.
Pancíř: `Armor_HullFront`, `Armor_HullLeft`, `Armor_HullRight`, `Armor_HullRear`, `Armor_HullTop`, `Armor_TurretFront`, `Armor_TurretSides`, `Armor_TurretRear`.
Doplňky: `ERA_*`, `Slat_*`, `APS_L`, `APS_R`, jde je samostatně skrýt.
Hierarchie: `Gun` pod `Turret`, `Turret` pod `Hull`. Otočný bod věže je ve středu věžového věnce, kanónu v ose čepů.

---

### Task 1: Hrubý tvar a směr vzhledu

**Files:** Create: `ArtSource/tank.blend`, `ArtSource/scripts/check_tank.py`, `docs/etapa-2-vzhled/smer.md`

- [ ] **Step 1:** Ověřit spojení s Blenderem (`get_objects_summary`). Když neodpoví, požádat zadavatele o spuštění a zapnutí MCP serveru. Otevřenou scénu zadavatele nepřepisovat, začít v novém souboru.
- [ ] **Step 2:** Do `smer.md` napsat závazný směr: silueta (nízká korba, klínová věž), povrch (olivový matný nátěr, prach dole, odřené hrany, holý kov na pásech), denní doba (pozdní odpoledne), počasí (polojasno), paleta pěti barev s hodnotami.
- [ ] **Step 3:** Napsat `check_tank.py`: selže s výpisem, když chybí název ze seznamu, rozměry se liší o více než 2 %, objekt má neaplikované měřítko, normály míří dovnitř nebo otočný bod věže leží mimo osu X = 0.
- [ ] **Step 4:** Spustit nad prázdnou scénou, očekává se selhání s výpisem chybějících částí.
- [ ] **Step 5:** Vymodelovat hrubé tvary všech částí. Spustit kontrolu, očekává se úspěch.
- [ ] **Step 6:** Vykreslit náhledy zepředu, z boku a ze tří čtvrtin a poslat je zadavateli. Na souhlas s proporcemi se čeká před úkolem 2.
- [ ] **Step 7:** Commit `Add tank blockout`.

### Task 2: Detailní model

**Files:** Modify: `ArtSource/tank.blend`, `ArtSource/scripts/check_tank.py`

- [ ] **Step 1:** Rozšířit kontrolu: celkem 60 až 100 tisíc trojúhelníků bez doplňků; každá část má UV bez překryvů, kromě zrcadlených kol a článků pásů; rozdíl hustoty textury mezi částmi nejvýš 25 %; kanón v polohách −8° a +20° a věž v celé otáčce neprocházejí korbou.
- [ ] **Step 2:** Spustit, očekává se selhání.
- [ ] **Step 3:** Domodelovat: zkosené hrany, sváry, poklopy, výfuk, mřížky motoru, světla, úchyty, lana, blatníky, články pásů, gumové obruče kol, hlaveň s odsavačem, optika, kulomet, bloky ERA, mříže, dva moduly APS.
- [ ] **Step 4:** Spustit kontrolu, očekává se úspěch. Prohlédnout náhledy zblízka ze šesti stran a opravit viditelné chyby.
- [ ] **Step 5:** Commit `Add detailed tank model`.

### Task 3: Povrchy

**Files:** Create: `Assets/Art/Tank/Textures/*`, `Assets/Art/Tank/Materials/*`, `Assets/Art/Environment/*`, `Assets/CREDITS.md`

- [ ] **Step 1:** Vybrat na Poly Haven a ambientCG: lakovaný kov, holý kov, rez, guma, tráva, hlína, bláto, štěrk, skála, cihla, omítka, obloha HDRI, strom, keř. Sestavit tabulku s názvem, odkazem, rozlišením a velikostí.
- [ ] **Step 2:** Předložit tabulku zadavateli a **počkat na výslovný souhlas**. Bez něj se nestahuje.
- [ ] **Step 3:** Stáhnout do nové prázdné složky ve scratchpadu, zkontrolovat typ souborů a do `Assets` zkopírovat jen použité. Každý zapsat do `CREDITS.md` (soubor, autor, odkaz, CC0, datum).
- [ ] **Step 4:** V Blenderu z nich složit a zapéct textury tanku: barva, normály, a společná mapa kovovosti, zastínění a hladkosti pro URP Lit. Korba a věž 4096, kola a pásy 2048.
- [ ] **Step 5:** Kontrola: počet souborů třetích stran v `Assets/Art` se rovná počtu řádků v `CREDITS.md`.
- [ ] **Step 6:** Commit `Add tank and environment materials`.

### Task 4: Kousek krajiny

**Files:** Create: `Assets/Art/Scenes/LookTest.unity`, `AgentScripts/BuildLookTest.cs`

- [ ] **Step 1:** Skriptem `BuildLookTest.Run` sestavit terén 200 × 200 m se čtyřmi povrchy, polní cestou s vyjetými kolejemi, svahem, okrajem lesa, trávou a jednou zřícenou zdí.
- [ ] **Step 2:** Světlo podle `smer.md`: slunce, obloha HDRI, zapečené nepřímé světlo, mlha do dálky, stíny do 150 m se čtyřmi kaskádami, tónování, jemný bloom, zastínění okolím.
- [ ] **Step 3:** Snímky celku a z výšky očí. Opravit viditelné opakování povrchu, přepálené nebo ploché oblasti.
- [ ] **Step 4:** Commit `Add look test environment`.

### Task 5: Tank ve hře

**Files:** Create: `Assets/Art/Tank/Tank.fbx`, `Assets/Game/Prefabs/TankDetailed.prefab`; Test: `Assets/Game/Tests/EditMode/TankModelTests.cs`

**Interfaces:** Consumes: `TankSockets`, `TankChassis`, `TankTurret` z etapy 1. Produces: `TankDetailed.prefab`, který jde ve scéně vyměnit za `TankPlaceholder.prefab`.

- [ ] **Step 1: Testy:** `Detailed_prefab_has_all_named_parts` (seznam výše); `Size_matches_contract` (7,0 × 3,6 m ± 2 %, `Muzzle` má větší Z než `Hull`); `All_sockets_are_assigned`; `Hiding_ERA_and_slats_leaves_no_errors`; `Has_three_lods` (nejhrubší pod 8 tisíc trojúhelníků).
- [ ] **Step 2:** FAIL. **Step 3:** Exportovat FBX, vytvořit prefab, stupně detailu a posun textury pásů podle rychlosti. **Step 4:** PASS.
- [ ] **Step 5:** Spustit testy `TankChassisTests` a `TankTurretTests` i s tímto prefabem. Očekává se PASS.
- [ ] **Step 6:** V LookTest zkontrolovat snímky z 5, 30 a 150 m, věž v krajních polohách a jízdu přes nerovnost. Změřit snímkovou frekvenci v 1080p a zapsat ji.
- [ ] **Step 7:** Commit `Add detailed tank prefab`.

### Task 6: Rozhodnutí

**Files:** Create: `docs/etapa-2-vzhled/celek.png`, `detail.png`, `ridic.png`, `vyhodnoceni.md`

- [ ] **Step 1:** Pořídit tři snímky přímo ze hry v 1920 × 1080, bez dodatečných úprav.
- [ ] **Step 2:** Do `vyhodnoceni.md` napsat upřímné hodnocení: co působí realisticky, co ne, naměřený výkon a tři možnosti: **pokračovat**, **upravit** (s konkrétním seznamem), nebo **hotový model** (dva až tři kandidáti s licencí a cenou; nic se nekupuje ani nestahuje bez souhlasu).
- [ ] **Step 3:** Poslat zadavateli snímky a počkat na rozhodnutí. Etapa 7 bez něj nezačne.
- [ ] **Step 4:** Zapsat rozhodnutí a commit `Record look test decision`.
