# Etapa 2: odložené drobnosti

Z nezávislé kontroly kódu 27. 12. 2026. Řeší se s mapou a finálním vzhledem v etapě 7.

- Tráva se na mapě navigátora kreslí jen ve výseči před hlavní kamerou a zbytečně dvakrát, což mapu zpomaluje. `GrassField`, chybí `RenderParams.camera`
- `GrassField` skryje i stromy namalované na terén. Zatím žádné nejsou. Použít `detailObjectDistance = 0`.
- `GrassField` neověřuje nastavení. Další druh trávy bez modelu by vyvolal chybu v každém snímku.
- Při přepnutí na plný detail může jeden snímek chybět pás. `TankTrack`
- Vyhodnocení tvrdí, že tank drží tvar ze 150 m, snímek k tomu ale není uložený.

Opraveno hned, s testy: boční klouzání při brzdění a rozjezdu napříč svahem (9 až 11 m), pomalé ujíždění zaparkovaného tanku, když část kol visí (0,7 m za 10 s).
