"""Telescopic mast with the panoramic head of the navigator. Writes Assets/Art/Tank/Mast.fbx.
blender --background --factory-startup --python ArtSource/scripts/mast.py
Faces -Y like the tank; the origin is on top of the panoramic sight, the eye is 1.71 m above it.
No textures of its own: every face lies on a plain patch of the tank's painted texture."""
import bpy, bmesh, math, os
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
EYE = 1.71
PATCH = {"Paint": (.152, .072), "Dark": (.242, .758)}  # middle of a plain patch in TankBody_BaseColor
bpy.ops.wm.read_factory_settings(use_empty=True)
bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
SLOT = {"Paint": 0, "Dark": 0, "Glass": 1}


def finish(faces, kind):
    u, v = PATCH.get(kind, (.5, .5))
    for f in faces:
        f.material_index = SLOT[kind]
        f.smooth = True
        n = f.normal
        a, b = (1, 2) if abs(n.x) > .7 else (0, 2) if abs(n.y) > .7 else (0, 1)
        for loop in f.loops:  # a little of the paint's unevenness, never out of the patch
            loop[uv].uv = (u + max(-.02, min(.02, loop.vert.co[a] * .05)), v + max(-.02, min(.02, (loop.vert.co[b] % .4 - .2) * .08)))


def join(part, kind):
    data = bpy.data.meshes.new("part")
    bmesh.ops.recalc_face_normals(part, faces=part.faces)
    part.to_mesh(data)
    part.free()
    before = set(bm.faces)
    bm.from_mesh(data)
    bm.normal_update()
    finish([f for f in bm.faces if f not in before], kind)


def box(x0, x1, y0, y1, z0, z1, kind="Paint", bevel=.01, segments=2):
    part = bmesh.new()
    bmesh.ops.create_cube(part, size=1, matrix=Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ Matrix.Diagonal((x1 - x0, y1 - y0, z1 - z0, 1)))
    if bevel:
        bmesh.ops.bevel(part, geom=part.edges[:], offset=bevel, segments=segments, affect="EDGES", profile=.5)
    join(part, kind)


def lathe(profile, at=(0, 0, 0), axis=(0, 0, 1), kind="Paint", sides=32):
    """Closed body of rotation from (height, radius) pairs."""
    part, rings = bmesh.new(), []
    turn = Matrix.Translation(at) @ Vector((0, 0, 1)).rotation_difference(Vector(axis)).to_matrix().to_4x4()
    for h, r in profile:
        rings.append([part.verts.new(turn @ Vector((r * math.cos(2 * math.pi * i / sides), r * math.sin(2 * math.pi * i / sides), h))) for i in range(sides)])
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            part.faces.new((a[i], a[(i + 1) % sides], b[(i + 1) % sides], b[i]))
    part.faces.new(rings[0])
    part.faces.new(rings[-1])
    join(part, kind)


def tube(points, radius, kind="Dark", sides=8):
    part, rings = bmesh.new(), []
    points = [Vector(p) for p in points]
    for i, p in enumerate(points):
        way = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        side = way.cross(Vector((0, 0, 1)) if abs(way.z) < .9 else Vector((1, 0, 0))).normalized()
        up = side.cross(way)
        rings.append([part.verts.new(p + (side * math.cos(2 * math.pi * k / sides) + up * math.sin(2 * math.pi * k / sides)) * radius) for k in range(sides)])
    for a, b in zip(rings, rings[1:]):
        for k in range(sides):
            part.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
    part.faces.new(rings[0])
    part.faces.new(rings[-1])
    join(part, kind)


def bolts(places, axis, r=.009, h=.008):
    for p in places:
        lathe([(-.002, r), (h, r), (h + .002, r * .7)], p, axis, "Paint", 6)


def ring(n, r, z):
    return [(r * math.cos(2 * math.pi * (i + .5) / n), r * math.sin(2 * math.pi * (i + .5) / n), z) for i in range(n)]


# foot on the roof of the sight, three sections with locking collars; each goes deep into the one below
lathe([(-.03, .108), (.022, .108), (.028, .102), (.03, .084), (.09, .076), (.095, .07)])
bolts(ring(8, .094, .024), (0, 0, 1))
lathe([(0, .064), (.60, .064)], kind="Paint")
lathe([(.05, .05), (1.08, .05)], kind="Paint")
lathe([(.5, .037), (1.50, .037)], kind="Dark")
for z, r in ((.57, .064), (1.05, .05)):
    lathe([(z - .035, r + .001), (z - .03, r + .015), (z + .03, r + .015), (z + .038, r + .008), (z + .042, r - .012)])
    box(-.018, .018, -r - .042, -r - .006, z - .022, z + .022, "Dark", .004, 1)  # clamp with its lever
    tube([(.0, -r - .036, z), (.05, -r - .04, z - .01), (.075, -r - .036, z - .05)], .006)
