# Etapa 6: Výuka a srozumitelnost. Plán prací

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Nový hráč se bez cizí pomoci naučí všechny tři role ve čtyřech krátkých lekcích a hra mu všude řekne, co se děje, proč a kterou klávesou to změní.

**Architecture:** Lekce je `LessonDefinition` (data) s kroky; čistá třída `LessonProgress` v Core rozhoduje, který krok platí a kdy je splněný, `LessonDirector` ve hře jí předkládá skutečný stav a ukazuje nápovědu. Lekce se hrají na mapě misí, aby se ve finálním vzhledu dělala jen jedna mapa. Nastavení má vlastní soubor vedle postupu. Názvy kláves v textech doplňuje `KeyNames` podle skutečného přiřazení.

**Tech Stack:** beze změny (Unity 6000.7.1f1, URP 17.7, Input System, Cinemachine, AI Navigation, uGUI s TextMeshPro, Unity Test Framework). Žádné nové balíčky ani stahování.

**Spec:** `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md`, části 1, 3, 4, 8 (Tutoriál), 9, 16 a 17. Poznatky: `docs/etapa-4-smycka/vysledek-zkousky.md`, `docs/etapa-5-dilna/zpetna-vazba.md`. Obrazovky: `docs/etapa-6-vyuka/{vyuka,napoveda,nastaveni}-navrh.png`.

## Global Constraints

