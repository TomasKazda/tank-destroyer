# Etapa 5: co ukázala měření

28. 12. 2026. Mise hraje automatická posádka. Místo hráče zastupuje jednoduchý program, který se jen rozhlíží periskopem, označuje cíle, opravuje a zná trasu. Nestřílí na slabá místa a neřídí. Zná polohu stanoviště, takže v misi Najdi a znič je rychlejší než člověk. Spouští se příkazem `AgentScripts/measure.sh "Pursuit;4;Hard;3;2"` (mise, počet, obtížnost, stupeň vozidla, výcvik).

## Úspěšnost a délka

| Mise | Lehká | Střední | Těžká, základní tank | Těžká, stupeň 4 a výcvik 3 |
|---|---|---|---|---|
| Najdi a znič | 3 ze 3, 2 až 3 min | 4 ze 4, 2 až 4 min | 11 z 20, 3 až 7 min | 6 ze 7 |
| Uzavři průjezd | 3 ze 3, 3 až 5 min | 3 ze 3, 4 až 5 min | 3 ze 7, 3 až 10 min | 6 ze 6 |
| Pronásledování | 5 z 5, 1 až 2 min | 4 z 5, 2 až 4 min | 5 ze 13, 2 až 4 min | 4 z 8 |

- Oprava po Lehké stojí 0 až 220, po Střední většinou 160 až 400, po Těžké skoro vždy 200 až 400.
- Cíl plánu „Střední 1 až 3 ze 4“ splněný není, automat ji vyhrává častěji. Zato stojí peníze na opravách. Jestli je dost těžká pro člověka, ukáže zkouška.
- Cíl „Těžká nejvýš 1 ze 4“ taky ne: základní tank vyhrává asi polovinu. Přitvrdit jde kdykoli změnou čísel v `AgentScripts/BuildMissionMap.cs`.

## Peníze

28 000 náhodných průchodů (`AgentScripts/SimulateCampaign.cs`), šance na výhru jsou odhad.

| Hráč | Stupeň 2 / 3 / 4 po misích | Dosáhne stupně 4 | Downgradů na průchod |
|---|---|---|---|
| Slabší, utrácí všechno | 6 / 12 / 12 | 38 % | 1,17 |
| Slabší s rezervou | 8 / 13 / 12 | 13 % | 0,15 |
| Průměrný s rezervou | 5 / 9 / 10 | 40 % | 0,01 |
| Dobrý, utrácí všechno | 4 / 7 / 9 | 92 % | 0,07 |

Do slepé uličky se nedostal nikdo.

## Po zpětné vazbě, 28. 12. 2026

Místo hráče střílí zástupce, který míří na věže jako člověk (`AgentScripts/measure.sh "HoldTheBridge;5;Hard;3;3;hand"`, s `;trace` navíc píše průběh do `Temp/trace.txt`). Střední hraje na stupni 2 s výcvikem 2, Těžkou na stupni 3 s výcvikem 3.

| Mise | Střední před | Střední po | Těžká před | Těžká po |
|---|---|---|---|---|
| Najdi a znič | 4 ze 4 | 5 z 5 | 3 ze 4 | 3 z 5 |
| Uzavři průjezd | 6 ze 6 | 5 z 5 | 6 ze 6 | 3 z 5 |
| Pronásledování | 4 z 5 | 5 z 6 | 3 z 5 | 2 z 6 |

- Oprava po výhře stojí na Střední 140 až 400 a na Těžké 130 až 400. Dřív po obraně mostu na Těžké stačilo 110 až 170.
- Lehká: 9 z 9, jako dřív.
- Začátečník (stupeň 1, výcvik 1) na Střední: most 3 ze 4, Najdi a znič 4 ze 4, Pronásledování 1 ze 4.
- Počty jsou malé, na přesná procenta nestačí. Skutečnou obtížnost ukáže hraní.
