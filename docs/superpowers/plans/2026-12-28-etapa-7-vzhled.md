# Etapa 7: Finální vzhled a zvuk. Plán prací

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hra vypadá a zní jako hotová, jde ukázat na veřejnosti a na slabším počítači si hráč vybere úspornější obraz.

**Architecture:** Mění se jen to, co je vidět a slyšet. Tvar terénu, kolizní tělesa, navigace i pravidla zůstávají, takže obtížnost a lekce platí dál. Mapu dál staví `BuildMissionMap`, jen místo kvádrů klade modely. Efekty a zvuky poslouchají události, které hra už má. Kvalitu obrazu řídí tři předvolby.

**Tech Stack:** Unity 6000.7.1f1, URP 17.7, Blender 5.3 bez okna (otevřeného `tank.blend` se nedotýká), Python pro zvuky. Žádné nové balíčky Unity.

**Spec:** `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md`, části 10, 13 a 17. Směr: `docs/etapa-2-vzhled/{smer,vyhodnoceni,odlozene}.md`. Ke stažení: `docs/etapa-7-vzhled/ke-stazeni.md`.

## Global Constraints

- Platí omezení z předchozích plánů: texty jen v `texts.csv`, hodnoty v datech, práce ve větvi v této složce, testy před kódem, commity po úkolech s `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- Stahuje se jen seznam v `ke-stazeni.md`, a to až po souhlasu zadavatele. Původ všeho v `Assets/CREDITS.md`.
- Žádné „low poly“ v plné předvolbě, žádné skutečné znaky ani vozidla.
- Plná předvolba drží 60 fps v 1080p na RTX 3070, i ve chvíli s osmi nepřáteli.
- Kolizní tvary se nemění: všechny testy misí, lekcí a obtížnosti musí projít beze změny čísel.

**Co etapa 7 záměrně nemá:** překlady, hudbu, namluvené hlasy, další mapy.

## Rozhodnutí k posouzení

1. **Stažení nejvýš 194 MB** podle seznamu. Bez něj zůstanou povrchy z etapy 2 a zvuky jen vytvořené programem.
2. **Motor, pásy, výstřely a rakety jsou skutečné nahrávky** z Pixabay, které navrhl zadavatel, a k nim další. Vlastní program z nich jen složí smyčky a doplní hučení věže. Původní soubory zůstanou mimo git, protože licence Pixabay zakazuje šířit je samostatně.
3. **Nepřátelská vozidla dostanou skutečné modely.** Průzkumník, raketové vozidlo, velitelské vozidlo a odpalovací stanoviště jsou dnes z kvádrů. Zóny a rozměry zůstanou.
4. **Tři předvolby obrazu:** Plná, Vyvážená, Úsporná. Hra vybere podle grafické karty při prvním spuštění, změnit jde v nastavení. Slabší kartu k dispozici nemám, změřím proto dobu snímku na této a uvedu odhad.
5. **Obrázky misí a lekcí** budou snímky z hotové hry. Nano Banana 3 použijeme jen na znak hry a plakát do menu, a jen když budeš chtít: přihlášení je na tobě.
6. **Ukázka v půlce:** po úkolu 3 pošlu snímky mapy. Pokračuju bez čekání, připomínky zapracuju průběžně.

## Review Focus

1. Povrch nebo model posune kolizi o pár centimetrů a tank se zasekne nebo střela projde. (Úkoly 2 a 3)
2. Osm nepřátel, kouř, prach a hořící vraky najednou: pokles pod 60 fps, nebo efekty, které nikdy nezmizí. (Úkoly 5 a 7)
3. Tráva a kouř zakryjí cíl v zaměřovači v jedné předvolbě a v jiné ne, takže úsporný obraz dává výhodu. (Úkol 7)
4. Zvuk při pauze, zpomalení v lekci, konci mise a ztrátě okna: nic nehraje dál ani nezůstane ztlumené. (Úkol 6)
5. Karta bez podpory některého efektu nebo s málo paměti: hra se spustí v úsporné předvolbě. (Úkol 7)

---

### Task 1: Stažení a příprava povrchů, modelů a zvuků

- [ ] Stáhnout seznam do složky mimo `Assets` a mimo git, ověřit velikosti a kontrolní součty, projít obsah archivů.
- [ ] Zmenšit a přebalit pro Unity (`ArtSource/scripts/build_props.py`), doplnit `CREDITS.md`. Test: každý soubor v `Art` má v `CREDITS.md` původ.

### Task 2: Krajina

- [ ] Terén s vrstvami louky, lesa, bláta, cesty a skály podle stejné výškové funkce, tráva a vítr, řeka s vodou a břehy, okraj mapy z kopců a lesa místo zdí.
- [ ] Testy: výška terénu se od dnešní liší nejvýš o 5 cm; cesty, výhledy a valy z `MissionMapTests` platí; tráva se kreslí jen pro hlavní kameru.

### Task 3: Stavby, kryty a most

- [ ] Domy se střechami, okny a poničenými variantami, kůlny, betonový most se zábradlím, valy z hlíny, náspy s pytli, sloupy, bedny a sudy.
- [ ] Testy: viditelný tvar nepřesahuje kolizi o víc než 15 cm; most a valy fungují jako dřív. Snímky mapy zadavateli.

### Task 4: Modely nepřátel

- [ ] Průzkumník, raketové vozidlo, velitelské vozidlo a stanoviště v Blenderu, se třemi úrovněmi detailu a vlastním nátěrem, který jde z dálky odlišit od hráče.
- [ ] Testy: rozměry, pouzdra a zóny sedí s dnešními; bedny pro zásahy se nemění.

### Task 5: Efekty

- [ ] Výstřel, dopad podle povrchu, odraz a průraz, výbuch, hořící vrak s kouřem, prach od pásů, stopy pásů, kouř výfuku, raketa s kouřovou stopou, otřes kamery při zásahu.
- [ ] Testy: efekty mají strop počtu a zmizí; pauza je zastaví; kouř nikdy nezakryje vlastní zaměřovač déle než vteřinu.

### Task 6: Zvuk

- [ ] Motor podle otáček a zátěže, pásy, věž (`ArtSource/scripts/build_sounds.py` skládá smyčky z nahrávek), výstřely blízké a vzdálené se zpožděním podle dálky, zásahy, nabití, rakety, oheň, vítr a ptáci, signály hlášek a tlačítek.
- [ ] V nastavení hlasitost celková, vozidla a boj, prostředí, signály.
- [ ] Testy podle Review Focus 4; v zaměřovači zní okolí tlumeněji; najednou hraje nejvýš 32 zvuků.

### Task 7: Předvolby kvality a výkon

- [ ] Plná, Vyvážená, Úsporná: stíny, tráva, hustota stromů a efektů, rozlišení textur, vyhlazování, měřítko obrazu. Mapa navigátora z předem vykresleného obrázku.
- [ ] Testy: dohled nepřátel ani posádky na předvolbě nezávisí; předvolba se změní bez restartu. Měření všech tří ve třech místech, cíl Úsporné je třetina času snímku proti Plné.

### Task 8: Obrazovky, kontrola, sestavení

- [ ] Nové pozadí a obrázky karet, sjednocené ikony, nezávislá kontrola, plné testy, `Builds/Etapa7`, zkouška.

## Po etapě

Etapa 8: ladění, angličtina (případně ruština a ukrajinština) a zkouška s lidmi, kteří hru neznají.