- Platí omezení z plánů etap 1, 3, 4 a 5: české texty jen v `texts.csv`, vyvažovací hodnoty v datech, 60 fps v 1080p na RTX 3070, práce ve větvi v této složce, testy před kódem.
- Výuka není povinná a nic neblokuje. Tank se v ní nepoškodí, zásoby ani peníze se v ní neutratí.
- Každá lekce se vyplatí nejvýš jednou, ať ji hráč dohraje, přeskočí, nebo hru vypne uprostřed.
- Přepnutí role se v hlavních misích nevynucuje. V lekci o něj hra požádá, klávesy ale nikdy nezamyká.
- Uložený postup z etapy 5 musí jít načíst.
- Označování kliknutím do mapy, zkušební bojiště a obtížnosti misí zůstávají beze změny.
- Commity po úkolech, na konci zprávy `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.

**Co etapa 6 záměrně nemá:** zvuky a hlasitost, finální vzhled, úsporný režim obrazu (etapa 7), překlady (až budou texty hotové).

## Rozhodnutí k posouzení

Tato rozhodnutí nejsou v návrhu a schvalují se s plánem.

1. **Jméno.** Lekce se jmenují „Výuka“. „Výcvik“ už v dílně znamená úroveň posádky.
2. **Kde výuka je.** Nová hra začne obrazovkou Výuka, odkud vede tlačítko na základnu i „Přeskočit“. Později je na základně jako tlačítko vedle dílny.
3. **Zkušební bojiště se přesune z hlavního menu do Výuky.** Nováček ho v etapě 4 vybral jako první a prohrál tam. V menu ho nahradí Nastavení.
4. **Odměna 100 za lekci**, přeskočení vyplatí zbytek najednou. Dohromady 400, tedy třetina stupně 2.
5. **V lekci se nedá prohrát.** Když tank přijde o kanón i pohyb, instruktor ho opraví, řekne proč a krok pokračuje.
6. **Zpomalení.** Nová nápověda zpomalí hru na 30 %, dokud hráč něco nestiskne, nejdéle na 4 sekundy. V nastavení jde vypnout.
7. **Rady při hře.** Když se něco stane poprvé (vyřazený pás, vystřílená rezerva, zásah raketou), ukáže se jedna krátká rada. Každá jen jednou na hráče, v boji nejvýš jedna za 20 s. Jdou vypnout.
8. **Klávesy.** Mění se všechny z obrázku, myš a Esc ne. Když je klávesa obsazená ve stejné roli, obě se prohodí a obrazovka to řekne.

## Lekce

| Lekce | Kroky |
|---|---|
| **1. Rozjezd** | 1 nastartuj (X) · 2 jeď branou (W S A D) · 3 zastav v kruhu (brzda) · 4 projeď druhou branou na Výkon (E) · 5 přejdi na Tichý chod (Q) a projeď za hlídkou · 6 přesedni k navigátorovi (3) a sleduj, že tank jede dál sám · 7 vrať se (1) a dojeď do cíle |
| **2. Střelnice** | 1 přesedni ke kanónu (2) a zasaž terč na 200 m · 2 přibliž a zasaž terč na 500 m · 3 střel do čela tanku, střela se zastaví · 4 zasaž mu bok · 5 znič bunkr tříštivou · 6 znič lehké vozidlo kulometem · 7 zasaž jedoucí terč |
| **3. Průzkum** | 1 přesedni k navigátorovi a v mapě zadej trasu · 2 přepni na periskop (Tab) · 3 najdi skryté stanoviště a podrž ho uprostřed · 4 označ ho střelci · 5 povol tříštivou munici (C), když ji střelec nemá · 6 pošli tam řidiče (G) a nech střelce dílo dokončit |
| **4. Pod palbou** | 1 nepřítel střílí zleva: natoč k němu čelo · 2 vyřadil ti pás: oprav ho (R) · 3 zakryj trup za nízkým valem · 4 vyřaď nepřítele libovolnou rolí · 5 na základně: první návštěva dílny se třemi vysvětlivkami |

V lekci 4 má nepřítel střely jen o desetinu silnější, než kolik vydrží bok hráčovy sestavy. Čelo je tedy zastaví a rozdíl je vidět u každé sestavy. Pás v kroku 2 vyřadí skript, ne náhoda.

## Review Focus

1. Hráč udělá krok dřív, než ho lekce chce, přesedne jinam, odjede pryč, nebo zničí cíl jinak: lekce pokračuje a nikdy nečeká na něco, co už nejde splnit. (Úkoly 2 až 4)
2. Hra se vypne uprostřed lekce, nebo se lekce dvakrát rychle dokončí: jedna odměna, tank beze změny. (Úkol 1)
3. Hráč přiřadí klávesu, která už něco dělá, nebo zruší Esc uprostřed přiřazování: žádná akce nezůstane bez klávesy. (Úkol 6)
4. Soubor s nastavením chybí, je poškozený nebo žádá rozlišení, které monitor nemá: hra se spustí s výchozím a postup zůstane. (Úkol 6)
5. Nápověda přijde během pauzy, konce mise, v mapě nebo přes jinou nápovědu: čas hry se po ní vždy vrátí a nic nezakryje zaměřovač. (Úkoly 2 a 7)

## Struktura souborů

```
Assets/Game/Core/Campaign/
  LessonDefinition.cs    kroky lekce, start, odměna (data)
  LessonProgress.cs      který krok platí, kdy je hotový, kdy připomenout
