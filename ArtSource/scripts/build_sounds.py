"""Cuts, loops and mixes the downloaded recordings into the sounds of the game.
python build_sounds.py <ArtSource/stazeno> <Assets/Art/Sounds>   needs ffmpeg on the path"""
import os, subprocess, sys
import numpy as np
from scipy.signal import butter, sosfiltfilt, resample
SRC, OUT = sys.argv[1:3]
R = 44100
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(3)
SETS = {"m": "100-CC0-wood-metal-SFX", "s": "100-CC0-SFX_0", "b": "25-CC0-bang-sfx", "l": "sfx_loops"}
cache = {}


def load(name):
    """number = Pixabay, m:/s:/b:/l: = sets from OpenGameArt"""
    if name not in cache:
        p = f"{SRC}/pixabay/{name}.mp3" if name.isdigit() else f"{SRC}/opengameart/{SETS[name[0]]}/{name[2:]}.ogg" if name[1:2] == ":" else f"{SRC}/opengameart/{name}"
        assert os.path.exists(p), p
        cache[name] = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", p, "-ac", "1", "-ar", str(R), "-f", "f32le", "-"], capture_output=True, check=True).stdout, np.float32).astype(float)
    return cache[name]


def cut(name, a, b, fade_in=.003, fade_out=.15):
    x = load(name)[int(a * R):int(b * R)].copy()
    i, o = max(1, int(fade_in * R)), min(len(x) - 1, int(fade_out * R))
    x[:i] *= np.linspace(0, 1, i)
    x[-o:] *= np.linspace(1, 0, o) ** 1.5
    return norm(x)


def norm(x, peak=1.0):
    return x / (np.abs(x).max() + 1e-9) * peak


def band(x, low=None, high=None, order=3):
    if low:
        x = sosfiltfilt(butter(order, low, "high", fs=R, output="sos"), x)
    if high:
        x = sosfiltfilt(butter(order, high, "low", fs=R, output="sos"), x)
    return x


def pitch(x, factor):
    return resample(x, int(len(x) / factor))


def mix(*parts):
    """(sound, volume, start in seconds)"""
    n = max(int(p[2] * R) + len(p[0]) for p in parts)
    out = np.zeros(n)
    for x, v, at in parts:
        i = int(at * R)
        out[i:i + len(x)] += x * v
    return out


def press(x, drive=1.6):
    return np.tanh(norm(x) * drive) / np.tanh(drive)


def level(x, rms):
    """the same loudness for whatever plays for long"""
    x = x * 10 ** (rms / 20) / np.sqrt((x ** 2).mean())
    return np.tanh(x * 1.05) if np.abs(x).max() > .98 else x


def loop(x, seconds, cross=.35):
    """End blended into the beginning, equal power."""
    n, c = int(seconds * R), int(cross * R)
    assert len(x) >= n + c, (len(x) / R, seconds)
    y = x[:n].copy()
    t = np.linspace(0, np.pi / 2, c)
    y[:c] = x[:c] * np.sin(t) + x[n:n + c] * np.cos(t)
    return y


def flat(x, window=.4):
    """evens out slow changes of loudness"""
    n = int(window * R)
    e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, "same") + 1e-8)
    return x / e * np.median(e)


def boom(seconds, start, end, decay):
    t = np.arange(int(seconds * R)) / R
    f = end + (start - end) * np.exp(-t * 14)
    return np.sin(2 * np.pi * np.cumsum(f) / R) * np.exp(-t * decay) * np.minimum(1, t * 400)


def save(name, x, peak=.92):
    x = x if peak is None else norm(x, peak)
    assert np.isfinite(x).all() and np.abs(x).max() <= 1.0001, name
    data = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(R), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "6", f"{OUT}/{name}.ogg"], input=data, check=True)
    print(f"{name:18} {len(x) / R:5.2f} s  rms {20 * np.log10(np.sqrt((x ** 2).mean())):6.1f}")


# --- our tank ---------------------------------------------------------------------------------------------------
idle = flat(load("14418")[int(4 * R):int(13 * R)])
save("EngineIdle", level(loop(band(idle, 28, 5200) + .8 * band(pitch(idle, .5)[:len(idle)], 28, 240), 6, .8), -17), None)
drive = flat(load("88503")[int(.12 * R):int(5.65 * R)])
save("EngineDrive", level(loop(drive, 4.9, .5), -15), None)
rattle, moving = load("197409")[int(.1 * R):int(4.95 * R)], load("143104")[int(1 * R):int(7 * R)]
save("Tracks", level(loop(norm(flat(rattle))[:int(4.8 * R)] + .45 * norm(band(flat(moving), 500, 7000))[:int(4.8 * R)], 4.2, .5), -16), None)
save("EngineStart", mix((cut("66085", .55, 4.2, .02, 1.4), 1, 0), (band(boom(.4, 90, 50, 9), None, 300), .4, .55)))
save("EngineStop", cut("66085", 15.2, 17.6, .25, 1.0))
save("EngineFail", mix((cut("86038", .05, 1.1, .01, .35), 1, 0), (cut("m:metal_hit_03", 0, .5), .35, .95)))
turn = load("14879")[int(.12 * R):int(1.05 * R)]
grains, long, hop = np.zeros(int(4.2 * R)), int(.5 * R), int(.17 * R)
window = np.hanning(long)
for i in range(0, len(grains) - long, hop):  # one second of the recording spread into an even whirr
    a = rng.integers(0, len(turn) - long)
    grains[i:i + long] += turn[a:a + long] * window
