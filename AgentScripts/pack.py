"""Makes the files for itch.io from Builds/Konecna: Builds/Release/TankDestroyer-<version>-windows.zip and TankDestroyer-setup-<version>.exe.
Both hold the same files, without saves, records of sessions and debugging files of Unity. The version is the one inside the built game.
python AgentScripts/pack.py            both
python AgentScripts/pack.py zip|setup  only one of them"""
import glob, hashlib, os, re, shutil, subprocess, sys, zipfile
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SOURCE, RELEASE, PACKAGE = (os.path.join(ROOT, *p) for p in (("Builds", "Konecna"), ("Builds", "Release"), ("ArtSource", "package")))
STAGE = os.path.join(RELEASE, "stage", "TankDestroyer")
NEEDED = ["TankDestroyer.exe", "UnityPlayer.dll", "README.txt", "Licences/CREDITS.md", "Licences/LiberationSans-OFL.txt", "Licences/RobotoCondensed-OFL.txt"]


def version():
    """A build made before the last commit would carry another number than git says now, so ask the game."""
    data = open(os.path.join(SOURCE, "TankDestroyer_Data", "globalgamemanagers"), "rb").read()
    found = {m.decode() for m in re.findall(rb"(?<![\d.])0\.\d+\.\d+(?![\d.])", data)}
    if len(found) != 1 or found == {"0.0.0"}:
        sys.exit(f"The build has no clear version: {found or 'none'}. Build it with AgentScripts/BuildPlayer.cs.")
    return found.pop()


def stage():
    shutil.rmtree(os.path.dirname(STAGE), ignore_errors=True)
    shutil.copytree(SOURCE, STAGE, ignore=lambda folder, names: [n for n in names if n == "Zaznamy" or "ButDontShipIt" in n or "DoNotShip" in n])
    shutil.copy(os.path.join(PACKAGE, "README.txt"), STAGE)
    files = [os.path.relpath(f, STAGE).replace("\\", "/") for f in glob.glob(STAGE + "/**", recursive=True) if os.path.isfile(f)]
    wrong = [f for f in files if any(w in f.lower() for w in ("zaznam", "postup", "nastaveni", ".pdb", ".log"))] + [f"missing {f}" for f in NEEDED if f not in files]
    if wrong:
        sys.exit(f"Not released: {wrong}")
    return files


def make_zip(target, files):
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for f in files:
            z.write(os.path.join(STAGE, f), "TankDestroyer/" + f)


def make_setup(number):
    places = [os.path.join(os.environ.get(v, ""), *p) for v, p in (("LOCALAPPDATA", ("Programs",)), ("ProgramFiles", ()), ("ProgramFiles(x86)", ()))]
    compilers = [c for p in places for c in sorted(glob.glob(os.path.join(p, "Inno Setup *", "ISCC.exe")), reverse=True)]
    if not compilers:
        sys.exit("Inno Setup is not installed.")
    from PIL import Image
    icon = os.path.join(RELEASE, "stage", "setup.ico")
    pictures = [Image.open(os.path.join(ROOT, "Assets/Game/Pictures/Icon", f"Icon_{s}.png")).convert("RGBA") for s in (256, 128, 64, 48, 32, 16)]
    pictures[0].save(icon, sizes=[p.size for p in pictures], append_images=pictures[1:])
    subprocess.run([compilers[0], "/Qp", f"/DVersion={number}", f"/DSource={STAGE}", f"/DOutput={RELEASE}", f"/DIcon={icon}", os.path.join(PACKAGE, "setup.iss")], check=True)


if __name__ == "__main__":
    wanted = sys.argv[1:] or ["zip", "setup"]
    number = version()
    files = stage()
    made = []
    if "zip" in wanted:
        made.append(os.path.join(RELEASE, f"TankDestroyer-{number}-windows.zip"))
        make_zip(made[-1], files)
    if "setup" in wanted:
        make_setup(number)
        made.append(os.path.join(RELEASE, f"TankDestroyer-setup-{number}.exe"))
    shutil.rmtree(os.path.dirname(STAGE))
    print(f"version {number}, {len(files)} files")
    for path in made:
        digest = hashlib.sha256(open(path, "rb").read()).hexdigest()
        print(f"{os.path.relpath(path, ROOT)}  {os.path.getsize(path) / 1048576:.0f} MB  sha256 {digest}")
