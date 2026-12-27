# Etapa 3: Boj. Co vyzkoušet

Spusť `Builds/Etapa3/TankDestroyer.exe`. Motor startuje klávesou X, nápovědu k roli ukáže F1.

## Bojiště

900 × 900 m, start na jihu. Proti tobě stojí dva tanky, lehké průzkumné vozidlo, raketové vozidlo a jedno skryté odpalovací stanoviště, které nejdřív musíš najít periskopem. Vesnice, kopce, náspy a keře kryjí. Bitva končí vyřazením všech, nebo hláškou, že už ji nejde dokončit. Novou začneš klávesami Esc a N.

## Zkus hlavně

1. **Pancíř:** v pauze (Esc) vyber šipkami sestavu a stiskni N. Porovnej Slitinu, Ocel a Kompozit. Natáčej k nepříteli čelo, bok vydrží málo.
2. **Zásahy:** po každém zásahu si přečti hlášku nahoře a podívej se na siluetu vpravo dole.
3. **Oprava:** zastav v krytu a stiskni R. Podržením R vybereš, co opravit. Dvě sady na bitvu, pásy jdou opravit vždy.
4. **Munice:** u střelce Q a E. Klávesa C otevře, co smí použít automatický střelec.
5. **Periskop:** 3, potom Tab. Kolečko přibližuje až 16×. Skrytý cíl se odhalí, když ho 1,5 s podržíš uprostřed. Označený cíl podržený 1,5 s se přesně zaměří, na 20 s.
6. **Rakety:** hláška řekne jen směr. Schovej se za kopec nebo dům.

## Otázky

- Je po zásahu jasné, co se stalo a proč?
- Hrají se slitina, ocel a kompozit odlišně?
- Kdy ses přepnul/a do jiné role a proč?
- Je oprava srozumitelná?
- Je souboj moc lehký, nebo těžký?
- Pomáhá teď periskop víc než dřív a zůstala mapa stejně pohodlná?

## Vyvážení podle simulace

2000 soubojů na sestavu, vzdálenost 100 až 800 m, natočení do 60°. `AgentScripts/SimulateDuels.cs`

| Sestava | Hmotnost | Nejvyšší rychlost | Tank: průrazů na 10 zásahů | Tank: zásahů do vyřazení | Raketa: průrazů na 10 | Raketa: zásahů do vyřazení |
|---|---|---|---|---|---|---|
| 1_Basic | 45,0 t | 55 km/h | 5,1 | 7,6 | 9,7 | 3,4 |
| 2_Alloy | 44,2 t | 55 km/h | 6,9 | 4,9 | 9,7 | 3,4 |
| 3_Steel | 57,1 t | 49 km/h | 2,2 | 16,4 | 9,3 | 3,5 |
| 4_Composite | 51,6 t | 51 km/h | 3,4 | 11,3 | 5,7 | 6,7 |
| 5_SteelEra | 45,9 t | 54 km/h | 4,3 | 8,7 | 6,8 | 4,4 |

Nejlepší proti tanku je ocel, proti raketě kompozit, nejrychlejší je slitina. Žádná sestava nevyhrává všechno. Slitina o plné tloušťce váží stejně jako základní ocel a chrání o něco hůř, její výhoda se projeví až proti těžším sestavám.

Jak končí nepřátelský tank (základní ocel) při střelbě hráče:

| Limit průrazů | Munice | Jen počtem průrazů | Sklad munice | Kanón a pohyb | Zásahů do vyřazení |
|---|---|---|---|---|---|
| 3 | průbojná | 64 % | 36 % | 0 % | 3,0 |
| 3 | kumulativní | 68 % | 32 % | 0 % | 2,8 |
| 4 | průbojná | 53 % | 47 % | 0 % | 3,7 |
| 4 | kumulativní | 57 % | 43 % | 0 % | 3,4 |
| 5 | průbojná | 48 % | 52 % | 0 % | 4,3 |
| 5 | kumulativní | 50 % | 50 % | 0 % | 4,0 |

**Změny proti plánu:**

- Nepřítel končí po čtyřech průrazech, ne po třech, a střela za pancířem dosáhne 5 m, ne 3 m. S původními hodnotami by 98 % tanků skončilo jen počtem průrazů a poškození částí by nic neznamenalo.
- Druhá část v cestě se jen poškodí, nikdy nevyřadí rovnou.
- Nepřátelský tank nabíjí 12 s a raketomety mají po osmi raketách.

V šesti celých bitvách, které odehrála posádka bez hráče, bez krytí a úskoků, skončila jedna úplným vítězstvím, v ostatních nepřátelé tank ochromili. Jestli je obtížnost správná pro člověka, ukáže až tahle zkouška.

## Zatím chybí

Mise, odměny, dílna, zvuky, finální efekty a modely. Nepřátelé mimo tank jsou z jednoduchých tvarů. Přiblížení střelce 4× a 8× bude vylepšení v dílně.