t = np.arange(len(grains)) / R
hum = sum(np.sin(2 * np.pi * 98 * k * t + k) / k ** 1.3 for k in (1, 2, 3, 4, 6, 8)) * (1 + .05 * np.sin(2 * np.pi * 11 * t))
save("TurretLoop", level(loop((.8 * norm(band(grains, 300, 5000)) + .45 * norm(band(hum, 60, 1600)))[int(.5 * R):], 2.8, .5), -20), None)
save("TurretStop", mix((cut("47828", 0, .55), 1, 0), (cut("14879", .9, 1.15, .01, .15), .5, 0)))

# --- cannon ------------------------------------------------------------------------------------------------------
thump = lambda s=1: boom(1.4, 120 * s, 34 * s, 4.2)
for i, (a, b) in enumerate(((.08, 3.3), (3.42, 8.3), (8.5, 10.9))):
    shot = cut("86181", a, min(b, a + 3), .001, 1.4)
    save(f"CannonFire_{i + 1}", press(mix((shot, 1, 0), (cut("14799", 0, 1.7, .001, .9), .75, 0), (thump(1 + .06 * i), .9, 0)), 1.9))
for i, (a, b) in enumerate(((1.15, 4.6), (6.0, 8.6), (9.0, 11.6), (12.0, 15.5))):
    save(f"CannonFar_{i + 1}", band(cut("33735", a, b, .004, 1.3), 30, 2600))
whole = load("14607")
save("CannonFar_5", band(cut("14607", 3.05, 5.05, .004, .9), 30, 1800))
save("Reload", mix((cut("m:metal_open_01", 0, 1.2), .7, 0), (cut("m:metal_slam_01", 0, 1.2), .8, .75), (cut("47828", 0, .55), 1, 1.15)))
save("ReloadDone", mix((cut("47828", 0, .55), 1, 0), (cut("m:metal_close_01", 0, .9), .6, .04)))

# --- machine gun: a loop of whole rounds and the last one ------------------------------------------------------------
gun = load("28243")
part = gun[int(.15 * R):int(2.1 * R)]
e = np.convolve(np.abs(part), np.ones(200) / 200, "same")[::50]
e = e - e.mean()
c = np.correlate(e, e, "full")[len(e) - 1:]
low, high = int(.05 * R / 50), int(.2 * R / 50)
round_ = (low + c[low:high].argmax()) * 50 / R
count = int(1.5 / round_)
print("machine gun:", round(60 / round_), "rounds a minute, loop of", count)
save("MachineGun", loop(part, count * round_, .02))
save("MachineGunEnd", cut("28243", 2.12, 4.2, .002, 1.2))

# --- missiles, explosions, hits ----------------------------------------------------------------------------------------
save("MissileFire_1", press(mix((cut("33736", .02, 3.0, .002, 1.4), 1, 0), (thump(1.3), .35, 0)), 1.4))
save("MissileFire_2", press(mix((cut("33736", 10.0, 13.0, .002, 1.4), 1, 0), (thump(1.2), .35, 0)), 1.4))
save("MissileFly", level(loop(band(flat(load("33736")[int(10.6 * R):int(14.8 * R)], .15), 350, 7000), 3, .7), -18), None)
save("Explosion_1", press(mix((cut("91872", 0, 1.9, .001, .8), 1, 0), (thump(.9), .6, 0)), 1.6))
save("Explosion_2", press(mix((pitch(cut("91872", 0, 1.9, .001, .8), .8), 1, 0), (cut("39685", .05, 1.2, .001, .5), .7, .03), (thump(.8), .5, 0)), 1.6))
debris = mix(*[(cut(f"m:metal_falling_0{1 + k % 2}", 0, 1.2) if k % 3 else cut("m:metal_sheet_03", 0, .8), .16 * (.7 + rng.random() * .6), .7 + k * .28 + rng.random() * .2) for k in range(7)])
save("ExplosionBig", press(mix((pitch(cut("91872", 0, 1.9, .001, .8), .62), 1, 0), (pitch(cut("14607", 5.1, 7.0, .002, .9), .85), .6, .05), (boom(2.6, 80, 24, 1.8), .9, 0), (debris, 1, 0)), 1.8))
save("ExplosionFar_1", band(pitch(cut("39685", .05, 1.2, .002, .6), .85), 24, 900))
save("ExplosionFar_2", band(cut("14607", 5.1, 7.0, .004, .9), 28, 700))
earth = band(rng.standard_normal(int(1.3 * R)), 90, 1900) * np.exp(-np.arange(int(1.3 * R)) / R * 4.5)
for i in range(2):
    save(f"HitGround_{i + 1}", press(mix((pitch(cut("14799", 0, 1.7, .001, .9), .72 + .1 * i), 1, 0), (norm(earth), .5, .02)), 1.5))
