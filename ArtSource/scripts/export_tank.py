"""Writes Assets/Art/Tank/Tank.fbx with three levels of detail.
blender --background ArtSource/tank.blend --python ArtSource/scripts/export_tank.py
Unity receives: the named parts (LOD0), one TrackLink that the game lays along the belt,
and merged shells <Group>_LOD1 / _LOD2."""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(bpy.data.filepath))
tank = bpy.data.collections["Tank"]
scene = bpy.data.scenes["Tank"]
bpy.context.window.scene = scene
bpy.context.view_layer.update()
RUNNING = ("Wheel_", "Sprocket_", "Idler_", "Track_")
body, running = (bpy.data.materials.new(n) for n in ("TankBody", "TankRunning"))
part = lambda n: tank.objects[n]
names = [o.name for o in tank.objects if o.type == "MESH"]

for n in names:
    data = part(n).data
    data.materials.clear()
    data.materials.append(running if n.startswith(RUNNING) else body)
    data.polygons.foreach_set("material_index", [0] * len(data.polygons))


def add(name, data, pivot, parent):
    o = bpy.data.objects.new(name, data)
    tank.objects.link(o)
    o.parent = part(parent)
    o.matrix_world = Matrix.Translation(pivot)
    return o


def shell(group, members, parent, level, small, ratio):
    """Members merged into one mesh, without the small bodies, then simplified."""
    pivot = part(parent).matrix_world.translation.copy()
    bm = bmesh.new()
    for n in members:
        data = part(n).data.copy()
        data.transform(Matrix.Translation(-pivot) @ part(n).matrix_world)
        bm.from_mesh(data)
        bpy.data.meshes.remove(data)
    todo, junk = set(bm.verts), []
    while todo:
        stack, island = [todo.pop()], []
        while stack:
            v = stack.pop()
            island.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w in todo:
                    todo.remove(w)
                    stack.append(w)
        size = [max(v.co[i] for v in island) - min(v.co[i] for v in island) for i in range(3)]
        if sorted(size)[1] < small:  # bolts, welds, handles, thin rods
            junk += island
    bmesh.ops.delete(bm, geom=junk, context="VERTS")
    data = bpy.data.meshes.new(f"{group}_LOD{level}")
    bm.to_mesh(data)
    bm.free()
    if not data.polygons:
        return
    data.materials.append(running if members[0].startswith(RUNNING) else body)
    o = add(data.name, data, pivot, parent)
    m = o.modifiers.new("Simplify", "DECIMATE")
    m.ratio = ratio
    simple = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    o.modifiers.clear()
    o.data = simple
    simple.name = o.name
    simple.set_sharp_from_angle(angle=math.radians(40))


groups = {"Hull": (["Hull", "Suspension"] + [n for n in names if n.startswith("Armor_Hull")], "Hull"),
          "Turret": (["Turret", "Antennas"] + [n for n in names if n.startswith("Armor_Turret")], "Turret"),
          "Gun": (["Gun"], "Gun"), "ERA": ([n for n in names if n.startswith("ERA_")], "Hull"),
          "Slat": (["Slat_Turret"], "Turret"), "APS": (["APS_L", "APS_R"], "Turret"),
          "Wheels": ([n for n in names if n.startswith(("Wheel_", "Sprocket_", "Idler_"))], "Hull")}
#          LOD1: small, ratio     LOD2: small, ratio
simplify = {"Hull": ((.045, .45), (.16, .14)), "Turret": ((.045, .4), (.16, .12)), "Gun": ((.045, .35), (.1, .1)), "ERA": ((.045, .35), (.3, .07)),
            "Slat": ((0, 1), (0, .2)), "APS": ((.045, .4), (.12, .12)), "Wheels": ((.045, .4), (.14, .07))}
for group, (members, parent) in groups.items():
    for level in (1, 2):
        shell(group, members, parent, level, *simplify[group][level - 1])

# --- one link back in its own frame: y along the belt, z outwards --------------------------------
R, PITCH = .25, .145
circles = [(-3.12, .78, R), (3.12, .78, R), (-2.7, .35, .35), (2.7, .35, .35)]
belt = []
for k in range(4000):
    a = k * math.tau / 4000
    y, z, r = max(circles, key=lambda c: c[0] * math.cos(a) + c[1] * math.sin(a) + c[2])
    belt.append((y + math.cos(a) * r, z + math.sin(a) * r))
