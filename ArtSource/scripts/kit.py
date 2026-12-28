"""Shapes for small parts added to the finished tank (mast.py, slats.py). Everything goes into one mesh.
No textures of their own: every face lies on a plain patch of the tank's painted texture."""
import bpy, bmesh, math, os
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PATCH = {"Paint": (.152, .072), "Dark": (.242, .758)}  # middle of a plain patch in TankBody_BaseColor
bpy.ops.wm.read_factory_settings(use_empty=True)
bm, uv = None, None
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


def start():
    """Whatever is made from now on belongs to a new object."""
    global bm, uv
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")


def finish_object(name, materials):
    data = bpy.data.meshes.new(name)
    bm.to_mesh(data)
    bm.free()
    for material in materials:
        data.materials.append(bpy.data.materials.get(material) or bpy.data.materials.new(material))
    data.set_sharp_from_angle(angle=math.radians(35))
    made = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(made)
    made.select_set(True)
    bpy.context.view_layer.objects.active = made
    print(f"{name}: {sum(len(p.vertices) - 2 for p in data.polygons)} triangles")
    return made


def export(name):
    """All selected objects, the same settings as the tank."""
    bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT, "Assets", "Art", "Tank", name + ".fbx"), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
