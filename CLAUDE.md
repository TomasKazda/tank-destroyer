# Tank Destroyer

Hra v Unity 3D pro jednoho hráče. Hráč střídá role řidiče, střelce a navigátora jednoho tanku, ostatní role hraje počítač. Hra má ukázat, co zvládne Claude Code, a lidé ji hrají sami bez výkladu. Přednost proto má srozumitelnost a odolnost proti chybám.

Unity 6000.7.1f1, URP, Input System, Cinemachine 3, AI Navigation, uGUI s TextMesh Pro. Sestavuje se pro Windows 64bit (Mono).

## Kde co je

| Složka | Obsah |
|---|---|
| `Assets/Game/Core` | Pravidla a výpočty: průraz, poškození, peníze, povely, texty. Bez scény. |
| `Assets/Game/Runtime` | Hra ve scéně: vozidla, posádka, boj, mise, obrazovky, zvuk, efekty. |
| `Assets/Game/Editor`, `AgentScripts` | Skripty, které staví scény, prefaby a hru. |
| `Assets/Game/Data` | Hodnoty pro vyvažování a české texty. |
| `Assets/Game/Tests` | `EditMode` pro pravidla, `PlayMode` pro hru ve scéně. |
| `ArtSource` | Zdroje modelů, zvuků a překladů a skripty, které z nich dělají soubory ve hře. |

Cizí kód, který neupravujeme: `Assets/TextMesh Pro`.

## Dokumentace

- `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md`: schválený návrh hry. Říká, jak se má hra chovat.
- `docs/superpowers/specs/2026-12-27-periskop-a-priblizeni-design.md`: doplněk o periskopu a přiblížení.
- `docs/superpowers/specs/2027-01-01-hud-design.md`: vzhled obrazovky boje, platí před návrhem hry.
- `docs/superpowers/plans/`: plán každé z devíti etap.
- `docs/etapa-*/rozhodnuti.md`: co se při stavbě rozhodlo jinak a proč. Mají je etapy 3 až 9.
- `docs/vydani/`: postup a texty pro vydání na itch.io.
- `docs/etapa-*/zpetna-vazba.md`: připomínky hráčů a co se podle nich změnilo.

Když se dokumenty liší, platí novější rozhodnutí nebo zpětná vazba před návrhem a návrh před plánem. Čísla v návrhu jsou výchozí bod pro vyvažování, platné hodnoty jsou v `Assets/Game/Data`.

## Pravidla

### Stavba kódu

- `Core` nesmí odkazovat na `TankDestroyer.Game` ani na žádný balíček. Z Unity smí používat jen samotný engine.
- `Core` nesmí číst stav scény, čas ani vstup. Všechno dostává v parametrech.
- Pravidla hry se nesmějí rozhodovat podle vzhledu ani zvuku. Smějí efekt spustit, ale nesmějí z něj nic číst. Stejný boj musí dopadnout stejně na každé předvolbě obrazu.
- Kód, který určuje jen to, co je vidět a slyšet, bere náhodná čísla z `Look/Chance.cs`, ne z `UnityEngine.Random`. Ta patří pravidlům.
- Hráč i automatická posádka ovládají tank stejnými povely (`DriveInput`, `GunInput`).
- Hodnoty pro vyvažování patří do datových souborů, ne do kódu.

### Texty pro hráče

- Text pro hráče nesmí být napsaný v kódu. Patří do `Assets/Game/Data/texts.csv` a kód ho čte podle klíče. Výjimkou jsou názvy jazyků, jména autorů a názvy licencí.
- Každý text musí mít i anglický, ruský a ukrajinský překlad v `ArtSource/texts/a.txt` nebo `b.txt`. Klíče `log.*` jsou jen česky, píšou se do záznamu hry.
- Soubory `Assets/Game/Resources/Texts/*.csv` se neupravují ručně, vytváří je `python ArtSource/texts/tables.py`.
- Klávesa se v textu píše značkou jako `[Gunner/Zoom]`, ne názvem klávesy, protože ovládání jde změnit.

### Scény a soubory

- Scény `Base`, `Mission`, `CombatRange` a `TestRange` se nemění ručně, ale úpravou skriptu `AgentScripts/Build*.cs`, který je staví.
- Každý cizí soubor musí mít v `Assets/CREDITS.md` uvedený původ a licenci.
- Původní nahrávky z Pixabay nesmějí do repozitáře, licence zakazuje šířit je samostatně. Ve hře jsou jen sestříhané a smíchané zvuky.
- Velké binární soubory patří do Git LFS podle `.gitattributes`.
- Do repozitáře nepatří hesla, klíče ani osobní údaje.

### Postup hráče

- Žádný stav hry nesmí být slepá ulička. I s nulou peněz a poškozeným tankem musí jít spustit další mise.
- Poškozené nebo starší uložení a nastavení nesmí hru shodit.

### Testy

- Oprava chyby a nové chování mají test, který bez změny kódu selže.
- Testy v `PlayMode` běží až stokrát zrychleně. Jeden pomalý snímek může přeskočit několik sekund hry, proto test na obsah obrazovky musí nejdřív počkat na vykreslení (`Frame()`).

## Zvyklosti

- Kód, komentáře a zprávy commitů jsou anglicky, dokumentace a původní texty hry česky.
- Komentář říká proč, ne co.
- Verze hry je `0.X.Y` a počítá se sama z gitu (`GitVersion.cs`): X je počet větví sloučených do `main`, které změnily hru, Y počet všech commitů od posledního takového sloučení. Větev, která mění jen nástroje, testy (`Assets/Game/Editor`, `Assets/Game/Tests`, `AgentScripts`, `ArtSource`) nebo dokumentaci, X nezvýší. Proto se slučuje vždy s `git merge --no-ff`, číslo v nastavení projektu se nemění.
- Změny se dělají ve větvi. Do `main` se slučuje jen s výslovným souhlasem majitele.

## Záměrné chování, není to chyba

- Chybějící text se zobrazí jako `#klíč`, aby byl vidět a hru neshodil.
- Neúspěch v misi není smrt posádky. Oprava bez peněz se platí snížením stupně tanku.
- Automatický střelec si nechává 15 průbojných střel a použije je jen na označený cíl.
- Nevycvičený střelec má přiblížení nejvýš 2×, 8× má až po výcviku. Periskop umí 16× od začátku.
- Dlouhé řádky v testech jsou zvykem projektu.

## Příkazy

Testy potřebují otevřený editor s projektem a příkaz `unity`. Spouštějí se v Git Bashi a najednou smí běžet jen jeden běh.

```bash
AgentScripts/test.sh editor                 # testy pravidel, několik sekund
AgentScripts/test.sh playmode LessonTests   # herní testy podle názvu
WAIT=560 AgentScripts/test.sh playmode      # všechny herní testy, asi 9 minut
python ArtSource/texts/tables.py            # kontrola a vytvoření překladů
```

Skript z `AgentScripts` se spouští takto:

```bash
unity command script run --file AgentScripts/BuildPlayer.cs --entry BuildPlayer.Run --timeout 550
```

`BuildPlayer` sestaví hru do `Builds/Konecna` a `python AgentScripts/pack.py` z ní udělá zip a instalátor do `Builds/Release`, verzi přečte ze sestavené hry. Instalátor popisuje `ArtSource/package/setup.iss` a potřebuje Inno Setup. Instaluje se jen pro aktuálního uživatele, protože hra si vedle sebe píše záznamy. `AppId` se nesmí změnit, jinak by nová verze nenahradila starou. Po `BuildLessons` se spouští i `BuildMissionMap`, protože scéna odkazuje na prefaby lekcí.
