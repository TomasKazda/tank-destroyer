# Etapa 3: co jsem rozhodl jinak nebo navíc proti plánu

**Hra**

- Nepřítel končí po čtyřech průrazech místo tří a střela dosáhne za pancířem 5 m místo 3 m. Jinak by poškození částí skoro nic neznamenalo.
- Druhá část v cestě se jen poškodí. Nepřátelský tank nabíjí 12 s, má 30 střel, raketomety po osmi raketách.
- Automatický střelec nejdřív vystřelí, co má nabito, a teprve potom nabije vhodnější druh. První rána na označený tank je proto průbojná.
- Přesně zaměřený cíl zůstává celých 20 s viditelný, pokud ho nic nezakryje.
- Sklad munice nejde opravit, zásah jen zničí část zásoby.
- Trasa i sledování počkají, když je vyřazený pás nebo motor.
- Převrácený nepřítel je po 4 s vyřazený. Zásah nepříteli prozradí, kde jsi.
- Se zaseknutou věží řidič natočí celý tank tak, aby hlaveň mířila na hrozbu.
- Krátké R opravuje až po puštění klávesy, podržení otevře výběr.
- Hra ohlásí vyčištěné bojiště. Vraky zůstávají jako překážky, jsou na mapě a trasy je objíždějí.

**Technika**

- Průraznost patří ke zbrani (`WeaponSpec`), ne ke společným pravidlům.
- Pásy mají vlastní plochu pro zásahy, jinak jimi střela proletěla.
- Kulomet střílí přesně na záměrný bod, dřív na 500 m přestřeloval o 1,5 m.
- Písmo má česká písmena napevno, editor ho už nepřepisuje.
- Testy běží v jednom běhu a ve zrychleném čase, celá sada trvá asi 40 s.