Assets/Game/Core/Text/KeyNames.cs     doplní [Engine] v textu za skutečnou klávesu
Assets/Game/Core/Settings/GameSettings.cs   hodnoty, meze, výchozí stav
Assets/Game/Runtime/Campaign/LessonDirector.cs   stav hry pro kroky, cíle, instruktor
Assets/Game/Runtime/Campaign/SettingsFile.cs     nastaveni.json
Assets/Game/Runtime/UI/HintPanel.cs, Tooltip.cs, FirstTimeTips.cs
Assets/Game/Runtime/UI/Screens/{LessonsScreen,SettingsScreen}.cs
AgentScripts/BuildLessons.cs          čtyři lekce na mapě misí
Assets/Game/Data/Lessons/*.asset
```

---

### Task 1: Výuka v kampani a v uloženém postupu

**Files:** Create `Core/Campaign/LessonDefinition.cs`; Modify `CampaignState.cs`, `SaveData.cs`, `GameSession.cs`; Test `EditMode/LessonCampaignTests.cs`, `PlayMode/SaveTests.cs`

**Interfaces:** Produces `CampaignState.{IsLessonDone(string), FinishLesson(string, int), SkipLessons(IEnumerable<(string key, int reward)>) -> int}`, `SaveData.Lessons : string[]`, `GameSession.{Lesson, StartLesson(LessonDefinition), FinishLesson()}`.

- [ ] Testy: první dokončení přičte 100 a uloží se hned; druhé nic; přeskočení po dvou lekcích vyplatí 200 a potom 0; `Tank`, zásoby, `LastResult` a sestava se lekcí nezmění ani s poškozeným tankem; lekce jde spustit i s neopraveným tankem a s prázdným účtem; soubor z etapy 5 bez `Lessons` se načte a lekce jsou nesplněné; vypnutí uprostřed lekce není ústup z mise.
- [ ] Implementace, sada zelená, commit.

### Task 2: Kroky lekce a panel s nápovědou

**Files:** Create `Core/Campaign/LessonProgress.cs`, `Core/Text/KeyNames.cs`, `Runtime/Campaign/LessonDirector.cs`, `Runtime/UI/HintPanel.cs`; Modify `TextTable.cs`, `MissionDirector.cs`, `ObjectiveBar.cs`, `PauseController.cs`; Test `EditMode/LessonProgressTests.cs`, `KeyNamesTests.cs`, `PlayMode/LessonTests.cs`

**Interfaces:** Produces `LessonProgress.{Step, Count, Finished, Tick(float dt, Func<LessonGoal, bool> done) -> bool changed, Remind}`, `enum LessonGoal`, `KeyNames.Fill(string text, Func<string, string> key)`, `HintPanel.{Show(title, lines, keys, step, count), Highlight(RectTransform)}`.

- [ ] Testy pravidel: kroky jdou popořadě; krok splněný předem se přeskočí v témže okamžiku; po 25 s bez postupu připomenutí; po posledním kroku konec právě jednou; `[Engine]` v textu se nahradí klávesou, neznámá značka test shodí.
- [ ] Testy ve hře: nová nápověda zpomalí čas na 0,3 a stisk nebo 4 s ho vrátí; pauza a konec během zpomalení vrátí 1; panel nezakrývá střed obrazu ani siluetu tanku v 16:9, 16:10 a 21:9; zvýrazněný je správný prvek; bezbranný tank instruktor opraví.
- [ ] Implementace, sada zelená, commit.

### Task 3: Lekce Rozjezd a Střelnice

**Files:** Create `AgentScripts/BuildLessons.cs`, `Data/Lessons/{Drive,Shoot}.asset`, prefab brány a terče; Test `PlayMode/LessonPlaythroughTests.cs`

- [ ] Testy: automat s klávesami a myší projde každou lekci do konce; hráč, který krok 3 střelnice splní zásahem boku, nezůstane stát; terč zničený předčasně se vrátí; hlídka v kroku 5 nikdy nestřílí ostrými.
- [ ] Implementace, sada zelená, snímky, commit.

### Task 4: Lekce Průzkum a Pod palbou

**Files:** Create `Data/Lessons/{Scout,UnderFire}.asset`; Modify `BuildLessons.cs`, `LessonDirector.cs`; Test `PlayMode/LessonPlaythroughTests.cs`

- [ ] Testy: průchod oběma lekcemi; stanoviště označené v mapě místo periskopu lekci také posune; síla střel leží u každého materiálu a každé tloušťky mezi bokem a čelem; pás se opraví a lekce pokračuje; nepřítele jde vyřadit z místa střelce i navigátora.
- [ ] Implementace, sada zelená, snímky, commit.

### Task 5: Obrazovka Výuka, nová hra a první návštěva dílny

**Files:** Create `UI/Screens/LessonsScreen.cs`; Modify `BaseScreens.cs`, `BaseScreen.cs`, `MenuScreen.cs`, `WorkshopScreen.cs`, `BuildBaseScene.cs`; Test `PlayMode/ScreensTests.cs`

- [ ] Testy: Nová hra otevře Výuku; další nesplněná lekce je zvýrazněná; přeskočení se zeptá a vyplatí jen zbytek; zkušební bojiště odtud jde spustit a vrátí se sem; po lekci 4 se dílna otevře se třemi vysvětlivkami (oprava, sestava, nosnost), jen jednou; všechno jde ovládat myší.
- [ ] Implementace, snímky, sada zelená, commit.

### Task 6: Nastavení a změna kláves

**Files:** Create `Core/Settings/GameSettings.cs`, `Runtime/Campaign/SettingsFile.cs`, `UI/Screens/SettingsScreen.cs`; Modify `TankInput.cs`, `CameraRig.cs`, `PauseScreen.cs`, `MenuScreen.cs`; Test `EditMode/GameSettingsTests.cs`, `PlayMode/SettingsTests.cs`

Obsah: citlivost rozhlížení a zaměřovače 20 až 300 %, obrácený svislý směr; rozlišení, celá obrazovka nebo okno, svislá synchronizace; rady při hře, vysvětlivky u myši, zpomalení při nápovědě.

- [ ] Testy: hodnoty mimo meze se srovnají; poškozený soubor znamená výchozí nastavení a odložený soubor; změněná klávesa funguje hned, po restartu i v nápovědách; obsazená klávesa se prohodí; Esc přiřazování zruší; tatáž obrazovka jde otevřít z menu i z pauzy a z pauzy se vrací do pauzy; změna rozlišení se po 10 s bez potvrzení vrátí.
- [ ] Implementace, snímky, sada zelená, commit.

### Task 7: Vysvětlivky, rady a jasnější hlášky

**Files:** Create `UI/Tooltip.cs`, `UI/FirstTimeTips.cs`; Modify `Hud.cs`, `CrewStatus.cs`, `TankCrew.cs`, `BaseScreen.cs`, `WorkshopTabs.cs`, `texts.csv`; Test `PlayMode/TooltipTests.cs`, `TipsTests.cs`, `EditMode/CrewStatusTests.cs`

- [ ] Vysvětlivky po 0,4 s u myši: základna, dílna, a při volném kurzoru i role, režim palby, munice a silueta tanku. Nikdy nepřesáhnou okraj obrazovky.
- [ ] Rady poprvé: vyřazený pás, vyřazený motor, sady došly, opravu zdržují průrazy, střelec šetří rezervu, palba na nepoužitelný pancíř, raketa, spotřebované reaktivní bloky, přehřátý motor, hlavni brání překážka.
- [ ] Hlášky z hraní: místo „Nic není vyřazené“ říct, co opravit nejde a proč (sklad munice, jen poškozené části); „Průraz zdržel opravu“ jednou, dál to drží řádek řidiče „Oprava motoru 25 s, zdržují ji průrazy“ (v poslední obraně mostu zaznělo 26krát); důležitou hlášku 2 s nepřepíše méně důležitá; zadání mostu a Pronásledování na Střední a Těžké odpovídá novému chování nepřátel.
- [ ] Testy na každou položku, sada zelená, commit.

### Task 8: Měření, sestavení, zkouška

**Files:** Create `docs/etapa-6-vyuka/{zkouska,rozhodnuti}.md`; Modify `BuildPlayer.cs`, `PlayLog.cs`, `SimulateCampaign.cs`

- [ ] Záznam píše začátek a konec kroků, připomenutí, rady a změny nastavení.
- [ ] Ekonomika s odměnou 400 navíc: průměrný hráč má stupeň 2 nejvýš o jednu misi dřív.
- [ ] Nezávislá kontrola celé etapy, opravy, plné testy, sestavení `Builds/Etapa6`, měření výkonu. Postup z etapy 5 se ve hře sám načte.
- [ ] Zkouška pro nováčka: jediná věta „Zahraj si výuku a pak jednu misi.“

## Po etapě

Podle zkoušky s nováčkem se upraví texty, potom se plánuje etapa 7: finální vzhled, zvuk a úsporný režim.
