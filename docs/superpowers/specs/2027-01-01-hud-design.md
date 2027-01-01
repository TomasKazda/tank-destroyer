# Nový HUD: návrh

Stav: schváleno zadavatelem 1. 1. 2027 včetně stažení písma. Označení: **[Z]** řekl zadavatel, **[V]** je moje volba, kterou může změnit.

## 1. Záměr

Dosavadní obrazovka boje je provizorní z první etapy a působí arkádově: vlevo dole strohé textové řádky jako při ladění, vpravo dole nic, co by připomínalo moderní tank [Z]. Nový HUD má vypadat jako vybavení moderního tanku a každá role má mít vlastní stanoviště [Z]. Hru hrají lidé sami bez výkladu, srozumitelnost proto má přednost před věrností.

**Cíle**
- Na první pohled je jasné, na kterém místě hráč sedí a co dělají ostatní.
- Závada je vidět hned, zdravý tank nepoutá pozornost.
- Rychlost se čte proti možnostem právě tohoto tanku.
- Vzhled je jednotný ve všech čtyřech jazycích a na všech nabízených rozlišeních.

**Mimo rozsah:** pravidla hry, ovládání, obtížnost, noční a termální vidění, zvuky, vzhled mapy krajiny (osvědčil se).

**Čemu se vyhnout:** napodobeniny skutečného displeje, kterému nováček nerozumí, zkratkám bez vysvětlení a panelům přes střed obrazu.

## 2. Poučení z průzkumu

