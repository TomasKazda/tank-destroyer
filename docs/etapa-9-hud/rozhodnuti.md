# Etapa 9: co jsem rozhodl jinak nebo navíc proti návrhu a plánu

- **Panely jsou téměř neprůhledné** (98,5 %). Barvy se skládají v lineárním prostoru, takže při 93 % z náčrtu prosvítala louka a text se špatně četl.
- **Na roli reaguje celý řádek posádky**, nejen její název.
- **Povolení munice na mapě** stojí pod názvem střely, vedle něj by se nevešlo rusky.
- **Hlášení na mapě** jsou o 40 bodů níž, aby nezakryla nadpis s přepínačem.
- **Nadpis Mapa a Periskop** je i přepínač, jde na něj kliknout.
- **Když role nemá panel, o kterém mluví výuka,** rámeček ukáže na panel posádky, kde se role mění.
- **Písmo** je proměnný soubor, ze kterého Unity bere základní řez. Tloušťku přidává materiál. Šipky dodává Liberation Sans.
- **Tenké linky** mají vždy aspoň jeden bod obrazovky, jinak by na malém rozlišení zmizely.
- **V nastavení během mise** je HUD skrytý, nadpisy by se překrývaly.
- **Panely na základně a v dílně** jsou tmavší a vedlejší text světlejší než v boji, protože pod nimi prosvítá obrázek.
- **Seznam nepřátel** píše „mimo dohled“ a „označeno“, aby text seděl ke všem rodům.
- **`HudPictures`** je nástroj, ne test: uloží snímky všech pohledů do `Temp/hud`. Spouští se jen jménem, například `AgentScripts/test.sh playmode HudPictures.Czech`.

Trailer ukazuje starý HUD, záběr se střídáním rolí se musí natočit znovu.
