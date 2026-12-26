"""Zkrátí výstup testů z Unity: chyby vypíše, na posledním řádku souhrn."""
import json, sys

def collect(node, out):
    if isinstance(node, dict):
        if "fullName" in node and "status" in node and not node.get("children"):
            out[node["fullName"]] = node
        for value in node.values():
            collect(value, out)
    elif isinstance(node, list):
        for value in node:
            collect(value, out)

text = sys.stdin.read()
found, decoder, i = {}, json.JSONDecoder(), 0
while i < len(text):
    if text[i] in "{[":
        try:
            node, i = decoder.raw_decode(text, i)
            collect(node, found)
            continue
        except ValueError:
            pass
    i += 1
bad = [t for t in found.values() if t["status"].lower() not in ("passed", "skipped")]
for t in bad:
    print("FAIL", t["fullName"].replace("TankDestroyer.Tests.", ""))
    print("    ", " ".join((t.get("message") or "").split())[:400])
print(f"{sys.argv[1]}: {len(found) - len(bad)}/{len(found)} passed")
if not found:
    print(text[:800])
sys.exit(1 if bad or not found else 0)
