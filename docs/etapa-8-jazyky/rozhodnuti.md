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
