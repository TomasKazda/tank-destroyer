"""Bodies of the light enemy vehicles, painted and baked like the tank. The running gear is taken from the tank in Unity.
blender --background --factory-startup --python build_vehicles.py -- <project folder> [size] [samples]
Front is -Y, left +X, metres; every part is modelled around its own pivot. The outer shape follows the boxes in BuildEnemies.cs."""
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Matrix, Vector
args = sys.argv[sys.argv.index("--") + 1:]
PROJECT, SIZE, SAMPLES = args[0], int(args[1]) if len(args) > 1 else 2048, int(args[2]) if len(args) > 2 else 32
bpy.ops.wm.read_factory_settings(use_empty=True)
source = open(f"{PROJECT}/ArtSource/scripts/bake_tank.py", encoding="utf-8").read().replace("os.path.dirname(os.path.dirname(bpy.data.filepath))", repr(PROJECT))
exec(source)  # paint(), SURFACES, Graph
SURFACES["Paint"] = ("7C6C49", 0, .76, 1.0, 1.0, .4)
OUT = f"{PROJECT}/Assets/Art/Enemies"
os.makedirs(OUT, exist_ok=True)
random.seed(6)
KINDS = list(SURFACES)
for k in KINDS:
    m = bpy.data.materials.new("T_" + k)
    m.use_nodes = True
Z = Vector((0, 0, 1))


