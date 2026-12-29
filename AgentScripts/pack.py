"""Packs Builds/Konecna into Builds/TankDestroyer.zip, without saves, records of sessions and debugging files of Unity."""
import os, sys, zipfile
root = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Builds")
source, target = os.path.join(root, "Konecna"), os.path.join(root, "TankDestroyer.zip")
count = 0
with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for folder, folders, files in os.walk(source):
        folders[:] = [f for f in folders if f != "Zaznamy" and "ButDontShipIt" not in f and "DoNotShip" not in f]
        for name in files:
            path = os.path.join(folder, name)
            z.write(path, os.path.join("TankDestroyer", os.path.relpath(path, source)))
            count += 1
names = zipfile.ZipFile(target).namelist()
wrong = [n for n in names if any(w in n.lower() for w in ("zaznam", "postup", "nastaveni", ".pdb", ".log"))]
print(f"{count} files, {os.path.getsize(target) / 1048576:.0f} MB, should not be there: {wrong}")
sys.exit(1 if wrong else 0)
