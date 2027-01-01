# Měření snímkové frekvence

`TankDestroyer.exe -benchmark -screen-width 1920 -screen-height 1080`, RTX 3070, předvolba Plná, průměr a nejhorší 1 % snímků (fps). Obě verze sestavené stejný den a měřené střídavě, na pozadí běžel editor Unity, proto jsou čísla nižší než v etapě 7.

| Pohled | Starý HUD, 1. a 2. měření | Nový HUD, 1. a 2. měření |
|---|---|---|
| Mapa | 1284 / 261, 1426 / 759 | 1411 / 864, 1414 / 818 |
| Periskop | 88 / 28, 93 / 62 | 95 / 66, 93 / 63 |
| Střelec | 93 / 45, 94 / 86 | 98 / 90, 96 / 87 |
| Řidič | 101 / 84, 98 / 92 | 101 / 94, 97 / 91 |
| Osm vozidel a výbuchy | 92 / 79, 95 / 87 | 97 / 90, 94 / 80 |

Limit byl pokles nejvýš o 3 % (u mapy stačilo zůstat nad 500 fps). V průměru z obou měření je nový HUD stejně rychlý jako starý, nebo rychlejší, rozdíly jsou v mezích šumu.

Jednotlivá měření předtím dala starému HUD 93 až 99 fps a novému 86 až 93 fps. Stejný propad se ale objevil i u starého HUD, způsobila ho jiná zátěž počítače. Jedno měření proto nestačí.