class Part:
    def __init__(self):
        self.bm = bmesh.new()

    def join(self, piece, kind, bevel=0, turn=None):
        if bevel:
            bmesh.ops.bevel(piece, geom=[e for e in piece.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > .3], offset=bevel, segments=2, affect="EDGES", profile=.6, clamp_overlap=True)
        if turn:
            bmesh.ops.transform(piece, matrix=turn, verts=piece.verts)
        bmesh.ops.recalc_face_normals(piece, faces=piece.faces)
        data = bpy.data.meshes.new("x")
        piece.to_mesh(data)
        piece.free()
        start = len(self.bm.faces)
        self.bm.from_mesh(data)
        self.bm.faces.ensure_lookup_table()
        for f in self.bm.faces[start:]:
            f.material_index, f.smooth = KINDS.index(kind), True
        bpy.data.meshes.remove(data)

    def box(self, x, y, z, kind="Paint", bevel=.012, turn=None):
        piece = bmesh.new()
        bmesh.ops.create_cube(piece, size=1, matrix=Matrix.Translation(((x[0] + x[1]) / 2, (y[0] + y[1]) / 2, (z[0] + z[1]) / 2)) @ Matrix.Diagonal((x[1] - x[0], y[1] - y[0], z[1] - z[0], 1)))
        self.join(piece, kind, bevel, turn)

    def prism(self, side, x0, x1, kind="Paint", bevel=.015, top_in=0, turn=None):
        """Outline in (y, z) pulled from x0 to x1; points above the middle may be moved inwards by top_in."""
        piece = bmesh.new()
        middle = (min(p[1] for p in side) + max(p[1] for p in side)) / 2
        rings = []
        for x, s in ((x0, 1), (x1, -1)):
            rings.append([piece.verts.new((x + (s * top_in if z > middle else 0), y, z)) for y, z in side])
        piece.faces.new(rings[0])
        piece.faces.new(rings[1][::-1])
        n = len(side)
        for i in range(n):
            piece.faces.new((rings[0][i], rings[1][i], rings[1][(i + 1) % n], rings[0][(i + 1) % n]))
        self.join(piece, kind, bevel, turn)

    def lathe(self, profile, at=(0, 0, 0), axis=(0, 0, 1), kind="Paint", sides=20):
        piece, rings = bmesh.new(), []
        turn = Matrix.Translation(at) @ Z.rotation_difference(Vector(axis)).to_matrix().to_4x4()
        for h, r in profile:
            rings.append([piece.verts.new(turn @ Vector((r * math.cos(math.tau * i / sides), r * math.sin(math.tau * i / sides), h))) for i in range(sides)])
        for a, b in zip(rings, rings[1:]):
            for i in range(sides):
                piece.faces.new((a[i], a[(i + 1) % sides], b[(i + 1) % sides], b[i]))
        piece.faces.new(rings[0])
        piece.faces.new(rings[-1])
        self.join(piece, kind)

    def tube(self, points, r, kind="Dark", sides=8):
        points = [Vector(p) for p in points]
        for a, b in zip(points, points[1:]):
            self.lathe([(0, r), ((b - a).length, r)], a, b - a, kind, sides)

    def bolts(self, points, axis, r=.014):
        for p in points:
            self.lathe([(-.004, r), (.01, r), (.014, r * .7)], p, axis, "Paint", 6)

    def hatch(self, x, y, z, r=.26):
        self.lathe([(-.03, r + .04), (.025, r + .04), (.035, r + .02)], (x, y, z), kind="Paint", sides=28)
        self.lathe([(.03, r), (.07, r), (.085, r - .03)], (x, y, z), kind="Paint", sides=28)
        self.box((x - .07, x + .07), (y + r - .02, y + r + .08), (z + .02, z + .09), "Dark")
        self.tube([(x - .08, y - .1, z + .08), (x - .08, y - .1, z + .13), (x + .08, y - .1, z + .13), (x + .08, y - .1, z + .08)], .012)

    def lamp(self, x, y, z):
        self.lathe([(0, .07), (.09, .085), (.1, .085)], (x, y, z), (0, -1, 0), "Paint", 16)
        self.lathe([(.095, .072), (.105, .06)], (x, y, z), (0, -1, 0), "Lamp", 16)
        self.tube([(x - .11, y - .06, z - .1), (x - .11, y - .14, z + .1), (x + .11, y - .14, z + .1), (x + .11, y - .06, z - .1)], .01)

    def block(self, x, y, z, wide=.2, turn=0):
        """periscope"""
        m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(turn, 4, "Z")
        self.box((-wide / 2, wide / 2), (-.05, .06), (-.02, .1), "Paint", .008, m)
        self.box((-wide / 2 + .02, wide / 2 - .02), (-.056, -.045), (.02, .085), "Glass", 0, m)

    def grille(self, x, y, z, n=9):
        self.box(x, y, (z - .01, z + .02), "Dark", 0)
        for i in range(n):
            v = y[0] + (y[1] - y[0]) * (i + .5) / n
            self.box((x[0] + .02, x[1] - .02), (v - .012, v + .02), (z + .01, z + .05), "Paint", 0)
        for u in x:
            self.box((u - .02, u + .02), (y[0] - .02, y[1] + .02), (z, z + .06), "Paint", .005)

    def antenna(self, x, y, z, tall):
        self.lathe([(0, .045), (.05, .045), (.12, .02), (.2, .016)], (x, y, z), kind="Dark", sides=10)
        self.lathe([(.2, .009), (tall, .004)], (x, y, z), kind="Dark", sides=6)

    def bags(self, places, turn=0):
        for p, l in places:
            m = Matrix.Translation(p) @ Matrix.Rotation(turn + random.uniform(-.06, .06), 4, "Z")
            self.lathe_soft(l, m)

    def lathe_soft(self, long, m, kind="Canvas"):
        piece = bmesh.new()
        bmesh.ops.create_cube(piece, size=1)
        bmesh.ops.subdivide_edges(piece, edges=piece.edges, cuts=3, use_grid_fill=True)
        for v in piece.verts:
            r = v.co.normalized() * .55
            v.co = v.co.lerp(r, .55)
            v.co = Vector((v.co.x * long, v.co.y * .3, v.co.z * .24)) * (1 + random.uniform(-.03, .03))
        self.join(piece, kind, 0, m)

    def object(self, name):
        data = bpy.data.meshes.new(name)
        self.bm.to_mesh(data)
        self.bm.free()
        for k in KINDS:
            data.materials.append(bpy.data.materials["T_" + k])
        data.set_sharp_from_angle(angle=math.radians(36))
        o = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(o)
        return o


def tracks_side(p, half, y0, y1, top, width=.38):
    """skirts and mudguards above the track"""
    for s in (-1, 1):
        x = sorted((s * (half - width / 2 - .02), s * (half + width / 2 + .03)))
        p.box(x, (y0, y1), (top, top + .035), "Paint", .008)
        for y, turn in ((y0, .5), (y1, -.5)):
            p.box(x, (-.02, .28) if y == y1 else (-.28, .02), (-.015, .015), "Rubber", .004, Matrix.Translation((0, y, top + .015)) @ Matrix.Rotation(turn, 4, "X"))


