# Etapa 1: odložené drobnosti

Z nezávislé kontroly kódu 27. 12. 2026. Nic z toho nebrání zkoušce, projít před plánem etapy 3.

- Velmi krátké kliknutí (pod jeden fyzikální krok, 20 ms) nemusí vystřelit. `TankInput`
- Natáčení čela k hrozbě nemá kontrolu uvíznutí, roh korby může dál tlačit do zdi. `AutoDriver`
- Otáčení rychlejší než 3°/s nuluje hlídání uvíznutí. Konkrétní případ nenalezen. `AutoDriver`
- Touchpad a plynulé kolečko přeskočí rovnou na krajní přiblížení. `TankInput`
- Věž se hýbe po krocích 50 Hz, na rychlém monitoru to může být vidět. `TankTurret`
- Alt+Tab v roli navigátora možná přepne i mapu a periskop. Neověřeno. `TankControls`
- Odstup při sledování a doby „pod palbou“ jsou v kódu, ne v datech. `AutoDriver`, `TankCrew`
- Test `Does_not_fire_through_wall` neověřuje samotnou kontrolu volné dráhy, zeď skryje i cíl.
- Pauza po ztrátě okna je v editoru vypnutá, ověřuje se ručně ve spustitelné verzi.
- Řidič na 60 zkušebních trasách jednou lehce zavadil o sloupek.
