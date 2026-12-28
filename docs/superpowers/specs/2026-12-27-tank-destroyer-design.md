# Tank Destroyer: návrh hry

Datum: 27. 12. 2026
Stav: schváleno 27. 12. 2026

Značení: **[Z]** rozhodl zadavatel, **[N]** navrženo a zadavatelem odsouhlaseno v rozhovoru, **[V]** volba autora návrhu, kterou zadavatel schvaluje s tímto dokumentem. Číselné hodnoty jsou vždy výchozí bod pro vyvažování, ne závazek.

## 1. Záměr

Hra v Unity 3D, která ukazuje, co zvládne Claude Code s Opus 5.6 [Z]. Lidé ji budou hrát sami, bez výkladu autora [Z]. Přednost proto má tutoriál, srozumitelnost, vyvážení a odolnost proti chybám [N].

Hráč je operátor jednoho tanku a střídá role řidiče, střelce a navigátora. Neaktivní role se semi-automaticky přizpůsobují situaci [Z]. Druhým pilířem je pancíř: jeho materiál, tloušťka a přídavná ochrana určují, jak se tank chová a co vydrží [Z].

### Jak poznáme úspěch [V]

- Nový hráč projde tutoriál bez cizí pomoci.
- V každé hlavní misi má hráč důvod alespoň jednou změnit roli.
- Dvě různé sestavy pancíře se hrají znatelně jinak.
- Z žádného stavu hry se nelze dostat do slepé uličky.
- Snímky ze hry působí realisticky, ne jako „low poly“.

### Co by byl neúspěch, i kdyby hra technicky fungovala

- Hráč zůstane celou dobu v jedné roli.
- Pancíř se smrskne na ubývající číslo.
- Neúspěch v misi hráče zablokuje.

## 2. Rozsah první verze

**Obsahuje:** jednu propracovanou mapu, jeden hráčův tank s vylepšeními, tutoriál, tři hlavní mise [N] ve třech obtížnostech [V], dílnu, ukládání a nastavení.

**Neobsahuje:** hru více hráčů, pěchotu [N], interiér tanku [N], zranění členů posádky, skutečná vozidla a znaky [N], skutečné platby, online služby, mobilní verzi ani ovladač [V].

Další mise a mapy se přidávají, až bude základ bavit [N].

**Prostředí:** Windows, myš a klávesnice, české texty [N]. Texty jsou v jedné tabulce, aby šlo později přidat angličtinu [V].

## 3. Průběh hry

1. Hlavní menu: Pokračovat, Nová hra (před přepsáním postupu se zeptá), Nastavení, Konec.
2. Základna: výběr mise a dílna. Tutoriál je nabídnutý první, ale není povinný [Z].
3. Mise.
4. Vyhodnocení: splněné cíle, odměna, seznam poškození.
5. Návrat na základnu: oprava, munice, vylepšení, další mise.

Mise nikdy nekončí smrtí. Po neúspěchu hráč zkusí misi znovu, nebo vybere jinou [Z].

## 4. Role

Klávesy 1, 2, 3 přepínají role okamžitě a bez pauzy. Rozdělaná činnost pokračuje [N].

| | Řidič | Střelec | Navigátor |
|---|---|---|---|
| Pohled [N] | zvenku zezadu | zaměřovač | mapa přes celou obrazovku, nebo pozorovací přístroj |
| Hráč ovládá | plyn, zatáčení, brzdu, start a vypnutí motoru, jízdní režim | věž, náměr, druh munice, kanón, kulomet, přiblížení | trasu, cíl cesty, pozorovací přístroj, označení cílů |
| Když ji hraje automat | jede po zadané trase, jinak drží poslední směr a zastaví před překážkou | brání tank, přednostně střílí na cíle označené hráčem | hlásí spatřené nepřátele a zobrazuje je na mapě, kreslí bezpečnou, ale delší trasu k úkolu |

Pravidla automatické posádky:

- **Řidič** se bez rozkazu sám nerozjede. Když tank stojí a je pod palbou, natočí čelo k největší hrozbě. To lze vypnout klávesou „držet pozici“ [V]. Při vypnutém motoru se natáčí jen s elektrickým pohonem, viz níže.
- **Řidič** umí na rozkaz sledovat označený cíl a držet si od něj odstup [V]. Rozkaz lze dát z kterékoli role.
- **Střelec** pálí jen na hrozby: na cíle, které hráč označil k útoku, na toho, kdo na tank vystřelil, a na nepřítele, který na něj míří [N]. Druh munice volí podle cíle.
- **Hlášení není rozkaz k palbě [V]:** nepřítel spatřený automatickým navigátorem se jen zobrazí. K útoku ho označuje výhradně hráč.
- **Režim palby [V]**, přepínatelný z každé role: „Nestřílet“, „Bránit se“ (výchozí, pravidla výše) a „Volná palba“ (na vše spatřené). Skrytý přesun tak automat sám neprozradí.
- **Navigátor** hlásí krátkým textem a zvukem, například „Nepřítel vpravo, 300 metrů“ [N].