# --- scout: low tracked vehicle, 5 x 2.3 m -----------------------------------------------------------------------
p = Part()
p.prism([(-2.42, .72), (-2.28, .5), (2.3, .5), (2.48, .72), (2.46, 1.12), (-1.55, 1.12)], -.82, .82)  # lower hull
p.prism([(-2.42, .74), (-1.2, 1.34), (-1.0, 1.48), (2.18, 1.48), (2.44, 1.3), (2.44, 1.06), (-1.6, 1.06)], -1.12, 1.12, top_in=.16)
tracks_side(p, 1.03, -2.3, 2.4, 1.02)
p.hatch(.52, -.98, 1.47, .22)
for x, t in ((.3, .5), (.52, 0), (.74, -.5)):
    p.block(x, -1.26, 1.44, .17, -t)
p.grille((-.82, -.12), (-1.02, .06), 1.475)
p.grille((-.6, .6), (1.45, 2.05), 1.48, 7)
p.tube([(-1.02, -.4, 1.3), (-1.1, -.4, 1.34), (-1.1, .9, 1.34)], .055, "Steel", 12)
p.box((-1.17, -1.03), (-.3, .8), (1.27, 1.42), "Dark", .02)
for s in (-1, 1):
    p.lamp(s * .72, -2.06, 1.0)
    p.tube([(s * .5, -2.46, .66), (s * .5, -2.56, .62), (s * .62, -2.56, .62), (s * .62, -2.46, .66)], .022, "Steel")
    p.lathe([(0, .05), (.03, .05)], (s * .88, 2.45, 1.2), (0, 1, 0), "Red", 12)
    p.box(sorted((s * .7, s * 1.08)), (1.1, 2.1), (1.47, 1.66) if s > 0 else (1.47, 1.58), "Paint", .02)
    p.bolts([(s * 1.0, y, 1.39) for y in (-.8, -.3, .2, .7, 1.2, 1.7)], (s, 0, .4))
p.box((-.75, .75), (2.44, 2.62), (.78, 1.18), "Paint", .025)  # box at the back
p.box((-.02, .02), (2.6, 2.64), (.9, 1.05), "Dark", .005)
p.tube([(.9, -1.0, 1.46), (.96, .6, 1.5)], .018, "Dark")  # shovel
p.box((.86, 1.02), (.55, .8), (1.48, 1.5), "Steel", .004)
p.bolts([(x, -1.8, 1.075 + .02) for x in (-.8, -.4, 0, .4, .8)], (0, -.45, .9))
scout_hull = p.object("Scout_Hull")

p = Part()  # turret, pivot at its ring
p.lathe([(-.02, .62), (.05, .62), (.055, .58)], sides=36)
ring = [(-.38, -.68), (.38, -.68), (.58, -.3), (.56, .55), (.4, .69), (-.4, .69), (-.56, .55), (-.58, -.3)]
piece = bmesh.new()
low = [piece.verts.new((x, y, .05)) for x, y in ring]
top = [piece.verts.new((x * .78, y * .74 + .06, .52)) for x, y in ring]
piece.faces.new(low)
piece.faces.new(top)
for i in range(8):
    piece.faces.new((low[i], low[(i + 1) % 8], top[(i + 1) % 8], top[i]))
p.join(piece, "Paint", .018)
p.box((-.2, .2), (-.74, -.45), (.17, .5), "Dark", .03)
p.hatch(.17, .2, .51, .2)
for a in range(5):
    t = -.9 + a * .45
    p.block(.17 - math.sin(t) * .3, .2 - math.cos(t) * .3, .5, .13, t)
p.box((-.42, -.18), (-.36, -.02), (.5, .7), "Paint", .025)  # sight
p.box((-.39, -.21), (-.372, -.355), (.54, .66), "Glass", 0)
for s in (-1, 1):
    for i in range(3):
        p.lathe([(0, .038), (.2, .038), (.2, .03), (.05, .03)], (s * (.5 + i * .035), -.42 + i * .1, .3), (s * .7, -.6, .45), "Dark", 12)
p.box((-.38, .38), (.62, .86), (.12, .42), "Canvas", .06)
p.antenna(-.36, .44, .48, 1.7)
scout_turret = p.object("Scout_Turret")

