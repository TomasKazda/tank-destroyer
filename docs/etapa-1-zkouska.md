# Etapa 1: zkouška jízdy

Hra se spouští souborem `Builds/Etapa1/TankDestroyer.exe`. Tank i krajina jsou zatím z jednoduchých tvarů, tady jde jen o to, jak se hra ovládá a jestli baví.

## Co zkusit (asi 10 minut)

1. **Řidič.** Klávesou X nastartuj a jezdi pomocí W, A, S, D. Vyzkoušej hnědé rampy, zeď a uličky mezi domy. Q a E mění režim motoru.
2. **Střelec.** Za jízdy stiskni 2. Tank pojede dál posledním směrem a sám zastaví před překážkou. Miř myší, střílej levým tlačítkem, pravé tlačítko přibližuje. Žlutý bod ukazuje, kam právě míří hlaveň.
3. **Navigátor.** Stiskni 3 a klikáním do mapy zadej trasu. Klikni na červenou značku nepřítele, tím ho označíš střelci. Tab přepne na periskop.
4. **Posádka sama.** Označ pohyblivý cíl na východní straně a stiskni T, řidič ho bude sledovat. H tank zastaví, F přepíná režim palby.

F1 ukáže klávesy pro aktuální roli, Esc hru pozastaví. Na ploše jsou čtyři cíle: jeden jen stojí, druhý na tebe míří, třetí střílí slepými a čtvrtý jezdí po okruhu. Každý vydrží dva zásahy a po 20 sekundách se vrátí.

## Otázky

1. Baví samotná jízda? Je tank příliš těžkopádný, nebo naopak málo?
2. Je vždy jasné, kdo tank právě řídí a proč stojí?
3. Je automatický střelec užitečný, ale horší než ty?
4. Chtělo se ti samo od sebe použít mapu nebo periskop?
5. Co tě zdrželo nebo naštvalo?

Hra zatím nemá hlavní nabídku, ukončíš ji klávesami Alt+F4.

## Měření 27. 12. 2026

Sestavená verze, okno 1920 × 1080, RTX 3070, minuta jízdy, 20 s v každé roli (`TankDestroyer.exe -benchmark`):

| Role | Průměr | Nejpomalejší 1 % snímků |
|---|---|---|
| Řidič | 1402 fps | 938 fps |
| Střelec | 1434 fps | 932 fps |
| Navigátor, mapa | 925 fps | 306 fps |

Cíl je 60 fps. Čísla platí pro scénu z jednoduchých tvarů, s hotovou grafikou klesnou.