- Leopard 2 má pod obrazem zaměřovače jeden řádek: připravenost děla, vzdálenost, druh střely ([GHPC](https://www.gunnerheatpc.com/news/articles/gunnery-guide-leopard-2)).
- Abrams ukazuje připravené dělo čtverečkem u vzdálenosti ([GHPC](https://gunnerheatpc.com/news/articles/gunnery-guide-m1ip)).
- KF51 Panther má jednotná stanoviště s displeji ([Wikiwand](https://www.wikiwand.com/en/articles/Panther_KF51)).
- World of Tanks: Modern Armor drží stav tanku a rychlost u sebe a munici s nabíjením dole uprostřed ([popis HUD](https://modernarmor.worldoftanks.com/en/cms/guides/game-hud/)).

Podrobná podoba skutečných displejů řidiče a velitele se nenašla. Budíky a mapový stůl jsou vlastní návrh.

## 3. Zvažované směry

| Směr | Získá | Ztratí |
|---|---|---|
| A: palubní displeje v rámech, všude stejné | nejvíc techniky, jedno rozložení | zakrývá nejvíc obrazu, role se neliší |
| B: jen symboly bez panelů | nejvíc výhledu | čitelnost na trávě a obloze |
| **C: podle role** | ráz a potřebné údaje každé role | nejvíc práce |

**Zadavatel vybral C** s úpravami zapracovanými níže. Náčrty: [řidič](../../etapa-9-hud/navrhy/c-ridic.jpg), [střelec](../../etapa-9-hud/navrhy/c-strelec.jpg), [mapa](../../etapa-9-hud/navrhy/c-navigator.jpg), [periskop](../../etapa-9-hud/navrhy/c-periskop.jpg), [stupnice rychlosti](../../etapa-9-hud/navrhy/c-stupnice.jpg). Náčrt určuje rozložení a ráz, při rozporu platí tento text.

## 4. Rozložení

Rozměry platí pro 1920 × 1080. Okraj je 24. Pořadí a místo panelů se mezi rolemi nemění, mění se střed dole.

| Místo | Řidič | Střelec | Navigátor: mapa | Navigátor: periskop |
|---|---|---|---|---|
| vlevo nahoře | úkol | úkol | úkol | úkol |
| vlevo dole, šířka 470 | posádka | posádka | posádka | posádka |
| dole uprostřed, šířka 720 | rychloměr, režim, teplota | munice a nabíjení | nápověda tlačítek myši | vzdálenost, přiblížení, přesné zaměření |
| vpravo dole, šířka 400 | stav tanku bez rychlosti | rychlost a stav tanku | rychlost a stav tanku | rychlost a stav tanku |
| obraz | bez rámu | tenký rámeček | mapový stůl | oválná maska |

`F1 nápověda, Esc pauza` se stěhuje vpravo nahoru.

Na užších obrazovkách než 16 : 10 se panely zmenší tak, aby se nepřekryly. Na širších zůstávají u krajů. [V] Co patří k obrazu, tedy maska periskopu, rámeček střelce, rámečky cílů a kříž, se s panely nezmenšuje a dál sedí na celý obraz. Dosavadní kód na několika místech počítá s výškou 1080, to se musí ošetřit.

### Posádka
Tři řádky: klávesa, role a pod ní věta, co dělá. Řádek hráče je světlý s tmavým písmem a má u role „ty“. Řidič a střelec používají dosavadní věty.

Navigátor dostane vlastní řádek [V]: hraje-li ho počítač, „Hlásí nepřátele: 2“ nebo „Hlídá okolí“, na mapě „Zadáváš trasu a cíle“, v periskopu „Hledáš cíle periskopem“, s vyřazenou optikou dosavadní text, že použít jde jen mapa.

Dole je režim palby jako přepínač se všemi třemi možnostmi a klávesou F. Kliknutí na roli na mapě funguje jako dosud. Kliknutí na možnost palby vybere přímo ji, klávesa F dál přepíná dokola. [V]

### Stav tanku
Shora dolů:
1. **Rychlost jako sloupcový ukazatel** s číslem, jen u střelce a navigátora [Z].
2. **Silueta tanku** shora, věž se otáčí podle skutečnosti.
3. **Seznam závad** na pět řádků [Z]: vyřazené části a přehřátý motor, pancíř pod 60 % („Pancíř velmi slabý: pravý bok“), poškozené části a motor teplejší než 80 %, nakonec pancíř pod 80 % („Pancíř zeslaben: pravý bok“). Červené je tedy vždy nad oranžovým. Teplota motoru je tu proto, že střelec a navigátor nemají budík. [V] Když se nevejdou, poslední řádek řekne „a další 3“. Bez závad je tam „Bez závad“.
4. **Sady** a případně náboje aktivní ochrany.

U řidiče panel začíná až siluetou, takže silueta i seznam jsou ve všech rolích na stejném místě. Hranice poškození pancíře zůstávají dnešní (80 % a 60 %).

### Řidič
- **Rychloměr** vlevo, **teplota motoru** vpravo s červeným úsekem od 80 % [V], mezi nimi přepínač režimu s klávesami Q a E.
- Místo zvoleného režimu se při vypnutém nebo přehřátém motoru ukáže dosavadní text o tom.
- Pod přepínačem je, co je nabito a kolik toho zbývá, nebo odpočet nabíjení. Celá řada munice u řidiče není.

### Stupnice rychlosti [Z]
Budík řidiče i sloupcový ukazatel ostatních mají stejnou stupnici a berou ji ze stejného výpočtu:

- Značky **T, N, V** ukazují nejvyšší rychlost nepoškozeného tanku v režimu Tichý, Normální a Výkon. Počítají se z hmotnosti, výkonu motoru podle stupně a podílů režimů v datech, nejsou nikde napsané.
- Konec stupnice je rychlost pro Výkon zaokrouhlená nahoru na desítky, vždy aspoň o 1 km/h výš.
- Úsek do značky zvoleného režimu je světlý, zbytek tlumený.
- Poškozený pás rychlost snižuje. Červený je úsek od rychlosti, které tank s poškozením ještě dosáhne, po značku zvoleného režimu. S vyřazeným pásem nebo motorem je červený celý úsek od nuly po značku.
- Řídí-li počítač, jezdí na trase podle výcviku jen na 65, 78 nebo 90 % stropu. Světlý úsek proto končí tam, kam až řidič z posádky jede, a po značku režimu pokračuje tlumeně. Nevypadá to jako závada a je vidět, co přinese výcvik. [V]
- Stupnice se přepočte, když se tank změní, a při změně režimu zůstává stejná, posune se jen zvýrazněný úsek.
- Couvání se ukazuje jako dosud, kladným číslem.
- Ručička i sloupec se na konci stupnice zastaví, číslo ukazuje skutečnost, třeba z kopce.

| Tank | Tichý | Normální | Výkon | Konec stupnice |
|---|---|---|---|---|
| 45 t, stupeň 1 | 19 | 41 | 55 | 60 |
| 60 t, stupeň 1 | 17 | 36 | 48 | 50 |
| nejlehčí možný | 22 | 47 | 63 | 70 |

Písmena značek se v ostatních jazycích řídí názvy režimů.

### Střelec
- **Jen tenký rámeček** kolem celého obrazu [Z]: asi 10 bodů tmavého okraje, zaoblené rohy a jemná linka. Nic neztmavuje obraz uvnitř, takže zorné pole je plné a pohled se zřetelně liší od periskopu.
- **Záměrný kříž** s dílky. Dílky jsou jen vodítko, nemají jednotky. Žlutý bod dál ukazuje, kam míří kanón, protože ho tak popisuje výuka.
- **Řádek pod křížem:** čtvereček a „Nabito“, vzdálenost, druh střely, přiblížení. Plný čtvereček znamená, že lze vystřelit, prázdný nabíjení, červený vyřazený kanón nebo došlé střely. Vždy je u něj slovo.
- **Munice** se čtyřmi obrázky střel, počtem a účelem. Pod ní ukazatel nabíjení s klávesami Q a E.

### Navigátor: mapový stůl
- Mapa má vlastní obdélník uprostřed a kolem něj jsou pevné plochy. Obraz, značky i klikání se počítají jen v tomto obdélníku, nesmí jít o mapu přes celou obrazovku zakrytou panely. Jinak by se cíl prvního kroku výuky navigátora schoval pod horní pruh. Posun, přiblížení, kreslení trasy a označování cílů se nemění. Kliknutí mimo mapu trasu neovlivní.
- **Spatření nepřátelé** vlevo [V]: druh, stav, vzdálenost, označení. Seznam ukazuje přesně to, co mapa, tedy nic, co posádka nevidí. Naposledy viděné jsou tlumené a bez vzdálenosti. Kliknutí na řádek cíl označí nebo označení zruší. Nejvýš osm řádků, nejbližší první.
- **Povolená munice střelce** vpravo. Kliknutí na řádek změní povolení. Nabitý druh je světlý a pod seznamem je ukazatel nabíjení. Panel na klávese C zůstává ve všech rolích, stojí nad panelem posádky a má jeho šířku. Na mapě smí zakrýt spodek seznamu nepřátel.
- Nahoře je vidět, že jde přepnout na periskop klávesou Tab. Dole je, co dělají tlačítka myši a mezerník.

### Navigátor: periskop
Oválná maska zůstává. Stupnice směru čela a kanónu i kulatý ukazatel směru ztratí krabici. Kulatý ukazatel musí zůstat: přibyl na připomínku hráče, který se ztrácel, a stupnice sahá jen 60° na každou stranu. Pod ním je řádek se vzdáleností, přiblížením a přesným zaměřením. Malá mapa zůstává vpravo nahoře, zmenší se na 330, aby se vešla nad stav tanku.

### Hlášení, rady a výuka
- Hlášení uprostřed nahoře mají vlevo barevný pruh: červený pro průraz vlastního tanku, oranžový pro varování, světlý pro ostatní.
- Panely výuky a rad jsou vpravo nahoře pod nápovědou kláves, u obou pohledů navigátora vlevo pod úkolem. Na mapě po tu dobu zakryjí seznam nepřátel.
- Rámeček výuky musí najít správné místo v každé roli. Kroky o režimu a teplotě motoru ukážou na budíky řidiče, krok o pancíři na stav tanku, kroky o munici na řadu munice střelce nebo na seznam na mapě. Když hledaná část v dané roli není, rámeček ukáže na panel posádky, kde se role přepíná. Nikdy nesmí tiše zmizet.

## 5. Vzhled

**Barvy** mají jediný význam:

| Barva | Význam |
|---|---|
| tmavá šedozelená, téměř neprůhledná | panel |
| světlá | text; celé světlé pole znamená vybráno nebo nabito |
| tlumená šedozelená | popisky, obrys zdravého tanku |
| oranžová | poškozeno, varování |
| červená | vyřazeno, nebezpečí |
| žlutá | jen v obrazu a na mapě: kam míří kanón, označený cíl |
| světle modrá | vlastní tank na mapě a směr čela |

Zelená pro „v pořádku“ mizí ze siluety tanku. Ve výuce, vyhodnocení a dílně dál znamená splněno nebo koupeno. Stav se nikdy nepozná jen podle barvy: zdravá část je obrys, postižená je vyplněná a nejzávažnější závady jsou i slovy v seznamu. Značky poškození nepřátel v optice zůstávají.

**Písmo** je Roboto Condensed: úzké, technické, s češtinou i úplnou azbukou. Nejmenší velikost je 18, jen popisky munice a stupnic smějí mít 15.

**Obrázky** tanku, střel a budíků se kreslí jako tvary v kódu, ne jako bitmapy, takže jsou ostré v každém rozlišení a každá část mění barvu samostatně. Okraje musí být vyhlazené, šikmé a kulaté hrany jinak na tomto druhu plátna zubatí.

## 6. Zbytek rozhraní

Pauza, nápověda, panel C, nabídka opravy, základna, dílna, zadání a vyhodnocení převezmou barvy, písmo, tlačítka a novou siluetu tanku. Jejich rozložení a obsah se nemění. [V]

## 7. Omezení

- HUD dál jen čte stav a nic nerozhoduje. Nové výpočty stupnice a pořadí závad jsou v `Core` bez scény.
- uGUI a TextMesh Pro zůstávají. Složka `Assets/TextMesh Pro` se neupravuje.
- Každý nový text má čtyři jazyky. Věty se musí vejít i v ruštině a ukrajinštině.
- Texty, které popisují starý vzhled, se opraví, hlavně „Teplotu vidíš vpravo dole“ ve výuce a vysvětlivky „Zelená znamená v pořádku“.
- Panely překreslují tvary, jen když se hodnota změní. Snímková frekvence nesmí klesnout o víc než 3 % proti měření ve stejné scéně před změnou.
- Písmo nemá šipky (← ↑ → ↓), ty dodá dosavadní Liberation Sans jako náhradní písmo. Původ a licence patří do `Assets/CREDITS.md` a mezi licence v sestavené hře.

## 8. Jak poznáme, že je hotovo

- Testy: stupnice rychlosti pro lehký, základní a těžký tank, každý režim a poškozený pás; pořadí a zkrácení seznamu závad; obsah každé role; kliknutí na mapě, v seznamu nepřátel i mimo mapu; rámeček výuky v každé roli; přetékání textů ve čtyřech jazycích; panely bez překryvu na 16 : 9, 16 : 10, 4 : 3 a 21 : 9.
- Všechny dosavadní testy projdou. Kde test hlídal starý vzhled, změní se spolu s ním. Jde hlavně o `NavigatorTests` (klikání na palbu a munici na mapě), `TipsTests`, `LeftoverTests` a `LanguageTests`, který čte soukromá pole HUD. Test umístění výuky dnes zkouší jen střelce a periskop, přibude řidič a mapa.
- Zadavatel schválí snímky všech čtyř pohledů ze skutečné hry.
- Nováček bez výkladu řekne, kde sedí, co je rozbité a jak rychle může jet.

## 9. Pořadí prací

1. Společný základ: barvy, písmo, kreslené tvary, silueta tanku.
2. Posádka, stav tanku, hlášení a stupnice rychlosti.
3. Řidič a střelec.
4. Mapový stůl a periskop.
5. Ostatní obrazovky.
6. Jazyky, rozlišení, měření, zkouška s nováčkem.

Po kroku 3 dostane zadavatel snímky k posouzení. Trailer ukazuje starý HUD. Přetočení jeho záběru je samostatná práce po schválení vzhledu.

## 10. Na staviteli

Členění kódu do souborů, přesné odstupy, tvar siluety a způsob vyhlazení hran.