p = Part()  # machine gun, pivot in the mantlet
p.lathe([(-.16, .13), (.16, .13)], (.0, -.02, 0), (1, 0, 0), "Paint", 20)
p.lathe([(0, .07), (.28, .062), (.3, .045), (.95, .04), (.96, .028), (1.22, .026), (1.23, .042), (1.36, .042), (1.36, .02), (1.3, .018)], (0, 0, 0), (0, -1, 0), "Dark", 16)
for i in range(6):
    p.lathe([(0, .05), (.02, .05)], (0, -.36 - i * .1, 0), (0, -1, 0), "Dark", 16)
scout_gun = p.object("Scout_Gun")

# --- carrier: hull 6 x 2.8 m shared with the command vehicle --------------------------------------------------------
p = Part()
p.prism([(-2.95, .78), (-2.7, .5), (2.75, .5), (2.95, .8), (2.95, 1.28), (-2.2, 1.28)], -1.02, 1.02)
p.prism([(-2.93, .84), (-2.05, 1.52), (-1.8, 1.69), (2.72, 1.69), (2.88, 1.5), (2.88, 1.2), (-2.35, 1.2)], -1.38, 1.38, top_in=.12)
tracks_side(p, 1.23, -2.75, 2.85, 1.14)
for s in (-1, 1):
    for i in range(5):  # side plates with a gap between them
        y = -1.9 + i * .95
        p.box(sorted((s * 1.36, s * 1.41)), (y, y + .92), (1.02, 1.4), "Era" if i % 2 else "Paint", .01)
        p.bolts([(s * 1.41, y + a, z) for a in (.08, .84) for z in (1.08, 1.34)], (s, 0, 0))
    p.lamp(s * .98, -2.62, 1.12)
    p.tube([(s * .7, -2.92, .8), (s * .7, -3.02, .74), (s * .86, -3.02, .74), (s * .86, -2.92, .8)], .028, "Steel")
    p.box(sorted((s * .92, s * 1.3)), (2.86, 2.98), (1.22, 1.6), "Paint", .02)
    p.lathe([(0, .055), (.03, .055)], (s * 1.24, 2.88, 1.08), (0, 1, 0), "Red", 12)
p.box((-.52, .52), (2.86, 2.95), (.66, 1.6), "Paint", .02)  # rear door
p.tube([(.42, 2.96, 1.0), (.42, 3.01, 1.0), (.42, 3.01, 1.25), (.42, 2.96, 1.25)], .014)
for z in (.85, 1.4):
    p.box((-.58, -.46), (2.93, 2.99), (z - .06, z + .06), "Dark", .01)
p.box((-.9, .9), (-2.62, -2.56), (1.12, 1.2), "Paint", .01, Matrix.Translation((0, 0, 0)))
p.hatch(.72, -1.5, 1.685, .25)
for x, t in ((.46, .5), (.72, 0), (.98, -.5)):
    p.block(x, -1.86, 1.66, .19, -t)
p.grille((-1.2, -.25), (-1.72, -.42), 1.69, 12)
p.tube([(-1.26, -.9, 1.5), (-1.33, -.9, 1.55), (-1.33, .3, 1.55)], .06, "Steel", 12)
p.box((-1.42, -1.24), (-.75, .15), (1.46, 1.65), "Dark", .02)
p.tube([(1.05, -.9, 1.72), (1.12, 1.0, 1.72)], .02, "Dark")
p.box((1.0, 1.2), (.95, 1.25), (1.7, 1.725), "Steel", .004)
p.bags([((-.75, 2.25, 1.84), .8), ((.1, 2.3, 1.84), .85), ((.85, 2.2, 1.83), .6)])
p.box((-1.15, 1.15), (2.02, 2.06), (1.7, 1.92), "Steel", .004)
p.bolts([(x, -2.42, 1.265) for x in (-1.1, -.7, -.3, .1, .5, .9)], (0, -.6, .8))
carrier_hull = p.object("Carrier_Hull")

p = Part()  # missile mount
p.lathe([(-.04, .68), (.08, .68), (.1, .62), (.2, .6), (.24, .5)], sides=36)
for s in (-1, 1):
    p.prism([(-.25, .15), (.35, .15), (.2, .62), (-.12, .62)], *sorted((s * .1, s * .17)), bevel=.01)
p.lathe([(-.72, .05), (.72, .05)], (0, 0, .5), (1, 0, 0), "Steel", 14)
p.box((-.12, .12), (.2, .55), (.2, .52), "Dark", .02)
p.box((-.6, -.32), (.3, .62), (.18, .42), "Paint", .03)
carrier_turret = p.object("Carrier_Turret")


