# Trailer pro itch.io: návrh

Datum: 31. 12. 2026
Stav: schváleno 31. 12. 2026

**[Z]** rozhodl zadavatel, **[V]** navrženo, zadavatel schvaluje s tímto dokumentem.

## Záměr

Trailer dlouhý 30 až 60 s ukáže hru a její nejlepší momenty, aby se návštěvník itch.io snáz rozhodl ji vyzkoušet [Z]. Má pochopit, že ovládá jeden tank ve třech rolích a zbytek posádky hraje počítač [V].

Neúspěch by byl, kdyby trailer sliboval něco, co ve hře není, nebo kdyby z něj nebylo poznat, co hráč dělá [V].

## Rozsah [V]

- Video asi 45 s, 1920×1080, 60 fps, MP4 (H.264, AAC).
- Obrázek hry 630×500, krátký GIF a 3 až 5 snímků obrazovky.
- Titulky anglicky, hra v záběrech přepnutá do angličtiny. Česká verze není součástí.
- Bez mluveného komentáře a bez generovaného obrazu.
- Nahrání na YouTube a úpravu stránky na itch.io dělá zadavatel.

## Scénář [V]

| Čas | Záběr | Titulek |
|---|---|---|
| 0–4 s | výstřel zblízka a výbuch, bez loga | – |
| 4–9 s | tank jede krajinou | One tank. Three roles. |
| 9–22 s | řidič, střelec a navigátor v jednom souvislém boji, s ovládacími prvky hry | Drive. Aim. Command. |
| 22–28 s | odražená střela, zásah pásu, oprava | Armour matters. |
| 28–33 s | vylepšení v dílně | Upgrade your tank. |
| 33–41 s | rychlý sled misí: stanoviště, most, pronásledování | Three missions. |
| 41–45 s | název, výzva ke stažení, malým písmem „Made with Claude Code“ | Free download for Windows |

Claude Code je zmíněný jen na závěrečné kartě [Z]. Hra bude zdarma [Z]. Časy se upraví podle hudby.

## Způsoby, které přicházely v úvahu

1. **Připravené záběry přímo v Unity (doporučeno) [V].** Skript postaví situaci, vede kameru a Unity Recorder ukládá obraz i zvuk. Záběry jdou zopakovat stejně a obraz je plynulý. Příprava trvá déle.
2. **Nahrávání obrazovky při hraní.** Rychlá příprava, ale záběr nejde přesně zopakovat a může se zasekávat. Zůstává jako záloha, FFmpeg to umí.
3. **Záběry vykreslené v Blenderu.** Neukazují skutečnou hru, proto odpadají.

## Provedení [V]

- **Záběry:** skripty v `AgentScripts`, výstup do `Recordings` mimo git. Situace jsou připravené, ale obraz, efekty, zvuky i ovládací prvky jsou ze hry. Záběry nesmějí změnit pravidla hry, scény ani uložený postup hráče.
- **Střih:** projekt Remotion v `ArtSource/trailer`, tedy mimo `Assets`. Texty titulků jsou v jednom souboru.
- **Výstup:** FFmpeg sjednotí hlasitost a vytvoří MP4, GIF a snímky do `Builds/Trailer` mimo git.
- **Hudba:** vybere a stáhne ji zadavatel, licence musí dovolovat použití na YouTube. Původní soubor nepatří do repozitáře, původ se zapíše. Bez hudby se použijí jen zvuky hry.
- **Větev:** vše vzniká ve větvi `trailer`. Do `main` se slučuje jen se souhlasem zadavatele.

## Ověřeno 31. 12. 2026

- Remotion 4.0.553 je zdarma pro jednotlivce, neziskové organizace a firmy do 3 zaměstnanců.
- Poslední Unity Recorder je 5.1.8. Funkci v Unity 6000.7.1f1 ukáže až zkušební záběr.
- itch.io podporuje pro trailer odkaz na YouTube nebo Vimeo, video musí být veřejně přístupné. Doporučuje 3 až 5 snímků a obrázek hry v poměru 315:250, například 630×500. Zda smí být obrázek hry animovaný, dokumentace neříká.

## Postup a kontrola

1. Zkušební záběr asi 5 s: ověří Recorder, plynulost a zvuk. Když neprojde, vrátíme se k volbě způsobu.
2. Všechny záběry a hrubý střih, zadavatel ho posoudí.
3. Hudba, titulky a konečný střih.
4. Kontrola: délka, rozlišení, snímková frekvence, hlasitost, čitelnost titulků v malém okně a žádné chybové texty v obraze. Testy hry musí projít i po přidání Recorderu.