**Munice pro automatického střelce [Z]:** hráč u každého druhu určí, zda ho automat smí použít: „Ano“, „Jen na označené cíle“, nebo „Ne“. Podrobnosti [V]: nastavuje se v dílně i během mise. Bezplatná munice má výchozí „Ano“, kupovaná „Jen na označené cíle“. Když povolená munice dojde, automat nestřílí a ohlásí to.

**Pozorovací přístroj [Z]:** navigátor přepíná mezi mapou a otočným periskopem, který se otáčí nezávisle na věži. Podrobnosti [V]: přístroj má přiblížení, změří vzdálenost a hráč s ním spatří nepřítele o polovinu dál než z ostatních rolí. Skrytý cíl odhalí, když ho chvíli drží ve středu obrazu. Automatický navigátor skryté cíle neodhaluje, jen hlásí běžně viditelné. Skrytý cíl se bez přístroje ukáže jen na vzdálenost do 150 m nebo krátce po vlastním výstřelu, takže misi lze dokončit i s vyřazenou optikou. Cíl, který hráč podrží půl sekundy ve středu přístroje, posádka rozpozná až na 1500 m, 20 s ho sleduje a na mapě zůstane ještě minutu vyznačené poslední místo. Je-li optika poškozená, obraz je rušený; je-li vyřazená, přístroj nefunguje a zbývá mapa.

**Výcvik posádky [Z]:** každá role má úrovně 1 až 3 a kupuje se za měnu.

| Úroveň | Střelec: rozptyl / prodleva | Řidič: rychlost na trase | Navigátor: dosah hlášení |
|---|---|---|---|
| 1 | 2,0× / 2,0× | 65 % | 60 % |
| 2 | 1,6× / 1,5× | 78 % | 75 % |
| 3 | 1,25× / 1,2× | 90 % | 90 % |

100 % (1×) je pozorný hráč, který zůstává vždy lepší [N].

**Jízdní režimy [V]:** Tichý (pomalý, hůř spatřitelný), Normální, Výkon (rychlý, zahřívá motor; přehřátý motor dočasně ztratí výkon). S vypnutým motorem je tank nejhůř spatřitelný, ale věž se otáčí pomalu.

**Vypnutý motor má přednost před automatikou [Z]:** automat motor nikdy sám nenastartuje, nesleduje cíl a bez elektrického pohonu ani nenatáčí čelo. Zadaná trasa se uloží a čeká. Posádka jen ohlásí „Pod palbou, motor stojí“ a obrazovka připomene klávesu X, která startuje motor z každé role [V].

**Elektrický pohon [Z]** je vylepšení od stupně 2. Podrobnosti [V]: s vypnutým motorem pomalu otáčí celý tank na místě a věži vrací plnou rychlost. Otáčení nezhoršuje maskování, proto ho smí použít i automatický řidič k natočení čela. Baterie vydrží asi 30 s otáčení a dobíjí se za běhu motoru.

**Priorita povelů pro podvozek [V].** Platí nejvyšší řádek, jehož podmínka je splněná:

| Pořadí | Stav | Co podvozek dělá | Co se stane s trasou nebo sledováním |
|---|---|---|---|
| 1 | Probíhá polní oprava | stojí | pozastaví se, po opravě pokračuje |
| 2 | Hráč sedí na místě řidiče | poslouchá jen hráče, bez jeho pokynu zastaví; s vypnutým motorem jen natáčení elektrickým pohonem | čeká, po půl sekundě ruční jízdy se zruší |
| 3 | Motor je vypnutý | stojí; s elektrickým pohonem smí natočit čelo, pokud není zapnuté H | čeká na start motoru |
| 4 | Zapnuté H (držet pozici) | stojí a sám se nenatáčí | čeká, vypnutím H pokračuje |
| 5 | Trasa nebo sledování cíle | plní naposledy zadaný z obou povelů, ten starší se ruší | běží |
| 6 | Po ruční jízdě bez dalšího povelu | drží poslední směr, před překážkou zastaví | žádný není |
| 7 | Věž má vyřazený pohon a střelec míří | natáčí tank tak, aby kanón mířil na cíl | žádný není |
| 8 | Tank stojí a je pod palbou | natočí čelo k největší hrozbě | žádný není |

- **Přepnutí role** samo nic neruší: trasa, sledování, H, režim palby i oprava trvají. Usednutí na místo řidiče automatiku jen pozastaví; když hráč nezačne jet a odejde, povel pokračuje.
- **Klávesa R za jízdy** tank nejdřív zastaví, potom začne oprava. Jízda posledním směrem se tím ruší a po opravě se neobnoví.
- **Sledování končí,** když je cíl vyřazený nebo zrušíš jeho označení. Když cíl zmizí z dohledu, tank dojede na místo, kde byl naposledy viděn, a zastaví.
- **Obrazovka** stále ukazuje jeden řádek se stavem řidiče a důvodem, například „Trasa čeká: držet pozici“, „Oprava pásu 9 s, potom sledování cíle“ nebo „Trasa zrušena ruční jízdou“. Stejný řádek má střelec, například „Nestřílí: šetří rezervu“.