def launcher(p, xs, half, square):
    for x in xs:
        p.box((x - square, x + square), (-half, half), (-square, square), "Paint", .025)
        for y in (-half + .1, -.25, .3, half - .1):
            p.box((x - square - .018, x + square + .018), (y - .035, y + .035), (-square - .018, square + .018), "Paint", .008)
        p.lathe([(0, square * .8), (.02, square * .8), (.03, square * .7)], (x, -half, 0), (0, -1, 0), "Dark", 24)
        p.lathe([(0, square * .75), (.03, square * .6)], (x, half, 0), (0, 1, 0), "Dark", 24)
        p.box((x - .05, x + .05), (-half + .25, -half + .45), (square, square + .02), "Red", 0)
    p.box((-.09, .09), (-half + .25, -half + .75), (-.02, .3), "Paint", .025)  # sight between them
    p.lathe([(0, .06), (.02, .06)], (0, -half + .25, .2), (0, -1, 0), "Glass", 18)


p = Part()
launcher(p, (-.4, .4), 1, .205)
carrier_gun = p.object("Carrier_Gun")

p = Part()  # cabin of the command vehicle
p.prism([(-1.15, .02), (-1.2, .3), (-.92, .97), (1.72, .97), (1.78, .85), (1.78, .02)], -1.18, 1.18, top_in=.14)
for s in (-1, 1):
    p.box(sorted((s * 1.1, s * 1.2)), (-.55, .35), (.16, .74), "Era", .015, Matrix.Rotation(s * -.0, 4, "Y"))
    p.box(sorted((s * 1.08, s * 1.22)), (.55, 1.5), (.1, .5), "Paint", .03)
    p.bolts([(s * 1.2, y, z) for y in (-.45, .25) for z in (.24, .66)], (s, 0, 0))
    p.block(s * .55, -1.02, .74, .42)
    for i in range(4):
        p.tube([(s * 1.09, 1.55, .1 + i * .2), (s * 1.2, 1.6, .1 + i * .2), (s * 1.2, 1.74, .1 + i * .2)], .014)
p.hatch(.55, -.25, .97, .26)
p.hatch(-.55, .55, .97, .26)
p.box((-.3, .3), (1.0, 1.55), (.96, 1.22), "Paint", .04)  # air conditioner
p.grille((-.24, .24), (1.06, 1.5), 1.22, 6)
p.lathe([(0, .16), (.05, .16), (.3, .15), (.36, .1), (.38, .03)], (-.65, -.45, .97), kind="Canvas", sides=24)  # satellite dome
p.lathe([(0, .04), (.55, .035)], (.8, .8, .97), kind="Steel", sides=12)
p.box((.62, .98), (.74, .86), (1.5, 1.68), "Dark", .02)
for x, y in ((1, 1.6), (-1, 1.6), (-.9, -.9)):
    p.antenna(x, y, .93, 2.5)
command_turret = p.object("Command_Turret")

p = Part()  # tripod of the dug-in launcher
p.lathe([(-.1, .42), (.0, .42), (.03, .3), (.14, .26), (.18, .14)], sides=30)
for i in range(3):
    a = math.tau * i / 3 + .5
    p.tube([(0, 0, .02), (math.cos(a) * .62, math.sin(a) * .62, -.12)], .035, "Paint", 10)
for s in (-1, 1):
    p.box(sorted((s * .22, s * .28)), (-.12, .16), (.08, .42), "Paint", .012)
p.box((.32, .58), (.2, .55), (-.1, .16), "Era", .02)
launcher_turret = p.object("Launcher_Turret")
p = Part()
launcher(p, (0,), 1, .185)
p.box((.19, .34), (.1, .5), (-.12, .1), "Dark", .02)
launcher_gun = p.object("Launcher_Gun")

p = Part()  # missile, tip forward
p.lathe([(-.6, .055), (-.58, .07), (.25, .07), (.42, .055), (.55, .02), (.56, .004)], (0, 0, 0), (0, -1, 0), "Era", 18)
p.lathe([(.12, .073), (.16, .073)], (0, 0, 0), (0, -1, 0), "Red", 18)
for i in range(4):
    a = math.tau * i / 4 + .785
    p.box((.06, .2), (.34, .58), (-.005, .005), "Dark", 0, Matrix.Rotation(a, 4, "Y"))
missile = p.object("Missile")

