"""Makes the tables of the languages from a.txt and b.txt ("key~English~Russian~Ukrainian") and checks them against the Czech original.
python tables.py            writes Assets/Game/Resources/Texts/{en,ru,uk}.csv
python tables.py sentences  writes docs/etapa-8-jazyky/vety.md, every sentence made of more texts
python tables.py export     writes docs/etapa-8-jazyky/kontrola-<language>.csv for native readers
python tables.py import ru file.csv   takes over the corrections of a reader"""
import csv, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
LANGUAGES = ("en", "ru", "uk")
NAMES = {"en": "English", "ru": "Русский", "uk": "Українська"}


def czech():
    lines = open(f"{ROOT}/Assets/Game/Data/texts.csv", encoding="utf-8-sig").read().splitlines()[1:]
    return dict(line.split(";", 1) for line in lines if line.strip())


def load():
    table = {}
    for part in ("a.txt", "b.txt"):
        for line in open(f"{HERE}/{part}", encoding="utf-8").read().splitlines():
            if not line.strip():
                continue
            key, *texts = line.split("~")
            assert len(texts) == 3, f"{part}: {line[:80]}"
            assert key not in table, f"twice: {key}"
            table[key] = dict(zip(LANGUAGES, texts), part=part)
    return table


def problems(cs, table):
    marks = lambda t: (sorted(re.findall(r"\{\d[^}]*\}", t)), sorted(re.findall(r"\[[A-Z][^\]]*\]", t)), t.count("|"))
    wanted = {k for k in cs if not k.startswith("log.")}
    out = [f"missing {k}" for k in cs if k in wanted and k not in table] + [f"unknown {k}" for k in table if k not in wanted]
    for k, row in table.items():
        if k not in cs:
            continue
        for l in LANGUAGES:
            if marks(row[l]) != marks(cs[k]):
                out.append(f"{l} {k}: marks {marks(row[l])} instead of {marks(cs[k])}")
            if row[l] != row[l].strip() and not cs[k].startswith(","):
                out.append(f"{l} {k}: spaces")
            if cs[k][-1:] in ".?!…:" and row[l][-1:] != cs[k][-1:] or cs[k][-1:] not in ".?!…:" and row[l][-1:] in ".?!:":
                out.append(f"{l} {k}: ends differently: {row[l][-20:]}")
        if re.search("[а-яёіїєґ]", row["en"], re.I):
            out.append(f"en {k}: Cyrillic")
        if re.search("[іїєґ]", row["ru"], re.I):
            out.append(f"ru {k}: Ukrainian letters")
        if re.search("[ыэъё]", row["uk"], re.I):
            out.append(f"uk {k}: Russian letters")
    return out