**Ovládání [V]:**

| Vstup | Řidič | Střelec | Navigátor: mapa | Navigátor: přístroj |
|---|---|---|---|---|
| WASD | jízda | bez funkce | posun mapy | bez funkce |
| Myš | rozhlížení | věž a náměr | kurzor | otáčení přístroje |
| Levé tlačítko | bez funkce | kanón | na nepříteli označí cíl, jinde přidá bod trasy | označí cíl |
| Pravé tlačítko | bez funkce | přiblížení | odebere poslední bod trasy | přiblížení |
| Kolečko | vzdálenost kamery | stupeň přiblížení | přiblížení mapy | stupeň přiblížení |
| Mezerník | brzda | kulomet | zruší celou trasu | bez funkce |
| Q / E | režim jízdy | druh munice | bez funkce | bez funkce |
| Tab | bez funkce | bez funkce | přepne na přístroj | přepne na mapu |

Pravé tlačítko tedy v obou optických pohledech přibližuje a nikdy neoznačuje cíl [Z]. Druhé kliknutí na označený cíl označení zruší.

Společné: X motor, H držet pozici, F režim palby, C panel posádky (povolená munice), T sledovat označený cíl, R polní oprava, F1 nápověda k aktuální roli, Esc pauza. Klávesy lze v nastavení změnit.

## 5. Pancíř a ochrana

Vozidlo je fiktivní moderní tank s obecnou konstrukcí: pásy, podvozek, plátování, otočná věž, kanón, kulomet, pasivní a aktivní ochrana [Z].

### Materiál

Jeden materiál pro celé vozidlo určuje jeho základní povahu [Z].

| Materiál | Účinnost proti průbojným | Účinnost proti kumulativním | Hmotnost | Cena opravy |
|---|---|---|---|---|
| Lehká slitina | 0,5 | 0,5 | 0,5 | nízká |
| Ocel | 1,0 | 1,0 | 1,0 | nízká |
| Kompozit | 1,3 | 2,0 | 1,15 | vysoká |

Hodnoty jsou zvolené tak, aby slitina a ocel chránily při stejné hmotnosti stejně. Slitina tedy dovoluje lehčí tank, ale není zadarmo lepší. Kompozit je na kilogram účinnější, za vyšší cenu a rychlejší opotřebení.

### Zóny a zásah

Zóny: čelo, levý bok, pravý bok, záď, střecha, čelo věže, boky věže, záď věže. Každá má tloušťku ve třech stupních a vlastní stav [N].

1. Zásah do přídavné ochrany se vyhodnotí první.
2. Úhel dopadu se měří od kolmice. Průbojná střela se nad 70° odrazí, kumulativní nad 80° nevybuchne správně a neprorazí. Do výpočtu tak nikdy nevstoupí úhel nad 80° a nelze dělit nulou.
3. Účinná tloušťka = tloušťka × účinnost materiálu × stav zóny ÷ cos(úhel dopadu).
4. Průraznost průbojné střely klesá o 15 procentních bodů na každých 500 m, vždy jí ale zůstane aspoň 60 % základní hodnoty. Kumulativní má stejnou průraznost na každou vzdálenost.
5. Je-li průraznost vyšší než účinná tloušťka, střela projde a poškodí části tanku ležící za místem průrazu. Jinak se jen zhorší stav zóny. Odraz stav zóny nezhoršuje.

**Stav zóny není výdrž tanku.** Zhoršuje se jen do spodní hranice a sám o sobě tank nikdy nevyřadí [Z]. Hodnoty [V]:

| Materiál | Ztráta za zásah bez průrazu | Spodní hranice |
|---|---|---|
| Lehká slitina | 8 % | 45 % |
| Ocel | 5 % | 50 % |
| Kompozit | 10 % | 40 % |

Kompozit se drolí nejrychleji [Z]. Stav zóny se v poli opravit nedá, hráč ho ovlivní natočením jiné strany. Kulomet zóny tanku neprorazí ani nezhoršuje, ať jsou v jakémkoli stavu [V].

Průraznost je vlastnost kanónu a munice, odolnost je vlastnost pancíře.

### Munice

| Munice | Použití |
|---|---|
| Průbojná | proti pancíři, může se odrazit, s dálkou slábne |
| Kumulativní | stálá průraznost, slabá proti ERA, mřížím a kompozitu |
| Tříštivotrhavá | nejúčinnější proti stavbám, odpalovacím stanovištím, pásům a optice |
| Kulometná | proti lehkým cílům |