# --- unwrap, bake --------------------------------------------------------------------------------------------------
scene = bpy.context.scene
scene.render.engine = "CYCLES"
prefs = bpy.context.preferences.addons["cycles"].preferences
for kind in ("OPTIX", "CUDA"):
    try:
        prefs.compute_device_type = kind
        prefs.get_devices()
        for d in prefs.devices:
            d.use = d.type == kind
        scene.cycles.device = "GPU"
        break
    except TypeError:
        continue
scene.world = bpy.data.worlds.new("Bake")
scene.world.light_settings.distance = .6
sets = {"Scout": (SIZE, [scout_hull, scout_turret, scout_gun]), "Carrier": (SIZE, [carrier_hull, carrier_turret, carrier_gun]),
        "Command": (SIZE // 2, [command_turret]), "Launcher": (SIZE // 2, [launcher_turret, launcher_gun, missile])}
graphs = [paint(k) for k in KINDS]


def only(objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


for name, (size, objects) in sets.items():
    only(objects)
    for o in objects:
        o["low"] = 0.0
        o.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=.0015, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=.0025)
    bpy.ops.object.mode_set(mode="OBJECT")
    pixels = {}
    for kind in ("BaseColor", "Metallic", "Roughness", "Normal", "AO"):
        image = bpy.data.images.new(f"{name}_{kind}", size, size, alpha=False)
        image.colorspace_settings.name = "sRGB" if kind == "BaseColor" else "Non-Color"
        for g in graphs:
            g["target"].image = image
            g["tree"].nodes.active = g["target"]
            if kind in ("Normal", "AO"):
                g["tree"].links.new(g["lit"].outputs[0], g["out"].inputs[0])
            else:
                g["tree"].links.new(g[kind], g["emit"].inputs[0])
                g["tree"].links.new(g["emit"].outputs[0], g["out"].inputs[0])
        scene.cycles.samples = SAMPLES if kind == "AO" else 8
        for i, o in enumerate(objects):
            for other in scene.collection.objects:
                other.hide_render = other is not o
            only([o])
            bpy.ops.object.bake(type={"Normal": "NORMAL", "AO": "AO"}.get(kind, "EMIT"), use_clear=i == 0, margin=max(4, size // 512))
        flat = np.empty(size * size * 4, np.float32)
        image.pixels.foreach_get(flat)
        pixels[kind] = flat.reshape(-1, 4)
        if kind in ("BaseColor", "Normal"):
            image.filepath_raw, image.file_format = f"{OUT}/{name}_{kind}.png", "PNG"
            image.save()
    mask = np.ones((size * size, 4), np.float32)
    mask[:, 0], mask[:, 1], mask[:, 2], mask[:, 3] = pixels["Metallic"][:, 0], pixels["AO"][:, 0], 0, 1 - pixels["Roughness"][:, 0]
    packed = bpy.data.images.new(f"{name}_Mask", size, size, alpha=True)
    packed.colorspace_settings.name = "Non-Color"
    packed.alpha_mode = "CHANNEL_PACKED"
    packed.pixels.foreach_set(mask.ravel())
    packed.filepath_raw, packed.file_format = f"{OUT}/{name}_Mask.png", "PNG"
    packed.save()

# --- export with two simpler levels -----------------------------------------------------------------------------------
for name, (size, objects) in sets.items():
    final = bpy.data.materials.new(name)
    for o in objects:
        o.data.materials.clear()
        o.data.materials.append(final)
        o.data.polygons.foreach_set("material_index", [0] * len(o.data.polygons))
        made = [o]
        for level, ratio in ((1, .35), (2, .1)):
            m = o.modifiers.new("d", "DECIMATE")
            m.ratio = ratio
            bpy.context.view_layer.update()
            data = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
            o.modifiers.clear()
            data.set_sharp_from_angle(angle=math.radians(40))
            c = bpy.data.objects.new(f"{o.name}_LOD{level}", data)
            scene.collection.objects.link(c)
            made.append(c)
        only(made)
        bpy.ops.export_scene.fbx(filepath=f"{OUT}/{o.name}.fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL",
                                 mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
        v = [x.co for x in o.data.vertices]
        print("OUT", o.name, [sum(len(p.vertices) - 2 for p in c.data.polygons) for c in made], [round(min(c[i] for c in v), 2) for i in range(3)], [round(max(c[i] for c in v), 2) for i in range(3)])
print("OUT done")
