"""Rough shapes of every tank part. Run inside Blender; replaces only the collection "Tank"."""
import bpy, bmesh, math
from mathutils import Vector

OLIVE, DARK, STEEL, RUBBER, ERA = (.075, .08, .038, 1), (.03, .03, .028, 1), (.12, .115, .105, 1), (.02, .02, .02, 1), (.11, .105, .055, 1)

old = bpy.data.collections.get("Tank")
if old:
    for o in list(old.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    tank = old
else:
    tank = bpy.data.collections.new("Tank")
    bpy.context.scene.collection.children.link(tank)
world_pivot = {}


def add(name, mesh, pivot, parent, color):
    data = None
    if mesh is not None:
        bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
        bmesh.ops.translate(mesh, verts=mesh.verts, vec=-Vector(pivot))
        if (stale := bpy.data.meshes.get(name)) and stale.users == 0:
            bpy.data.meshes.remove(stale)
        data = bpy.data.meshes.new(name)
        mesh.to_mesh(data)
        mesh.free()
    o = bpy.data.objects.new(name, data)
    if data is None:
        o.empty_display_size = .15
    tank.objects.link(o)
    o.color = color
    world_pivot[name] = Vector(pivot)
    o.parent = bpy.data.objects.get(parent) if parent else None
    o.location = Vector(pivot) - (world_pivot[parent] if parent else Vector())
    return o


def solid(*groups):
    """Each group of points becomes one convex body."""
    out = bmesh.new()
    for points in groups:
        part = bmesh.new()
        for p in points:
            part.verts.new(p)
        hull = bmesh.ops.convex_hull(part, input=part.verts)
        junk = [v for v in hull["geom_interior"] + hull["geom_unused"] if isinstance(v, bmesh.types.BMVert)]
        bmesh.ops.delete(part, geom=junk, context="VERTS")
        bmesh.ops.dissolve_limit(part, angle_limit=.01, verts=part.verts, edges=part.edges)
        bmesh.ops.recalc_face_normals(part, faces=part.faces)
        temp = bpy.data.meshes.new("temp")
        part.to_mesh(temp)
        out.from_mesh(temp)
        bpy.data.meshes.remove(temp)
        part.free()
    return out


def extrude(profile, x0, x1):
    return [(x, y, z) for x in (x0, x1) for y, z in profile]


def box(x0, x1, y0, y1, z0, z1):
    return [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]


def rod(center, axis, r0, r1, length, n=32):
    c, a = Vector(center), Vector(axis).normalized()
    u = a.orthogonal().normalized()
    v = a.cross(u)
    return [tuple(c + a * (t * length) + (u * math.cos(k * math.tau / n) + v * math.sin(k * math.tau / n)) * r)
            for t, r in ((-.5, r0), (.5, r1)) for k in range(n)]


def mirror(points):
    return [(-x, y, z) for x, y, z in points]


# --- hull -----------------------------------------------------------------------------------
tub = extrude([(-2.75, .45), (-3.3, .8), (-3.3, 1.02), (3.3, 1.02), (3.3, .75), (3.0, .45)], -1.18, 1.18)
upper = extrude([(-3.38, 1.0), (-1.95, 1.4), (3.38, 1.4), (3.38, 1.0)], -1.7, 1.7)
add("Hull", solid(tub, upper), (0, 0, 0), None, OLIVE)
add("Armor_HullFront", solid(
    extrude([(-3.5, 1.0), (-3.38, 1.0), (-1.95, 1.4), (-1.95, 1.47), (-3.5, 1.06)], -1.7, 1.7),
    extrude([(-3.5, 1.05), (-3.5, .98), (-2.85, .5), (-2.75, .5), (-3.3, .98)], -1.18, 1.18)), (0, 0, 0), "Hull", OLIVE)
skirt = extrude([(-3.3, .98), (-3.05, .62), (3.0, .62), (3.35, .9), (3.35, 1.4), (-1.95, 1.4)], 1.74, 1.8)
add("Armor_HullLeft", solid(skirt), (0, 0, 0), "Hull", OLIVE)
add("Armor_HullRight", solid(mirror(skirt)), (0, 0, 0), "Hull", OLIVE)
add("Armor_HullRear", solid(box(-1.7, 1.7, 3.38, 3.5, 1.0, 1.42), box(-1.18, 1.18, 3.3, 3.42, .72, 1.0)), (0, 0, 0), "Hull", OLIVE)
add("Armor_HullTop", solid(box(-1.72, 1.72, -1.95, 3.42, 1.4, 1.45), box(-1.3, 1.3, 1.9, 3.3, 1.45, 1.49)), (0, 0, 0), "Hull", OLIVE)

# --- running gear ---------------------------------------------------------------------------
SPROCKET, IDLER, END_R, END_Z = 3.12, -3.12, .25, .78


def track(x0, x1, thickness=.045):
    circles = [(IDLER, END_Z, END_R), (SPROCKET, END_Z, END_R), (-2.7, .35, .35), (2.7, .35, .35)]
    loops = []
    for grow in (0, thickness):  # support function of the circles gives the taut belt around them
        loop = []
        for k in range(192):
            a = k * math.tau / 192
            y, z, r = max(circles, key=lambda c: c[0] * math.cos(a) + c[1] * math.sin(a) + c[2])
            loop.append((y + math.cos(a) * (r + grow), z + math.sin(a) * (r + grow)))
        loops.append(loop)
    m = bmesh.new()
    rings = [[m.verts.new((x, y, z)) for y, z in loop] for loop in loops for x in (x0, x1)]
    inner0, inner1, outer0, outer1 = rings
    for k in range(192):
        n = (k + 1) % 192
        for a, b in ((inner0, inner1), (inner1, outer1), (outer1, outer0), (outer0, inner0)):
            m.faces.new((a[k], a[n], b[n], b[k]))
    return m


for side, s in (("L", 1), ("R", -1)):
    add(f"Track_{side}", track(*sorted((s * 1.25, s * 1.73))), (0, 0, 0), "Hull", STEEL)
    for i in range(7):
        c = (s * 1.49, -2.7 + i * .9, .35)
        add(f"Wheel_{side}_{i + 1:02}", solid(rod((c[0] - .11, *c[1:]), (1, 0, 0), .35, .35, .16), rod((c[0] + .11, *c[1:]), (1, 0, 0), .35, .35, .16),
            rod(c, (1, 0, 0), .12, .12, .42)), c, "Hull", RUBBER)
    for name, y in (("Sprocket", SPROCKET), ("Idler", IDLER)):
        c = (s * 1.49, y, END_Z)
        add(f"{name}_{side}", solid(rod(c, (1, 0, 0), END_R - .01, END_R - .01, .4)), c, "Hull", DARK)

# --- turret ---------------------------------------------------------------------------------
T = (0, 0, 1.5)
core = [(x * s, y, z) for s in (1, -1) for x, y, z in ((.45, -1.45, 1.52), (1.2, -.7, 1.52), (1.2, 1.2, 1.52), (.95, 1.9, 1.6),
                                                      (.45, -1.2, 2.2), (1.05, -.5, 2.22), (1.05, 1.2, 2.22), (.85, 1.9, 2.18))]
head = box(-.78, -.42, .3, .66, 2.2, 2.32)
sight = rod((-.6, .48, 2.41), (0, 0, 1), .13, .11, .18)
hatch = rod((.5, .35, 2.24), (0, 0, 1), .3, .3, .06)
ring = rod((0, 0, 1.485), (0, 0, 1), 1.05, 1.05, .07, 48)
add("Turret", solid(core, head, sight, hatch, ring), T, "Hull", OLIVE)
cheek = [(.32, -2.05, 1.86), (.32, -1.95, 1.7), (.32, -1.35, 1.55), (.32, -1.1, 2.24), (.32, -1.3, 1.55), (1.42, -.75, 1.86), (1.32, -.7, 1.6), (1.2, -.5, 2.24),
         (1.25, -.4, 1.6), (1.3, -.4, 2.1), (.5, -.9, 2.24)]
add("Armor_TurretFront", solid(cheek, mirror(cheek)), T, "Turret", OLIVE)
flank = [(1.18, -.42, 1.58), (1.36, -.42, 1.66), (1.38, -.42, 1.95), (1.05, -.42, 2.24), (1.18, 1.5, 1.6), (1.34, 1.5, 1.68), (1.34, 1.5, 1.95), (1.03, 1.5, 2.22)]
add("Armor_TurretSides", solid(flank, mirror(flank)), T, "Turret", OLIVE)
add("Armor_TurretRear", solid([(x * s, y, z) for s in (1, -1) for x, y, z in
    ((1.12, 1.52, 1.68), (1.12, 2.3, 1.74), (1.05, 1.52, 2.18), (1.0, 2.3, 2.14))]), T, "Turret", OLIVE)

G = (0, -1.5, 1.95)
barrel = [rod((0, -4.0, 1.95), (0, -1, 0), .105, .085, 5.0), rod((0, -4.0, 1.95), (0, -1, 0), .15, .15, .75), rod((0, -6.45, 1.95), (0, -1, 0), .1, .1, .16)]
mantlet = [(x * s, y, z) for s in (1, -1) for x, y, z in ((.29, -1.1, 1.62), (.29, -1.1, 2.2), (.2, -2.05, 1.76), (.2, -2.05, 2.1))]
add("Gun", solid(mantlet, *barrel), G, "Turret", DARK)
add("Muzzle", None, (0, -6.55, 1.95), "Gun", DARK)
add("CoaxMuzzle", None, (-.14, -2.08, 2.0), "Gun", DARK)
add("Periscope", None, (-.6, .48, 2.42), "Turret", DARK)
add("CameraTarget", None, (0, 0, 2.2), "Hull", DARK)

# --- add-on protection ----------------------------------------------------------------------
count = 0
for row in range(2):
    for col in range(6):
        y0 = -3.2 + row * .58
        x0 = -1.62 + col * .545
        z = lambda y: 1.06 + (y + 3.5) * (1.47 - 1.06) / 1.55
        count += 1
        add(f"ERA_{count:02}", solid([(x, y, z(y) + h) for x in (x0, x0 + .51) for y in (y0, y0 + .53) for h in (0, .07)]), (0, 0, 0), "Hull", ERA)
for s in (1, -1):
    for i in range(6):
        y0 = -2.55 + i * .62
        count += 1
        x = sorted((s * 1.8, s * 1.87))
        add(f"ERA_{count:02}", solid([(px, y, z) for px in x for y in (y0 + .02, y0 + .58) for z in (.95, 1.34)]), (0, 0, 0), "Hull", ERA)
bars = [box(-1.15, 1.15, 2.62, 2.65, 1.62 + i * .1, 1.65 + i * .1) for i in range(6)]
for s in (1, -1):
    bars += [box(*sorted((s * 1.4, s * 1.43)), 1.55, 2.65, 1.62 + i * .1, 1.65 + i * .1) for i in range(6)]
    bars += [box(*sorted((s * 1.12, s * 1.15)), 2.3, 2.65, 1.7 + i * .3, 1.73 + i * .3) for i in range(2)]
    bars += [box(*sorted((s * 1.38, s * 1.41)), y, y + .03, 1.6, 2.16) for y in (1.6, 2.1, 2.6)]
    bars += [box(*sorted((s * 1.1, s * 1.42)), 2.62, 2.65, 1.62 + i * .1, 1.65 + i * .1) for i in range(6)]
add("Slat_Turret", solid(*bars), T, "Turret", DARK)
for side, s in (("L", 1), ("R", -1)):
    c = (s * 1.0, .9, 2.28)
    add(f"APS_{side}", solid(box(c[0] - .17, c[0] + .17, .66, 1.14, 2.2, 2.3), rod((c[0] + s * .06, .78, 2.34), (s, -.4, .35), .06, .06, .3, 16),
        rod((c[0] + s * .06, 1.0, 2.34), (s, .4, .35), .06, .06, .3, 16)), c, "Turret", DARK)
bpy.context.view_layer.update()