**Každý cíl mise lze zničit bezplatnou průbojnou municí [V].** Odpalovací stanoviště vyžaduje přibližně jeden až dva tříštivotrhavé zásahy, nebo čtyři průbojné. Základní dávka zdarma je 30 průbojných střel a plný zásobník kulometu.

**Rezerva pro hráče [V]:** posledních 15 bezplatných průbojných střel smí automat použít jen na cíle, které hráč označil. Platí i v režimu „Volná palba“. Podle výpočtu dá 15 střel hráči s 60% přesností a 60% podílem průrazů asi 95% šanci na tři průrazy, tedy na vyřazení tanku.

**Nejslabší podporovaná sestava [V]:**

| Obtížnost | Splnitelná s bezplatnou municí od |
|---|---|
| Lehká | stupeň 1, základní sestava |
| Střední | stupeň 1, základní sestava, náročnější |
| Těžká | stupeň 2, ocel o prostřední tloušťce |

Dílna u mise ukazuje doporučený stupeň. Po downgradu na stupeň 1 nemusí být Těžká hned splnitelná, vždy ale zůstává cesta zpět přes Lehkou a Střední. Povinné cíle jdou s touto sestavou prorazit alespoň z boku.

### Přídavná ochrana

| Prvek | Účinek | Omezení |
|---|---|---|
| ERA | výrazně zeslabí kumulativní zásah, průbojný jen mírně | každý blok jednou |
| APS | sestřelí přilétající raketu | 2 až 4 náboje na misi, neúčinná na střely z kanónu |
| Mříže | zeslabí rakety | neúčinné na kanón, zničí se několika zásahy |
| Maskování | nepřítel tank spatří později | výstřel a rychlá jízda účinek dočasně ruší |

ERA a mříže se umisťují na jednotlivé zóny, APS na věž, maskování na celé vozidlo.

### Hmotnost

Podvozek má limit nosnosti. Hmotnost ovlivňuje zrychlení, zatáčení a nejvyšší rychlost [N]. Dílna ukazuje dopad hned při výběru. Přetíženou sestavu nelze potvrdit [V].

## 6. Poškození částí

Tank nemá body výdrže. Poškozují se konkrétní části [Z]: motor, levý a pravý pás, pohon věže, kanón, kulomet, optika, APS a sklad munice.

| Stav | Příklad |
|---|---|
| V pořádku | plná funkce |
| Poškozeno | motor má 60 % výkonu, věž se otáčí pomalu, optika má rušený obraz |
| Vyřazeno | část nefunguje |

Zásah skladu munice nikdy nezpůsobí výbuch hráčova tanku, jen ztrátu části munice [V].

**Polní oprava [V]:** stojící tank může vyřazenou část opravit do stavu „poškozeno“. Pás trvá 15 s a není omezený, ostatní části 25 s a spotřebují jednu ze dvou opravných sad na misi.

- Během opravy lze otáčet věží a střílet, pokud se neopravuje právě tato část. Podvozek stojí a automatické natáčení čela je pozastavené.
- Jízda opravu přeruší až po podržení klávesy půl sekundy, aby ji nezrušil omyl. Dosavadní postup zůstává.
- Zásah bez průrazu opravu nepřeruší. Průraz ji zdrží o 5 s, práce ale pokračuje. (Změněno po zkoušce etapy 3, pod palbou nešlo nic dokončit.)
- Řidič (pásy, motor) a střelec (věž, kanón, kulomet, optika, APS) opravují souběžně, každý jednu část. Každá část kromě pásů stojí jednu sadu.
- S vyřazeným pohonem se věž otáčí jen ruční klikou, asi 2° za sekundu, i během opravy pohonu. Řidič proto natáčí za kanónem celý tank.
- Tank, který nemůže střílet ani jet, posádka po varování a dalším průrazu opustí a bitva končí. Platí stejné pravidlo jako pro nepřátele.
- Sada se spotřebuje až dokončením, přerušením nikdy nepropadne.
- Krátký stisk R opraví nejdůležitější vyřazenou část (pás, motor, kanón, věž, optika, ostatní), podržení R nabídne výběr.

**Neúspěch mise [N]:** posádka se stáhne, když tank nemůže pokračovat, tedy
- mise ještě vyžaduje jízdu a pohyb je nenávratně ztracený,
- mise ještě vyžaduje ničení, tank už nemá zbraň ani munici, která na zbývající cíl stačí, a nejde to opravit,
- selže cíl mise (čas, únik nebo průjezd nepřítele),
- hráč sám zvolí ústup.

**Nenávratně ztracený pohyb [V]** znamená jediné: motor je vyřazený a nezbývá žádná opravná sada. Vyřazený pás jím není, protože jde vždy opravit bez sady. Vypnutý motor také ne, protože jde nastartovat.

Rozhoduje, co mise ještě potřebuje [V]: nehybný tank s funkčním kanónem může bránit most dál. Hra důvod neúspěchu vždy vysvětlí.

