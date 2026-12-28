# Etapa 8: Jazyky, ladění a konečná verze. Plán prací

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hra jde hrát česky, anglicky, rusky a ukrajinsky, známé drobnosti jsou opravené a vznikne balíček, který se dá poslat dalším lidem.

**Architecture:** Každý jazyk má vlastní tabulku textů se stejnými klíči, čeština je předloha. Jazyk se vybírá v nastavení a obrazovky se překreslí hned. Kód sám nic neskloňuje: kde se dnes slovo vkládá do věty a shoda by v jiném jazyce nevyšla, dostane tabulka celou frázi.

**Tech Stack:** Unity 6000.7.1f1, TextMesh Pro, dosavadní písmo Liberation Sans (azbuku včetně Ґ Є І Ї obsahuje). Žádné nové balíčky ani stahování.

**Spec:** `docs/superpowers/specs/2026-12-27-tank-destroyer-design.md`, části 12, 13, 16 a 17. Styl a pojmy: `docs/etapa-8-jazyky/ukazka-prekladu.md`.

## Global Constraints

- Platí omezení z předchozích plánů: texty jen v tabulkách, klávesy v textech jen jako `[Common/Engine]`, testy před kódem, commity po úkolech s `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- České znění se mění jen tam, kde to vynutí skladba věty. Pravidla, obtížnost a vzhled se nemění.
- Každý text ve všech čtyřech jazycích se musí vejít na své místo, nejmenší písmo zůstává.
- Sloučení do `main`, zveřejnění a jakékoli odeslání jen s výslovným souhlasem.

**Co etapa 8 záměrně nemá:** dabing, další jazyky, další mise, instalátor, zveřejnění na internetu.

## Rozhodnutí k posouzení

1. **Oslovení:** tykání ve všech jazycích jako v češtině. V ruštině a ukrajinštině se v hrách používá i vykání.
2. **Jazyk při prvním spuštění podle Windows:** čeština a slovenština česky, ruština a běloruština rusky, ukrajinština ukrajinsky, ostatní anglicky. Změnit jde v menu i v nastavení.
3. **Záznam ze hry zůstane vždy česky**, abych ho po zkouškách mohl číst a porovnávat.
4. **Názvy kláves v azbuce:** ruská a ukrajinská klávesnice má na klávesách obojí, hra bude psát latinku (W, A, S, D).
5. **Překlad dělám sám a každý jazyk zkontroluje nezávislý agent.** Rodilého mluvčího to nenahradí. Angličtinu považuji za spolehlivou, ruštinu a ukrajinštinu by měl před předáním dalším lidem někdo přečíst. Připravím mu tabulku vedle češtiny.
6. **Stránka „O hře“** s autory zvuků, povrchů a písma. Licence písma a slušnost vůči autorům ji žádají.

## Review Focus

1. Věta složená z částí v cizím jazyce nedává smysl: rod, pád, slovosled, velké písmeno uprostřed. (Úkol 2)
2. Přepnutí jazyka v pauze nebo uprostřed lekce: část obrazovky zůstane ve starém jazyce. (Úkol 1)
3. Dlouhá ruská slova přetečou z tlačítek, karet a panelu poškození. (Úkol 3)
4. Klávesa přemapovaná na ruské klávesnici se zobrazí jako jiná nebo prázdná. (Úkol 1)
5. Starší soubor nastavení bez jazyka, neznámý jazyk v souboru. (Úkol 1)

---

### Task 1: Základ pro více jazyků

- [ ] `Languages` (seznam jazyků s tabulkou, vlastním názvem a zápisem čísel), `GameSettings.Language`, volba podle Windows, přepínač v menu a na kartě Obraz.
- [ ] `TextTable` bere zápis čísel z jazyka. `Controls.Name` píše latinku, když klávesnice hlásí azbuku.
- [ ] Písmo doplnit o azbuku (`BakeFont`).
- [ ] Testy podle Review Focus 2, 4 a 5; všechny jazyky mají stejné klíče, stejné `{0}` a stejné značky kláves; písmo má všechny použité znaky.

### Task 2: Věty bez skloňování v kódu

- [ ] Projít všech 88 textů s vloženým slovem. Kde nejde o číslo nebo název, dostane tabulka celou frázi, například „Stojí: levý pás vyřazený, R ho opraví“.
- [ ] Test složí každou větu se všemi možnými částmi ve všech jazycích a vypíše je ke kontrole do `docs/etapa-8-jazyky/vety.md`.

### Task 3: Překlady

- [ ] Slovníček, potom angličtina, ruština, ukrajinština. Vždy podle místa, kde se text ve hře ukáže.
- [ ] Nezávislá kontrola každého jazyka: správnost, pojmy, přirozenost, zpětný překlad namátkou.
- [ ] Testy přetečení projdou všechny obrazovky, nápovědy, lekce a hlášky v každém jazyce. Snímky hlavních obrazovek ve třech jazycích zadavateli.
- [ ] Tabulka pro rodilé mluvčí `docs/etapa-8-jazyky/kontrola-{en,ru,uk}.csv`, jejich opravy se dají jedním příkazem vrátit do hry.

### Task 4: Známé drobnosti

- [ ] Plynulý pohyb věže na rychlých monitorech. Dnes se věž hýbe po krocích 50× za vteřinu.
- [ ] Alt+Tab v roli navigátora nesmí přepnout mapu a periskop.
- [ ] Zavření hry s otevřeným nastavením změny uloží.
- [ ] Hlídání uvíznutí řidiče i při rychlém otáčení.

### Task 5: O hře, ladění a balíček

- [ ] Stránka „O hře“ v menu, texty licencí vedle hry.
- [ ] Měření obtížnosti všech misí proti etapě 5 na větším počtu her, výkon ve třech předvolbách.
- [ ] Nezávislá kontrola celku, plné testy, `Builds/Konecna` a zip bez uložených her a záznamů.
- [ ] Zadání zkoušky pro lidi, kteří hru neznají: česky a v dalších třech jazycích.

### Task 6: Zkouška a uzavření

- [ ] Zapracovat dojmy ze zkoušky.
- [ ] Po souhlasu sloučit `etapy-1-2` do `main`.
