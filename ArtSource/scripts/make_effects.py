"""Pictures for smoke, fire, sparks and track marks, all made here. python make_effects.py <Assets/Art/Effects>"""
import os, sys
import numpy as np
from PIL import Image
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def noise(size, cells, seed, periodic=False):
    r = np.random.default_rng(seed)
    g = r.random((cells + 1, cells + 1))
    if periodic:
        g[-1], g[:, -1] = g[0], g[:, 0]
    t = np.linspace(0, cells, size, endpoint=False)
    i = t.astype(int)
    f = t - i
    f = f * f * (3 - 2 * f)
    a, b = g[np.ix_(i, i)], g[np.ix_(i, i + 1)]
    c, d = g[np.ix_(i + 1, i)], g[np.ix_(i + 1, i + 1)]
    fx, fy = f[None, :], f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(size, cells, seed, octaves=5, periodic=False):
    return sum(noise(size, cells * 2 ** o, seed + o, periodic) / 2 ** o for o in range(octaves)) / sum(1 / 2 ** o for o in range(octaves))


# four puffs: red = lit from above, green = how deep inside, alpha = density
N = 512
y, x = np.mgrid[-1:1:N * 1j, -1:1:N * 1j]
atlas = np.zeros((2 * N, 2 * N, 4))
for q in range(4):
    lumps = np.zeros((N, N))
    r = np.random.default_rng(20 + q)
    for _ in range(26):
        a, d, s = r.uniform(0, 6.3), .5 * r.random() ** .6, r.uniform(.16, .36)
        cx, cy = d * np.cos(a), d * np.sin(a)
        lumps = np.maximum(lumps, np.sqrt(np.clip(1 - ((x - cx) ** 2 + (y - cy) ** 2) / s ** 2, 0, 1)) * s * 2.2 + .15 * (1 - d))
    n = fbm(N, 5, 60 + q * 10, 6)
    height = lumps * (.55 + .9 * n)
    gy, gx = np.gradient(height, 2 / N)
    light = np.clip(.55 - gy * .16 - gx * .05 + (n - .5) * .5, 0, 1)
    density = np.clip((height - .06) * 2.6, 0, 1) * np.clip((1 - np.sqrt(x ** 2 + y ** 2)) * 4, 0, 1)
    tile = np.dstack([light, np.clip(height, 0, 1), n, density ** 1.2])
    atlas[(q // 2) * N:(q // 2 + 1) * N, (q % 2) * N:(q % 2 + 1) * N] = tile
Image.fromarray((atlas * 255).astype(np.uint8), "RGBA").save(f"{OUT}/Smoke.png")

# spark / flash: soft round and a star
N = 256
y, x = np.mgrid[-1:1:N * 1j, -1:1:N * 1j]
r = np.sqrt(x ** 2 + y ** 2)
dot = np.clip(1 - r, 0, 1) ** 2.2
a = np.arctan2(y, x)
star = np.clip(1 - r / (.35 + .6 * np.abs(np.cos(a * 3.5 + .6)) ** 6 + .25 * np.abs(np.cos(a * 5 + 2)) ** 10), 0, 1) ** 1.3
glow = np.concatenate([dot, np.maximum(star, dot ** 2)], 1)
Image.fromarray((np.dstack([glow, glow, glow, glow]) * 255).astype(np.uint8), "RGBA").save(f"{OUT}/Glow.png")

# print of one track: pressed bars, periodic along v; alpha = how much earth shows
W, H = 128, 256
v, u = np.mgrid[0:1:H * 1j, 0:1:W * 1j]
v, u = np.meshgrid(np.arange(H) / H, np.arange(W) / W, indexing="ij")
bars = np.clip(np.abs(np.mod(v * 6, 1) - .5) * 6 - .9, 0, 1)
gap = np.clip(np.abs(u - .5) * 12 - .5, 0, 1)
edge = np.clip(np.minimum(u, 1 - u) * 9, 0, 1)
rough = np.asarray(Image.fromarray((fbm(256, 8, 90, 4, True) * 255).astype(np.uint8)).resize((W, H)), float) / 255
alpha = np.clip((.45 + .4 * bars * gap) * edge * (.55 + .9 * rough), 0, 1)
shade = .5 + .35 * bars * gap - .25 * (1 - bars) + (rough - .5) * .5
Image.fromarray((np.dstack([np.clip(shade, 0, 1)] * 3 + [alpha]) * 255).astype(np.uint8), "RGBA").save(f"{OUT}/TrackMark.png")

# scorched ground
N = 512
y, x = np.mgrid[-1:1:N * 1j, -1:1:N * 1j]
r = np.sqrt(x ** 2 + y ** 2)
a = np.arctan2(y, x)
rays = fbm(N, 7, 120, 4)
burn = np.clip((1 - r * (1 + .5 * rays + .18 * np.sin(a * 11 + rays * 9))) * 2.1, 0, 1)
Image.fromarray((np.dstack([burn * 0 + .06 + rays * .05] * 3 + [burn * .9]) * 255).astype(np.uint8), "RGBA").save(f"{OUT}/Scorch.png")
print("effects done")