**Vyřazení nepřítele [V]:** nepřátelé používají stejné zóny a části, ale v poli se neopravují. Nepřítel je vyřazený, když nastane jedno z toho:
- má vyřazenou hlavní zbraň a zároveň nemůže jet,
- průraz zasáhne sklad munice (nepřátelské vozidlo může vybuchnout),
- utrpí čtyři průrazy, potom posádka vozidlo opustí. (Původně tři. Zvýšeno v etapě 3 podle simulace, viz `docs/etapa-3-boj/zkouska.md`.)

Nepřítel jen bez hlavní zbraně ustupuje. Nepřítel, který jen nemůže jet, dál střílí.

**Zobrazení:** silueta tanku na obrazovce barevně ukazuje stav zón i částí. Každý zásah má krátkou hlášku s důvodem, například „Odraz, čelo“ nebo „Průraz, pravý bok, motor poškozen“.

## 7. Nepřátelé

Kanóny i rakety, jen vozidla a pevná stanoviště [N].

| Nepřítel | Zbraň | Úloha |
|---|---|---|
| Lehké průzkumné vozidlo | kulomet | rychlý cíl, označuje hráče ostatním |
| Tank | kanón | rovnocenný soupeř |
| Raketové vozidlo | řízené rakety | hrozba zdálky, slabý pancíř |
| Pevné odpalovací stanoviště | řízené rakety | hlídá prostor |

Spatření závisí na vzdálenosti, přímé viditelnosti, porostu, maskování, rychlosti a výstřelu. Stejná pravidla platí pro obě strany.

## 8. Mise

Mapa má hratelnou plochu přibližně 1,2 × 1,2 km: pole, les, kopec s výhledem, poničená vesnice a řeka s mostem jako přirozeným úzkým místem [V].

### Tutoriál

Běžné mise s nízkou náročností, zobrazovanými nápovědami a delším časem na rozhodnutí [Z]. Nejsou povinné [Z]. Při nápovědě se hra zpomalí [N]. Každá trvá 3 až 5 minut [V].

| Mise | Učí |
|---|---|
| 1. Rozjezd | řidič: motor, režimy, dojezd do cíle |
| 2. Střelnice | střelec: míření, munice, kulomet, úhel dopadu |
| 3. Průzkum | navigátor: trasa, pozorovací přístroj, označení cíle, předání střelci |
| 4. Pod palbou | střídání rolí, natočení čela, polní oprava, potom první návštěva dílny |

### Hlavní mise

Každá trvá asi 8 až 12 minut [V].

| Mise | Cíl | Proč střídat role |
|---|---|---|
| Najdi a znič | najít a zničit skryté stanoviště | navigátor hledá pozorovacím přístrojem, řidič se skrytě přiblíží, střelec ničí |
| Uzavři průjezd | zabránit nepřátelskému tanku projet přes most | řidič volí postavení a natočení pancíře, střelec brání dva směry, navigátor hledá skryté raketové vozidlo |
| Pronásledování | dostihnout a vyřadit prchající vozidlo | řidič honí, navigátor zkracuje cestu, střelec střílí za jízdy |

Konec misí [V]:

- **Najdi a znič:** splněno zničením stanoviště. Stráží ho lehké vozidlo a jeden tank.
- **Uzavři průjezd:** cílem je zabránit hlavnímu tanku přejet most. Tři vlny přijíždějí ze dvou směrů, hlavní tank jede v poslední. Od druhé vlny ostřeluje most a jeho okolí z dálky skryté raketové vozidlo [Z]. Automatický navigátor hlásí jen směr přilétající rakety, polohu odhalí hráč přístrojem. Na všech obtížnostech je přítomné, na Lehké střílí zřídka. Jeho zničení není podmínkou splnění [V]. Splněno, jakmile je hlavní tank vyřazený, znehybněný nebo na ústupu, i když ještě střílí; ostatní nepřátelé se pak stáhnou. Vyřazení předchozích vln podmínkou není, další vlna přijede po vyřazení předchozí nebo po časovém limitu. Neúspěch, když hlavní tank přejede most. Obrazovka ukazuje „Zabraň hlavnímu tanku přejet most“, číslo vlny a stav hlavního tanku.
- **Pronásledování:** cíl ujíždí po okruhu cest ve třech úsecích a mezi nimi zastavuje u krytí svého doprovodu, takže ho dožene i nevycvičený řidič. Splněno vyřazením; znehybnění stačí. Neúspěch, když cíl po třetím úseku opustí mapu.

Podmínky splnění a neúspěchu jsou na všech obtížnostech stejné [V]. „Vyřazený“ a „splněný cíl“ jsou dvě různé věci: znehybněný nepřítel může cíl mise splnit, a přitom dál střílet.