def sentences(cs, table):
    """Every sentence the program puts together from more texts, in all languages side by side."""
    say = {"cs": lambda k: cs[k], **{l: (lambda k, l=l: table[k][l]) for l in LANGUAGES}}
    keys = {"Common/Engine": "X", "Common/Repair": "R", "Common/Hold": "V"}
    def fill(text, *values):
        text = re.sub(r"\{(\d)(:[^}]*)?\}", lambda m: str(values[int(m[1])]), text)
        return re.sub(r"\[([^\]]+)\]", lambda m: keys.get(m[1], m[1]), text)
    capital = lambda t: t[:1].upper() + t[1:]
    parts = sorted({k.split(".")[1] for k in cs if k.startswith("part.")})
    zones = [k for k in cs if k.startswith("zone.")]
    rows = []
    add = lambda what, make: rows.append((what, [make(say[l]) for l in ("cs",) + LANGUAGES]))
    for p in parts:
        add("Řidič opravuje", lambda t: fill(t("driver.repair"), t(f"part.{p}.of"), 25) + t("driver.repair.then_route"))
        add("Řidič opravuje a pak stíhá", lambda t: fill(t("driver.repair"), t(f"part.{p}.of"), 25) + t("driver.repair.then_follow"))
        add("Zdržená oprava", lambda t: fill(t("driver.repair"), t(f"part.{p}.of"), 25) + t("driver.repair.delayed"))
        add("Opraveno", lambda t: fill(t("repair.done"), t(f"part.{p}")))
        for state in ("damaged", "disabled"):
            add("Seznam škod", lambda t: capital(t(f"part.{p}.{state}")))
            add("Zásah našeho tanku", lambda t: f'{t("hit.penetrated")}, {t(zones[0])}, {t(f"part.{p}.{state}")}')
    for p in ("engine", "lefttrack"):
        for k in ("driver.broken", "driver.broken.no_kit", "driver.route.broken", "driver.follow.broken"):
            add("Řidič stojí", lambda t: fill(t(k), t(f"part.{p}.disabled")))
    for z in zones:
        for k in ("hit.bounced", "hit.stopped", "hit.penetrated", "hit.dud"):
            add("Zásah našeho tanku", lambda t: f"{t(k)}, {t(z)}")
        for k in ("hit.era", "hit.slats"):
            add("Zásah našeho tanku", lambda t: f'{t("hit.stopped")}, {t(z)}, {t(k)}')
    for k in ("target.bounced", "target.stopped", "target.penetrated", "target.dud"):
        for s in ("target.is.damaged", "target.is.nearlyout"):
            add("Zásah cíle", lambda t: f"{t(k)}, {t(s)}")
    for k in [k for k in cs if k.startswith(("missile.from", "fire.from"))]:
        add("Varování", lambda t: f'{t(k)}, {t("crew.engine_off")}')
    for k in [k for k in cs if k.startswith("contact.")]:
        add("Hlášení posádky", lambda t: fill(t(k), 300))
    for mode in ("mode.quiet", "mode.normal", "mode.power", "engine.off", "engine.overheated"):
        add("Stav pohonu", lambda t: f'{t(mode)}, {fill(t("hud.heat"), 45)}')
    for a in ("armorpiercing", "heat", "highexplosive", "machinegun"):
        add("Popis střeliva", lambda t: f'{t("ammo." + a)}: {t(f"ammo.{a}.detail")}')
        for u in ("yes", "markedonly", "no"):
            add("Poznámka u střeliva", lambda t: f'{t("ammo." + a)}: {t(f"ammo.{a}.detail")}. {fill(t("note.crew_use"), t("use." + u).lower())}')
    for m in ("findanddestroy", "holdthebridge", "pursuit"):
        for d in ("easy", "medium", "hard"):
            add("Zadání mise", lambda t: f'{t("briefing.title")}, {t("difficulty." + d).lower()}: {t(f"mission.{m}.{d}")}')
            add("Poznámka na základně", lambda t: f'{t("difficulty." + d)}: {t(f"mission.{m}.{d}")}')
    done, out = set(), []
    for what, texts in rows:
        if tuple(texts) not in done:
            done.add(tuple(texts))
            out.append(f"| {what} | " + " | ".join(texts) + " |")
    return ("# Skládané věty\n\nVěty, které hra skládá z více textů. Tabulku vyrábí `python ArtSource/texts/tables.py sentences`.\n\n"
            "| Kde | Čeština | English | Русский | Українська |\n|---|---|---|---|---|\n" + "\n".join(out) + "\n")


def main():
    cs, table = czech(), load()
    if sys.argv[1:2] == ["import"]:
        language, path = sys.argv[2:4]
        changed = 0
        for row in csv.reader(open(path, encoding="utf-8-sig", newline=""), delimiter=";"):
            better = row[3].strip() if len(row) >= 4 and row[0] in table else ""
            if "~" in better or "\n" in better:
                sys.exit(f"{row[0]}: a line break or ~ in the correction, nothing was changed")
            if better and better != table[row[0]][language]:
                table[row[0]][language] = better
                changed += 1
        bad = problems(cs, table)
        if bad:
            sys.exit("\n".join(bad) + "\nnothing was changed")
        for part in ("a.txt", "b.txt"):
            with open(f"{HERE}/{part}", "w", encoding="utf-8", newline="\n") as f:
                f.writelines("~".join([k, *(r[l] for l in LANGUAGES)]) + "\n" for k, r in table.items() if r["part"] == part)
        print(changed, "corrections")
    bad = problems(cs, table)
    print("\n".join(bad) or f"{len(table)} texts are fine")
    if bad:
        sys.exit(1)
    os.makedirs(f"{ROOT}/docs/etapa-8-jazyky", exist_ok=True)
    if sys.argv[1:2] == ["sentences"]:
        with open(f"{ROOT}/docs/etapa-8-jazyky/vety.md", "w", encoding="utf-8", newline="\n") as f:
            f.write(sentences(cs, table))
        return
    if sys.argv[1:2] == ["export"]:
        for l in LANGUAGES:
            with open(f"{ROOT}/docs/etapa-8-jazyky/kontrola-{l}.csv", "w", encoding="utf-8-sig", newline="") as f:
                w = csv.writer(f, delimiter=";")
                w.writerow(["key", "Čeština", NAMES[l], "Oprava / correction"])
                w.writerows([k, cs[k], table[k][l], ""] for k in cs if k in table)
        return
    os.makedirs(f"{ROOT}/Assets/Game/Resources/Texts", exist_ok=True)
    for l in LANGUAGES:
        with open(f"{ROOT}/Assets/Game/Resources/Texts/{l}.csv", "w", encoding="utf-8", newline="\n") as f:
            f.write("key;text\n" + "".join(f"{k};{table[k][l]}\n" for k in cs if k in table))


main()
