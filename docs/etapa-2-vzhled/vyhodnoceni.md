# Vyhodnocení zkoušky vzhledu (27. 12. 2026)

Snímky přímo ze hry, 1920 × 1080, bez úprav: [celek](celek.png), [detail](detail.png), [pohled řidiče](ridic.png).
Vyzkoušet jde i naživo: `Builds/Vzhled/TankDestroyer.exe`.

## Co působí realisticky

- Tank: tvar, nátěr, bláto, šrouby, pohyblivé články pásů, které kopírují kola.
- Polní cesta s kolejemi, tráva zblízka, obloha, odpolední světlo.
- Tank drží tvar i ze 150 m.

## Co zatím ne

- Les tvoří jediný druh jehličnanu, z dálky působí jednotvárně a ve stínu ploše.
- Tráva ani stromy se nehýbou ve větru a tank trávu neválcuje.
- Chybí prach, kouř, stopy pásů a zvuk.
- Zřícenina je jednoduchá, vzdálené kopce holé.
- Na louce je místy vidět přechod mezi hustou a řidší trávou.
- Nátěr zblízka je trochu hladký, chybí drobné škrábance a nápisy.

## Výkon

Sestavená hra, RTX 3070, 1920 × 1080, 20 s v každé roli. Cíl je 60 fps.

| Role | Průměr | Nejpomalejší 1 % |
|---|---|---|
| Řidič | 91 fps | 81 fps |
| Střelec | 188 fps | 112 fps |
| Navigátor, mapa | 73 fps | 47 fps |

První verze běžela na 14 fps, protože se všechna tráva kreslila v plném detailu. Nepřátelé a efekty ještě přibudou.
Mapa při nejhorších snímcích pod cíl klesá, v etapě 7 ji nahradí předem vykreslený obrázek terénu.

## Odchylky od plánu

- Místo zapečeného nepřímého světla se používá světlo oblohy a stínování koutů. V otevřené krajině je rozdíl malý.
- Slunce svítí 24° nad obzorem, na obrázku oblohy je níž.
- Kandidáty na hotový model jsem nehledal. Udělám to, jen když si tu možnost vybereš.

## Možnosti

1. **Pokračovat** s tímto tankem a směrem. Nedostatky výše se řeší v etapě 7.
2. **Upravit** konkrétní věci a zkoušku zopakovat.
3. **Hotový model:** najdu dva až tři kandidáty s licencí a cenou.

**Rozhodnutí (27. 12. 2026):** pokračovat s tímto tankem a vzhledem. Nedostatky popsané výše se řeší v etapě 7.