**Obtížnosti [V]:** každá mise má tři: Lehká, Střední, Těžká. Liší se rozmístěním, počtem a výbavou nepřátel, mapa a cíl zůstávají. Lehká je dostupná od začátku u všech tří misí, vyšší se odemkne splněním nižší. Celkem jde o devět úkolů. Počty nepřátel výše platí pro Střední; Lehká má v ostatních ohledech nepřátel méně, Těžká více a s lepší ochranou.

Nápovědy u prvků (tooltipy) fungují v celé hře [Z], nejen v tutoriálu, a dají se vypnout.

## 9. Peníze, opravy a stupně vozidla

- Za splněnou misi hráč získá herní měnu na opravy, munici a vylepšení [Z].
- **Nejdřív oprava, potom nákupy [V]:** dokud není vozidlo opravené, dílna neprodává vylepšení ani výcvik.
- **Doporučená rezerva [V]:** dílna ukazuje částku, která pokryje dvě nejdražší opravy po neúspěchu na nejvyšší odemčené obtížnosti. Když by nákup nechal hráči méně, upozorní ho, ale nezakáže to.
- Uložené vybavení lze prodat za polovinu ceny [V], takže pár chybějících mincí nemusí stát celý stupeň.
- První splnění každé obtížnosti vynáší plnou odměnu, vyšší obtížnost vynáší více. Opakované splnění téže obtížnosti vynáší 50 % [V].
- První splnění výukové mise vynáší malou odměnu, opakování nic. Vstup na základnu sám nic nevyplácí. Nabídne tlačítko „Přeskočit tutoriál“, které po potvrzení vyplatí odměnu za všechny dosud nevyplacené výukové mise. U každé mise se ukládá, zda už byla vyplacená, ve stejném okamžiku jako peníze. Přeskočené mise jdou zahrát později, ale už bez odměny [V].
- Do výukové mise jede vždy dočasně opravená a vyzbrojená kopie vozidla v aktuální sestavě. Po misi se vrátí původní stav včetně poškození a zásob. Výuka je tak dostupná i s neopraveným tankem, nic nestojí, ale ani neopravuje zdarma [V].
- Neúspěšná mise nevynáší nic, ale oprava po ní stojí jen polovinu [Z].
- Koupené materiály, tloušťky a ochrana hráči zůstávají a sestavu může měnit zdarma [V].
- Poškození musí být před další hlavní misí opraveno [Z], a to po úspěchu i neúspěchu. Doplnění munice, ERA a APS je dobrovolné. Základní dávka průbojné munice je vždy zdarma, aby šla mise vždy hrát [V].

**Stupně vozidla [V]:** 1 až 4. Vyšší stupeň zvyšuje nosnost podvozku, výkon motoru a průraznost kanónu. Zpřístupňuje:

| Stupeň | Nově dostupné |
|---|---|
| 1 | slitina a ocel, mříže, maskování |
| 2 | ERA, elektrický pohon |
| 3 | kompozit |
| 4 | APS |

Vedle stupňů se samostatně kupují tloušťky zón, materiál, přídavná ochrana a výcvik posádky.

**Oprava za downgrade [Z]:** když hráči nestačí peníze, může nechat vozidlo opravit výměnou za snížení o jeden stupeň. Vybavení, které nižší stupeň nedovoluje nebo neunese, se uloží do skladu a po návratu na vyšší stupeň je znovu k dispozici [V]. Výcvik posádky i peníze zůstávají. Návrat na stupeň, který už hráč jednou měl, stojí 40 % původní ceny [Z]. Downgrade se nabídne, jen když peníze na opravu opravdu nestačí [V].

**Sestava po downgradu [V]** se upraví vždy stejně a dílna ukáže, co změnila:
1. Do skladu jde vše, co nižší stupeň nedovoluje. Kompozit nahradí ocel, kterou hráč vlastní od začátku.
2. Je-li tank stále přetížený, odebírá se postupně APS, ERA, mříže a maskování.
3. Nestačí-li to, snižuje se tloušťka po jednom stupni v pořadí záď, střecha, záď věže, boky, boky věže, čelo, čelo věže.

Základní sestava (ocel, nejmenší tloušťka, bez doplňků) se vždy vejde do nosnosti stupně 1. Hráč pak může sestavu zdarma změnit.

**Nouzová oprava [N]:** na stupni 1 se při nedostatku peněz vozidlo opraví za to, co hráči zbývá, třeba za nulu.

**Orientační ekonomika [V]**, v násobcích odměny za Lehkou obtížnost:

| Položka | Hodnota |
|---|---|
| Odměna Lehká / Střední / Těžká | 1,0 / 1,5 / 2,2 |
| Běžná oprava po úspěchu | 20 až 40 % odměny dané mise |
| Oprava po neúspěchu | 10 až 20 % odměny dané mise |
| Stupeň 2 / 3 / 4 | 1,2 / 1,8 / 2,4 |
| Návrat na stupeň 2 / 3 / 4 | 0,48 / 0,72 / 0,96 |

