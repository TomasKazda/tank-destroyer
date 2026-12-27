# Etapa 1: odložené drobnosti

Z nezávislé kontroly kódu 27. 12. 2026.

**Vyřešeno v etapě 3:** velmi krátké kliknutí už vystřelí, natáčení čela se u zdi vzdá po 5 s, touchpad přibližuje po stupních, odstup sledování a doby „pod palbou“ jsou v datech, test volné dráhy opravdu ověřuje dráhu střely.

**Zůstává:**

- Otáčení rychlejší než 3°/s nuluje hlídání uvíznutí. Konkrétní případ nenalezen. `AutoDriver`
- Věž se hýbe po krocích 50 Hz, na rychlém monitoru to může být vidět. `TankTurret`
- Alt+Tab v roli navigátora možná přepne i mapu a periskop. Neověřeno. `TankControls`
- Pauza po ztrátě okna je v editoru vypnutá, ověřuje se ručně ve spustitelné verzi.
- Řidič na 60 zkušebních trasách jednou lehce zavadil o sloupek.
