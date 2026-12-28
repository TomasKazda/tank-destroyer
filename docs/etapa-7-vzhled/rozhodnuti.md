# Etapa 7: co jsem rozhodl jinak nebo navíc proti plánu

- **Zvuky z Pixabay stáhl zadavatel ručně.** Web před stažením ověřuje, že nejde o robota, a to se nesmí obcházet.
- **Terén, valy, zátarasy i vozidla mají stejné kolize jako dřív.** Nový vzhled leží přes ně. Výjimka: kolize domu teď kopíruje sklon střechy, aby střely nevybuchovaly ve vzduchu nad okapem.
- **Mapa navigátora** je předem vykreslený obrázek dosavadní mapy s vrstevnicemi. Na zkouškách se osvědčila, proto zůstala stejná.
- **Sloupy, stromky u domů, bedny a sudy** nic nezastaví a nikoho neskryjí. Když do nich vozidlo najede, spadnou.
- **Okraj mapy** tvoří hustý les, neviditelná zeď v něm zůstala.
- **Slunce** svítí od jihozápadu, aby hráči na žádné z tras nesvítilo do očí.
- **Plný nový vzhled má i volné bojiště**, v plánu nebylo.
- **Uvnitř tanku** zní okolí tlumeně. Vzdálené rány přicházejí se zpožděním podle dálky.
- **Otřes** cítí jen řidič, zaměřovač se nehýbe.
- **Obrázky z Nano Banana 3 nebyly potřeba**, karty i menu používají snímky ze hry.

## Po nezávislé kontrole

- **Keře, kouř výbuchů a kouř vraků** jsou ve všech předvolbách stejné. Jinak by v Úsporné bylo vidět nepřítele, který se podle pravidel skrývá.
- **Grafika vestavěná v procesoru** dostane automaticky Úspornou. Hlásí totiž jako svou i paměť celého počítače.
- **Konec mapy je vidět:** silnice zavírá zátaras, jinde stojí živý plot a les přímo ve zdi.
- **Kouř a zvuky mají vlastní náhodná čísla,** aby neovlivňovaly rozptyl střel.
- **Po odchodu z mise** nic z boje nedozní v menu. Když hra není v popředí, mlčí.
- **Poškozené domy** mají za dírou vnitřní zeď, protože střela se tam zastaví.

## Měření, 28. 12. 2026

Sestavená hra, RTX 3070, 1920 × 1080, průměr a nejhorší 1 % snímků (fps).

| Pohled | Plná | Vyvážená | Úsporná |
|---|---|---|---|
| Řidič | 120 / 104 | 241 / 178 | 382 / 277 |
| Střelec | 114 / 93 | 215 / 158 | 336 / 242 |
| Periskop | 107 / 73 | 212 / 127 | 379 / 227 |
| Osm vozidel a výbuchy | 112 / 103 | 227 / 168 | 385 / 280 |

První snímek po přepnutí z mapy na periskop trvá 33 až 41 ms. Na slabší kartě nebylo co změřit. Sestavená hra má 607 MB.

**Obtížnost na Střední** (`measure.sh`, stupeň 2, výcvik 2, se střelbou jako člověk): Uzavři průjezd 12 z 16, Najdi a znič 2 ze 3, Pronásledování 4 ze 4. V etapě 5 to bylo 5 z 5, 5 z 5 a 5 z 6. Rozdíl odpovídá náhodě, při tak malém počtu ale nejde vyloučit, že je most o něco těžší.