# coiled cable around the mast, held at both ends
coil = [((.082 - .02 * i / 210) * math.cos(i * .66), (.082 - .02 * i / 210) * math.sin(i * .66), .13 + i * .0059) for i in range(211)]
tube([(.06, .09, .0), (.09, .04, .06)] + coil + [(.05, .05, 1.40), (.035, .062, 1.46), (.03, .05, 1.52)], .0075, sides=6)
# turning ring and the fork
lathe([(1.44, .05), (1.455, .07), (1.475, .088), (1.505, .088), (1.51, .082), (1.525, .082), (1.53, .076), (1.545, .076)])
bolts(ring(6, .072, 1.543), (0, 0, 1), .007, .006)
box(-.205, .205, -.055, .055, 1.532, 1.562, bevel=.008)
for s in (1, -1):
    box(*sorted((s * .178, s * .207)), -.055, .055, 1.54, 1.77, bevel=.009)
    lathe([(0, .05), (.012, .05), (.02, .042), (.024, .02)], (s * .203, 0, EYE), (s, 0, 0), sides=24)
    bolts([(s * .213, .034 * math.cos(a), EYE + .034 * math.sin(a)) for a in (.8, 2.37, 3.94, 5.5)], (s, 0, 0), .005, .005)
    lathe([(0, .03), (.03, .03)], (s * .155, 0, EYE), (s, 0, 0), "Dark", 20)
# the head: armoured body, sun visor, two windows behind a frame, cooling ribs at the back
box(-.168, .168, -.135, .125, EYE - .118, EYE + .118, bevel=.024, segments=3)
box(-.15, .15, -.158, -.12, EYE - .098, EYE + .098, bevel=.008)
box(-.158, .158, -.215, -.12, EYE + .096, EYE + .108, bevel=.004, segments=1)
for x in (-.156, .147):
    box(x, x + .009, -.2, -.13, EYE - .06, EYE + .1, bevel=.003, segments=1)
box(-.13, .03, -.163, -.15, EYE - .072, EYE + .076, "Dark", .004, 1)
box(-.12, .02, -.1655, -.155, EYE - .062, EYE + .066, "Glass", 0)
lathe([(0, .044), (.012, .044), (.014, .036)], (.088, -.152, EYE + .03), (0, -1, 0), "Dark", 24)
lathe([(0, .034), (.015, .034)], (.088, -.153, EYE + .03), (0, -1, 0), "Glass", 24)
lathe([(0, .02), (.01, .02), (.011, .015)], (.088, -.152, EYE - .05), (0, -1, 0), "Dark", 16)
lathe([(0, .0145), (.0115, .0145)], (.088, -.153, EYE - .05), (0, -1, 0), "Glass", 16)
bolts([(x, -.157, z) for x in (-.14, .14) for z in (EYE - .086, EYE + .086)], (0, -1, 0), .006, .005)
for i in range(7):
    box(-.12, .12, .118, .15, EYE - .085 + i * .0275, EYE - .073 + i * .0275, "Dark", .003, 1)
box(-.1, .1, -.06, .07, EYE + .112, EYE + .13, bevel=.006)
bolts([(x, y, EYE + .13) for x in (-.085, .085) for y in (-.045, .055)], (0, 0, 1), .007, .005)
tube([(-.02, .13, EYE - .1), (-.02, .17, EYE - .13), (-.01, .13, 1.55), (.02, .07, 1.52)], .009)

data = bpy.data.meshes.new("Mast")
bm.to_mesh(data)
bm.free()
for name in ("TankBody", "MastGlass"):
    data.materials.append(bpy.data.materials.new(name))
data.set_sharp_from_angle(angle=math.radians(35))
mast = bpy.data.objects.new("Mast", data)
bpy.context.scene.collection.objects.link(mast)
low, high = (min(v.co.z for v in data.vertices), max(v.co.z for v in data.vertices))
print(f"MAST triangles {sum(len(p.vertices) - 2 for p in data.polygons)}, z {low:.3f} to {high:.3f}")
bpy.context.view_layer.objects.active = mast
mast.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT, "Assets", "Art", "Tank", "Mast.fbx"), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                         bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
