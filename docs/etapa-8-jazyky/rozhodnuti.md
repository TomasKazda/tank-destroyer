# Etapa 8: co jsem rozhodl jinak nebo navíc proti plánu

- **Názvy rolí na obrazovce** se řadí podle své délky. Delší cíl mise dostane druhý řádek.
- **Delší jazyky mají místy kratší věty.** Rozhodoval rozměr místa na obrazovce, smysl zůstal.
- **Aktivní ochrana** se v ruštině a ukrajinštině v boji jmenuje КАЗ. Celý název stojí v dílně.
- **Názvosloví:** proti schválené ukázce používám kratší мехвод, фугасный a фугасний, решётки a решітки.
- **Skládané věty** jsou vypsané ve všech jazycích vedle sebe: [vety.md](vety.md).

## Po nezávislých kontrolách

Každý jazyk prošel samostatnou kontrolou všech textů. Z návrhů jsem převzal přes 160. Rodilého mluvčího to nenahrazuje.

- **Věcná chyba:** ruština a ukrajinština radily velitelské vozidlo zastavit, správně je vyřadit.
- **Čeština:** nižší kvalita obrazu ubírá prach, ne kouř. Kouř je ve všech předvolbách stejný.
- **Nový příkaz k jízdě** má vždy celý čas. Předtím mohl skončit jako zablokovaný kvůli předchozímu.
- **Záznam ze hry** je česky i u připomínek z lekcí.
- **Výsledek zásahu** po přepnutí jazyka nezůstane ve starém jazyce.
- **Klávesy na azbuce,** třeba х nebo ю, se vypisují značkou z latinky, ne slovem LEFTBRACKET.

## Obtížnost na Střední

Automatická posádka, stupeň 2, výcvik 2, střelba jako člověk (`measure.sh`).

| Mise | Etapa 5 | Etapa 7 | Etapa 8 |
|---|---|---|---|
| Uzavři průjezd | 5 z 5 | 12 z 16 | 14 z 16 |
| Najdi a znič | 5 z 5 | 2 ze 3 | 7 z 10 |
| Pronásledování | 5 z 6 | 4 ze 4 | 7 z 10 |


Větší počet pokusů ukazuje, že most těžší než dřív není. Najdi a znič a Pronásledování vycházejí o něco hůř než v etapě 5, tam ale bylo jen pár pokusů. Obtížnost jsem neměnil.

## Výkon

Sestavená hra, RTX 3070, 1920 × 1080, průměr a nejhorší 1 % snímků (fps).

| Pohled | Plná | Vyvážená | Úsporná |
|---|---|---|---|
| Řidič | 102 / 95 | 213 / 159 | 350 / 268 |
| Střelec | 100 / 91 | 192 / 148 | 287 / 102 |
| Periskop | 96 / 48 | 193 / 118 | 338 / 209 |
| Osm vozidel a výbuchy | 98 / 90 | 200 / 155 | 352 / 268 |

Plynulá věž výkon nezměnila, po úpravách etapy 7 bylo na Plné naměřeno 99, 98, 95 a 97 fps. Na slabší kartě nebylo co změřit. Hra má 609 MB, balíček 340 MB.

## Zkouška balíčku

Rozbalený balíček jsem spustil s ruštinou, hra naběhla rusky a po zavření okna se řádně ukončila. Záznam vznikl česky. Balíček neobsahuje postup, nastavení ani záznamy.

## Úpravy po závěrečné zkoušce

- **Řidič na mostě:** plánoval cestu skrz konec zábradlí, protože v mapě cest zábradlí na posledních metrech chybělo. Zábradlí je nízké a tenké, hrubá síť ho tam přehlédla. Při výpočtu sítě teď stojí vyšší náhrada, v obraze i pro střely se nic nemění. Zkouší se 36 odboček za mostem na obou koncích, do obou stran a ze tří pruhů, dřív jich 29 skončilo dotykem nebo zaseknutím.
- **Střelnice, krok 2:** nevycvičený střelec má nejvýš 2×, rada na 8× by mu nepomohla. Cíl proto stojí na otevřeném místě ve 421 m, natočený bokem, a je vidět i při 2×. Nápověda nově říká přiblížit kolečkem co nejvíc. Kolečko přibylo i do nápovědy ve 3. kroku lekce o průzkumu, periskop umí 16×.
- **Stopa pásů** přirůstá po krocích pod středem pásu, takže není vidět, jak naskakuje.
- **Hlasitost vlastního motoru:** výkon 100 %, normální 70 %, tichý 20 %. Pásy 100, 85 a 40 %, jinak by tichý motor přehlušily. Zvuk nepřátel se nemění.
- **Obtížnost a výkon po úpravách:** Uzavři průjezd na Střední 13 z 16 (předtím 14), na Plné 102, 96, 95 a 98 fps. Obojí stejné jako dřív.
- **Ikona hry** je z `docs/tankdestroyer.svg`. Po změně obrázku se spustí `AgentScripts/icon.sh`, potom `SetIcon.cs`, a hra se sestaví znovu.

## Po revizi kódu, 29. 12. 2026