Pravidlo pro vyvažování: dva neúspěchy za sebou nesmí stát víc než jednu splněnou misi téže obtížnosti a návrat na stupeň musí v čisté měně vždy stát víc než oprava, které se hráč downgradem vyhnul. Odměna se připisuje před opravou a oprava po úspěchu nikdy nepřesáhne 40 % odměny, a to ani u kompozitu. Peníze na ni proto po úspěchu nikdy nechybí a downgrade přichází v úvahu jen po neúspěchu, kdy oprava stojí nejvýš 0,44 a nejlevnější návrat 0,48.

Zjednodušený výpočet (20 000 náhodných průchodů) ukázal, že samotné slevy slabšímu hráči nepomohou, protože všechno utratí za vyšší stupeň. Spolu s rezervou klesl počet downgradů za průchod u průměrného hráče z 2,3 na 0,3 a u slabšího z 3,3 na 1,0. Skutečné hodnoty se ověří při ladění.

## 10. Vzhled a zvuk

- Realistické prostředí ve směru World of Tanks, žádné „low poly“ [Z]. Stejnou úroveň jako World of Tanks návrh neslibuje.
- Tank se modeluje v Blenderu. Zóny pancíře, věž, kanón, kola, pásy, bloky ERA, mříže a APS jsou samostatné části, aby byla sestava i poškození vidět. Nepřátelské tanky z něj odvodí varianty [V].
- Povrchy a zvuky pocházejí z CC0 zdrojů [Z], například Poly Haven a ambientCG. Každé stahování se předem ohlásí se zdrojem a velikostí a zadavatel ho odsouhlasí. Původ se zapisuje do `Assets/CREDITS.md`.
- Znaky, ikony a plakáty vytvoří Nano Banana 3 na Everbot.ai. Zadavatel se přihlašuje sám ve viditelném okně prohlížeče. Když to nepůjde, dostane hotové prompty a obrázky vloží do `Assets` ručně [Z].
- Zvuky: motor podle otáček, pásy, věž, výstřely, zásah, odraz, průraz, okolí. Hlášení posádky jsou text a krátký zvukový signál, namluvené hlasy v první verzi nejsou [V].

## 11. Přístupy ke stavbě

| Přístup | Pro | Proti |
|---|---|---|
| A) Nejdřív hratelnost, potom vzhled | levné změny, brzy je jasné, jestli hra baví | dlouho nevypadá dobře, riziko modelu se ukáže pozdě |
| B) Nejdřív jedna mise ve finální kvalitě | brzy je co ukázat | změny pancíře znamenají předělávání modelu |
| **C) Hratelnost napřed a vedle ní včasná zkouška vzhledu** | obě velká rizika se prověří včas | víc práce na začátku, část zkoušky se možná zahodí |

**Zadavatel vybral C.** Hotová tanková sada z Asset Store byla vyřazena: střídání rolí a zónový pancíř by se do ní těžko vestavovaly a hůř by ukázala schopnosti Claude Code.

## 12. Etapy

Každá končí spustitelnou verzí [N].

1. **Základ a jízda:** repozitář Git s LFS, tank z jednoduchých tvarů, tři role, automatický řidič a střelec, zkušební plocha.
2. **Zkouška vzhledu, souběžně s etapou 1:** tank v Blenderu a kousek krajiny ve finálním stylu. Zadavatel posoudí snímky ze hry (celek, detail, pohled řidiče) a rozhodne: pokračovat, upravit, nebo hledat hotový model s vhodnou licencí.
3. **Boj:** zóny pancíře, munice, přídavná ochrana, poškození částí, nepřátelé.
4. **Zkouška celé smyčky:** mise, vyhodnocení, oprava, další pokus. Stačí hrubá mapa, průzkumná situace a zjednodušená obrana mostu. Zkouší ji člověk, který hru nezná a nedostane výklad.
5. **Mise a dílna:** tři hlavní mise ve třech obtížnostech na hrubé mapě, odměny, opravy, stupně, ukládání.
6. **Tutoriál a srozumitelnost:** čtyři výukové mise, tooltipy, hlášení, nastavení.
7. **Finální vzhled a zvuk:** mapa, modely, povrchy, efekty, zvuky.
8. **Ladění a sestavení:** vyvážení, výkon, zkouška s lidmi, kteří hru neznají, verze pro Windows.

Etapa 7 nezačne, dokud zadavatel nerozhodne o výsledku etapy 2. Etapa 5 nezačne, dokud zkouška v etapě 4 neodpoví na otázky v části 16.

## 13. Technická omezení