belt = np.array(belt + belt[:1])
walked = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(belt, axis=0), axis=1))])
links = round(walked[-1] / PITCH)
step = walked[-1] / links
at = lambda d: Vector((0, np.interp(d % walked[-1], walked, belt[:, 0]), np.interp(d % walked[-1], walked, belt[:, 1])))
a, b = at(-.5 * step), at(.5 * step)
along = (b - a).normalized()
out = Vector((1, 0, 0)).cross(along) * -1
frame = Matrix.Translation((a + b) / 2 + Vector((1.49, 0, 0))) @ Matrix((along.cross(out), along, out)).transposed().to_4x4()
data = part("Track_L").data.copy()
bm = bmesh.new()
bm.from_mesh(data)
bm.faces.ensure_lookup_table()
bmesh.ops.delete(bm, geom=bm.faces[len(bm.faces) // links:], context="FACES")
bm.to_mesh(data)
bm.free()
data.transform(frame.inverted())
data.name = "TrackLink"
print("LINK", [round(v, 3) for v in (min(v.co.x for v in data.vertices), max(v.co.x for v in data.vertices), min(v.co.y for v in data.vertices),
      max(v.co.y for v in data.vertices), min(v.co.z for v in data.vertices), max(v.co.z for v in data.vertices))], "links", links, "step", round(step, 4))
add("TrackLink", data, (0, 0, 0), "Hull")

# --- plain belts for the distance; the texture is taken from the pads -------------------------------
uv = np.empty(len(data.loops) * 2)
data.uv_layers.active.uv.foreach_get("vector", uv)
top = max(data.polygons, key=lambda p: p.center.z * 100 + p.area)
spot = [uv.reshape(-1, 2)[i] for i in top.loop_indices]
for side, s in (("L", 1), ("R", -1)):
    bm = bmesh.new()
    layer = bm.loops.layers.uv.new("UVMap")
    n = 72
    rings = []
    for i in range(n):
        p = at(walked[-1] * i / n)
        t = (at(walked[-1] * i / n + .02) - at(walked[-1] * i / n - .02)).normalized()
        o = Vector((1, 0, 0)).cross(t) * -1
        rings.append([bm.verts.new(p + o * h + Vector((s * x, 0, 0))) for h, x in ((0, 1.25), (.048, 1.25), (.048, 1.73), (0, 1.73))])
    for i in range(n):
        p, q = rings[i], rings[(i + 1) % n]
        for k in range(4):
            f = bm.faces.new((p[k], p[(k + 1) % 4], q[(k + 1) % 4], q[k]))
            for loop, c in zip(f.loops, spot):
                loop[layer].uv = c
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    data = bpy.data.meshes.new(f"Belt_{side}")
    bm.to_mesh(data)
    bm.free()
    data.materials.append(running)
    add(data.name, data, (0, 0, 0), "Hull")
for n in ("Track_L", "Track_R"):  # only a place in the hierarchy, the links are drawn by the game
    mesh = part(n).data
    bpy.data.objects.remove(part(n), do_unlink=True)
    add(n, None, (0, 0, 0), "Hull")

bpy.context.view_layer.update()
tris = {}
for o in tank.objects:
    if o.type == "MESH":
        key = o.name[-4:] if "_LOD" in o.name else "LOD0" if not o.name.startswith(("Belt", "TrackLink")) else o.name
        tris[key] = tris.get(key, 0) + sum(len(p.vertices) - 2 for p in o.data.polygons)
print("TRIS", tris)
for o in tank.objects:  # flat: the exporter spoils the axes of deeper levels, BuildTankPrefab.cs puts the parts together
    if o.parent:
        place = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = place
bpy.context.view_layer.update()
bpy.ops.object.select_all(action="DESELECT")
for o in tank.objects:
    o.hide_set(False)
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT, "Assets", "Art", "Tank", "Tank.fbx"), use_selection=True, object_types={"MESH", "EMPTY"}, axis_forward="-Z", axis_up="Y",
                         bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