for i, (a, b) in enumerate(((0, .5), (.52, 1.02), (1.6, 1.88))):
    save(f"Ricochet_{i + 1}", mix((cut("108110", a, b, .001, .12), 1, .02), (cut(f"m:metal_hit_0{i + 1}", 0, .8), .7, 0)))
for i in range(2):
    save(f"ArmorHit_{i + 1}", press(mix((pitch(cut("6212", .04, 1.75, .001, .7), 1 + .15 * i), 1, 0), (cut(f"m:metal_hit_0{4 + i}", 0, .8), .6, 0), (boom(.5, 160, 60, 9), .5, 0)), 1.5))
    save(f"Penetration_{i + 1}", press(mix((cut("6212", .04, 1.75, .001, .7), .7, 0), (cut("m:metal_slam_01", 0, 1.2), .8, .01), (cut("14799", 0, 1.2, .001, .7), .8 - .2 * i, 0), (cut(f"m:metal_sheet_0{2 + i}", 0, 1), .5, .05)), 1.8))
save("HitInside", press(mix((cut("47673", .4, 3.2, .002, 1.4), 1, 0), (boom(.7, 90, 38, 6), .9, 0)), 1.7))
for i in range(3):
    save(f"Pebble_{i + 1}", mix((cut(f"m:metal_hit_0{1 + i}", 0, .22, .001, .12), 1, 0), (cut("108110", (0, .52, 1.6)[i], (0, .52, 1.6)[i] + .2, .001, .1), .4, 0)))
save("Splash", mix((cut("s:splash_01", 0, 1.2), 1, 0), (norm(earth), .3, 0)))
save("PoleFalls", mix((cut("m:wood_cracking_02", 0, 1), 1, 0), (cut("m:wood_falling_03", 0, 1.2), .8, .9)))

# --- surroundings --------------------------------------------------------------------------------------------------------
save("Fire", level(loop(flat(load("6135"), 1)[int(.3 * R):], 14, 1), -20), None)
save("OtherEngine", level(loop(band(flat(load("319878")[int(20 * R):int(33 * R)]), 40, 4500), 11, 1), -16), None)
save("Wind", level(loop(band(load("wind1.wav"), 60, 3500), 40, 4), -26), None)
save("Birds", level(loop(band(load("Forest_Ambience.mp3"), 450, 12000), 38, 3), -34), None)

# --- signals -------------------------------------------------------------------------------------------------------------
radio = load("82334")
save("RadioIn", mix((cut("82334", 1.65, 1.86, .002, .05), .8, 0), (cut("s:switch_01", 0, .15), .5, 0)), .6)
save("Warning", mix(*[(np.sin(2 * np.pi * f * np.arange(int(.11 * R)) / R) * np.hanning(int(.11 * R)) ** .4 * (1 + .3 * np.sign(np.sin(2 * np.pi * f * np.arange(int(.11 * R)) / R))), .7, .15 * i) for i, f in enumerate((880, 660, 880, 660))]), .6)
save("Click", cut("s:switch_02", 0, .12, .001, .06), .6)
save("Buy", mix((cut("m:tools_03", 0, .7), 1, 0), (cut("s:switch_01", 0, .15), .5, .25)), .7)
save("Mark", cut("s:switch_01", 0, .15, .001, .07), .6)
save("Repair", level(loop(np.concatenate([cut(f"m:tools_{i:02}", 0, .75, .002, .1) for i in (1, 4, 7, 10, 2, 9)] + [cut("m:hammer_01", 0, .6)]), 3.6, .05), -22), None)
for name, notes in (("Won", (392, 523, 659, 784)), ("Lost", (330, 294, 247, 196))):  # a short signal, no music
    tone = lambda f, s: sum(np.sin(2 * np.pi * f * k * np.arange(int(s * R)) / R) / k ** 1.6 for k in (1, 2, 3, 4)) * np.exp(-np.arange(int(s * R)) / R * 2.6) * np.minimum(1, np.arange(int(s * R)) / R * 60)
    save(name, mix(*[(tone(f, 1.6), .5, .16 * i) for i, f in enumerate(notes)], (boom(1, 80, 45, 4), .4, 0)), .6)