- Projekt: Unity 6000.7.1f1, URP 17.7, Input System a Cinemachine 3.1.8 jsou už nainstalované. Doplní se AI Navigation.
- Hráč i automatická posádka ovládají tank stejnými povely, nepřátelé používají stejný základ [N].
- Výpočty průrazu, poškození, hmotnosti a ekonomiky jsou oddělené od scény, aby šly automaticky testovat [V].
- Hodnoty pro vyvažování jsou v datových souborech, ne v kódu [V].
- Rozhraní hry: uGUI [V].
- Fyzika: jedno tuhé těleso, odpružení paprsky pod koly a samostatná síla na levý a pravý pás [V].
- Výkon: 60 snímků za sekundu v 1080p na RTX 3070 s 8 GB paměti. Nižší předvolba kvality pro slabší počítače [V].
- Ukládání: jeden místní profil, automaticky po misi a po každé změně v dílně. Uprostřed mise se neukládá; ukončení mise se počítá jako ústup [V].
- Sestavení: Windows 64bit, Mono. Modul IL2CPP není nainstalovaný a není potřeba [V].

## 14. Co se nechává na staviteli

Přesné hodnoty vyvážení, rozložení mapy, vzhled obrazovek (podoba HUD a dílny se ukáže zadavateli předem), vnitřní členění kódu, chování nepřátel v detailu, efekty a výběr konkrétních CC0 souborů.

## 15. Rizika

| Riziko | Opatření |
|---|---|
| Model tanku nebude dost realistický | etapa 2, záložní hotový model |
| Automatická posádka bude nudná, nebo otravná | zkoušet od etapy 1, hodnoty v datech |
| Hráč se bude bát zkoušet těžší mise | poloviční oprava po neúspěchu, levný návrat na stupeň, zkoušení sestav na výukových misích |
| Hráč neporozumí pancíři | hláška po každém zásahu, výuka v misích 2 a 4 |
| Generování obrázků nebude dostupné | ruční zadání promptů |
| Rozsah naroste | první verze je uzavřená seznamem v části 2 |

## 16. Ověřování

### Automatické testy pravidel

| Oblast | Situace | Očekávaný výsledek |
|---|---|---|
| Nehybnost | vyřazený pás, nula sad | mise pokračuje, pás jde opravit |
| | funkční vypnutý motor | mise pokračuje |
| | vyřazený motor, nula sad, zbývá povinný přesun | neúspěch s vysvětlením |
| | totéž při obraně mostu s funkčním kanónem | mise pokračuje |
| Most | hlavní tank znehybněný, ale střílí | splněno |
| | hlavní tank vyřazený, raketové vozidlo zůstalo | splněno |
| Povely | trasa, sledování, H, přepnutí role, oprava, vypnutí H | po opravě tank stojí kvůli H, po vypnutí H sleduje cíl, trasa je zrušená |
| | totéž, oprava přerušená ruční jízdou | sledování zrušené, obrazovka uvádí důvod |
| | palba na tank s vypnutým motorem | motor zůstane vypnutý, čelo se natočí jen s elektrickým pohonem a bez H |
| Munice | automat vystřílí svůj podíl | 15 střel zůstane, na označený cíl je použije |
| Tutoriál | vstup na základnu, částečné dohrání, přeskočení, pozdější dohrání, načtení hry | každá lekce vyplacená nejvýš jednou |
| | výuka s neopraveným tankem | jde spustit, původní poškození zůstane |
| Downgrade | nula peněz, poškozený tank, sestava neplatná na nižším stupni | platná sestava a dostupná Lehká obtížnost |
| | libovolná sestava, stupeň a poškození | nikdy nevznikne stav bez hratelné mise |

### Otázky pro hraní s lidmi

Etapa 4, hráč bez výkladu:
- Pozná, kdo právě řídí, proč automat nestřílí, proč mise skončila a jak znovu vyjet s nulou na účtu?
- Přepnul na navigátora sám od sebe, a proč? Automat nabízí bezpečnou delší trasu, ruční plánování má umožnit kratší cestu nebo lepší místo k zachycení. Když lidé roli nevyužijí, změní se její náplň, přepnutí se nevynucuje.

Etapy 3 a 5, vyvážení:
- Hrají se slitina, ocel a kompozit odlišně při stejné nosnosti a podobném rozpočtu?
- Nepřebíjí pravidlo tří průrazů význam poškození konkrétních částí? Pokud většina nepřátel končí jen počtem průrazů, limit se zvýší nebo zruší.

## 17. Přání zadavatele po etapě 5

Zapsáno 28. 12. 2026. Přesná podoba se schválí v plánu dané etapy.

- **Jazyk hry [N], ke zvážení:** kromě češtiny angličtina, případně ruština a ukrajinština. Všechny texty už jsou v jedné tabulce, takže půjde o další sloupce, písmo s azbukou a volbu v nastavení. Nastavení vznikne v etapě 6, překlady až po ní, kdy budou texty hotové.
- **Povrchy staveb a krytů [N]:** domy, valy, most a okraje mapy nesmí zůstat jednobarevné kvádry. Etapa 7.
- **Úsporný režim [N]:** jednodušší zobrazení pro slabší grafické karty, volitelné v nastavení. Plná podoba musí zůstat vizuálně propracovaná, aby šlo hru prezentovat. Etapa 7, zároveň s finálním vzhledem, a změřit.