Jiný agent prošel celou větev proti `main`, jen čtením kódu a dat. Opravy jsou v commitech 9aa0d92 (zrnění poškozené optiky bere náhodu z `Look/Chance.cs`) a e6a2666 (ostatní). Potom jsem je ověřil testy a měřením ve hře.

| Nález | Oprava | Test |
|---|---|---|
| Nepřítel s vyřazeným pásem počítal plyn dělením nulovou rychlostí. Neplatné číslo šlo do kouře výfuku a zvuku motoru | `RouteFollower`: vozidlo, které nemůže jet, brzdí | `RouteFollowerTests.Vehicle_that_cannot_move…` |
| Periskop šel otevřít se zničenou optikou, když o ni tank přišel v jiné roli | `CrewStation`: navigátor pak začíná na mapě | `OpticsTests.Optics_lost_in_another_seat…` |
| Odpaliště vzniká až za běhu, proto v mapě cest chybělo a vozidla plánovala cestu skrz něj | `EnemyVehicle`: odpaliště se z mapy cest vyřízne, jakmile se objeví. Trasy se neměnily | `ReviewTests.Site_put_on_the_map_later…` |
| Po opravě instruktorem se vrátilo výchozí povolení střeliva a nabitý druh | `TankTurret.Rearm`: nové střelivo, stejné pokyny. Platí pro každé přezbrojení | `AmmoRackTests.New_rack_keeps…`, `ReviewTests.Mended_tank_keeps…` |
| Hledání nejbližšího zásahu četlo nejvýš 16 věcí na přímce a nejbližší mohlo vynechat | `Hits.cs`: když se seznam zaplní, zvětší se a hledá se znovu | `ReviewTests.Nearest_thing_on_a_line…` |

Všechny testy v tabulce kromě `AmmoRackTests` jsem pustil i proti původnímu kódu a selhaly. `AmmoRackTests` zkouší metodu, která dřív nebyla, proto přibyl test celého přezbrojení.

**Co se ukázalo jinak, než revize čekala**

- **Test nejbližšího zásahu nic nedokazoval,** prošel i na původním kódu. Chyba nastane, až když je blízko vozidlo a za ním aspoň 16 stojících věcí. Test teď zkouší tohle.
- **V dnešních misích se ta chyba neprojeví.** Na 300 000 náhodných přímkách ve třech misích leželo nejvýš 8 věcí. Oprava je pojistka pro hustší mapu.
- **Raketový nosič u odpaliště nezůstal stát natrvalo,** jen se zdržel. Za 400 s do něj 22× narazil a na další stanoviště dojel za 85 s, po opravě nenarazil ani jednou a dojel za 43 s. Na Střední i Těžké stejně.
- **Lekce Pod palbou:** její test občas selhal, před revizí (3 z 20) i po ní (6 z 20). Chyba byla v testu: čekal na větší natočení, než krok vyžaduje, někdy ho předběhl vlastní střelec a po cestě neopravil přestřelený pás. Po úpravě prošel 20 z 20.

**Najdi a znič, automatická posádka**

| Nastavení | Dřívější měření | Kód před revizí | Po revizi |
|---|---|---|---|
| Střední, stupeň 2, výcvik 2, střelba jako člověk | 7 z 10 (etapa 8) | 9 z 10 | 10 z 10 |
| Těžká, stupeň 3, výcvik 3, střelba jako člověk | 3 z 5 (etapa 5) | neměřeno | 4 z 5 |
| Střední, základní tank, míří do korby | 4 ze 4 (etapa 5) | 3 z 6 | 3 z 6 |
| Těžká, základní tank, míří do korby | 11 z 20 (etapa 5) | 0 z 8 | 0 z 6 |

- Revize výsledky nezhoršila. Těžká se základním tankem je z etapy 5 před přitvrzením podle zpětné vazby, potom se znovu neměřila. Teď ji automat nevyhrává vůbec. Obtížnost jsem neměnil.
- Nosič střílí málokdy: po revizi ve 4 z 27 misí, před ní v 1 z 24. Na tak malém počtu rozdíl nic nedokazuje.
- Tři mise skončily až limitem měření 15 minut, jedna po revizi a dvě na starém kódu. V první stál tank bez motoru do 600 m od odpaliště s výhledem na něj, tam mise podle návrhu pokračuje. Ve dvou se hlaveň opřela o překážku a program místo hráče nepopojel. Hráč může dostřelit, popojet nebo ustoupit z mise.
- `measure.sh` nově vypisuje místo odpaliště a kolik raket odpálilo odpaliště a kolik nosič.

**Testy a sestavení:** 374 testů pravidel a 636 herních prošlo. Nová hra má na Plné 100, 97, 93 a 96 fps (řidič, střelec, periskop, osm vozidel), předtím 102, 96, 95 a 98.

**Model tanku:** `ArtSource/tank.blend` se lišil jen posunutou náhledovou kamerou. Vrátil jsem ho do uložené podoby, poslední commit s ním je 22c3e41 z 27. 12. Co ho přeuložilo, se nezjistilo.

**Co ověřené není**

- Opravy nezkoušel člověk, jen testy a automatická posádka.
- Jak neplatný plyn vypadal a zněl. Test hlídá jen výpočet.
- Proč nosič střílí tak málo a jestli je to pro obtížnost dobře.
- Těžká se základním tankem v rukou člověka.
