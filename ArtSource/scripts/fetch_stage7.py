"""Downloads the files approved in docs/etapa-7-vzhled/ke-stazeni.md (Poly Haven part) and checks their md5."""
import hashlib, json, os, sys, urllib.request
from concurrent.futures import ThreadPoolExecutor
out = sys.argv[1]
UA = {'User-Agent': 'asset-fetch/1.0'}
TEX = ['cracked_concrete_wall','clay_roof_tiles_02','weathered_brown_planks','corrugated_iron_02','brown_mud_dry','hessian_230']
MOD = ['tree_small_02','modular_electricity_poles','Barrel_01','wooden_crate_01','fern_02']
def get(u): return urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=120).read()
def jobs():
    for t in TEX:
        f = json.loads(get(f'https://api.polyhaven.com/files/{t}'))
        for k in ('Diffuse','nor_gl','arm'):
            e = f[k]['2k']['jpg']; yield t, os.path.basename(e['url']), e
    for m in MOD:
        e = json.loads(get(f'https://api.polyhaven.com/files/{m}'))['blend']['1k']['blend']
        yield m, os.path.basename(e['url']), e
        for name, i in e.get('include', {}).items(): yield m, name, i
def one(j):
    d, name, e = j
    p = os.path.normpath(os.path.join(out, d, name))
    assert p.startswith(os.path.normpath(out))
    if not (os.path.exists(p) and hashlib.md5(open(p,'rb').read()).hexdigest() == e['md5']):
        b = get(e['url']); assert hashlib.md5(b).hexdigest() == e['md5'], name
        os.makedirs(os.path.dirname(p), exist_ok=True); open(p,'wb').write(b)
    return d, os.path.getsize(p)
if __name__ == '__main__':
    js = list(jobs()); print(len(js), 'files', round(sum(j[2]['size'] for j in js)/1e6,1), 'MB announced')
    tot = {}
    with ThreadPoolExecutor(6) as ex:
        for d, s in ex.map(one, js): tot[d] = tot.get(d,0)+s
    for d,s in tot.items(): print(d, round(s/1e6,1))
    print('total', round(sum(tot.values())/1e6,1))
