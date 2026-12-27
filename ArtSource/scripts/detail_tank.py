"""Detailed tank. Run inside Blender; replaces only the collection "Tank". Proportions come from blockout_tank.py.
The tank faces -Y, its left side is +X. Every part keeps the name and pivot of the approved blockout."""
import bpy, bmesh, math, random
import numpy as np
from mathutils import Matrix, Vector

random.seed(4)
COLORS = {"Paint": (.075, .08, .038, 1), "Dark": (.03, .03, .028, 1), "Steel": (.17, .16, .145, 1), "Rubber": (.018, .018, .018, 1),
          "Era": (.105, .1, .052, 1), "Glass": (.01, .03, .045, 1), "Canvas": (.12, .105, .065, 1), "Lamp": (.35, .33, .28, 1), "Red": (.25, .01, .008, 1)}
MATERIALS = list(COLORS)
for key, color in COLORS.items():
    m = bpy.data.materials.get("T_" + key) or bpy.data.materials.new("T_" + key)
    m.use_nodes = True
    m.diffuse_color = color
    shader = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Metallic"].default_value = 1 if key == "Steel" else 0
    shader.inputs["Roughness"].default_value = {"Glass": .08, "Steel": .45, "Lamp": .2}.get(key, .75)

tank = bpy.data.collections.get("Tank") or bpy.data.collections.new("Tank")
if tank.name not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(tank)
for o in list(tank.objects):
    data = o.data
    bpy.data.objects.remove(o, do_unlink=True)
    if data and data.users == 0:
        bpy.data.meshes.remove(data)
world_pivot = {}


def link(name, data, pivot, parent):
    o = bpy.data.objects.new(name, data)
    if data is None:
        o.empty_display_size = .15
    tank.objects.link(o)
    world_pivot[name] = Vector(pivot)
    o.parent = bpy.data.objects.get(parent) if parent else None
    o.location = Vector(pivot) - (world_pivot[parent] if parent else Vector())
    return o


def hull_of(points):
    part = bmesh.new()
    for p in points:
        part.verts.new(p)
    made = bmesh.ops.convex_hull(part, input=part.verts)
    junk = {v for v in made["geom_interior"] + made["geom_unused"] if isinstance(v, bmesh.types.BMVert)}
    bmesh.ops.delete(part, geom=list(junk), context="VERTS")
    bmesh.ops.dissolve_limit(part, angle_limit=.01, verts=part.verts, edges=part.edges)
    bmesh.ops.recalc_face_normals(part, faces=part.faces)
    return part


def cut(points, at, normal, gap=.012):
    """Splits a convex body into two with a narrow gap between them."""
    n, pieces = Vector(normal).normalized(), []
    for side in (1, -1):
        part = hull_of(points)
        bmesh.ops.bisect_plane(part, geom=part.verts[:] + part.edges[:] + part.faces[:], plane_co=Vector(at) + n * side * gap / 2, plane_no=n * side, clear_inner=True)
        pieces.append([v.co.copy() for v in part.verts])
        part.free()
    return [p for p in pieces if len(p) > 3]


def box(x0, x1, y0, y1, z0, z1):
    return [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]


def extrude(profile, x0, x1):
    return [(x, y, z) for x in (x0, x1) for y, z in profile]


def mirror(points):
    return [(-x, y, z) for x, y, z in points]


def turned(points, center, axis, degrees):
    m = Matrix.Rotation(math.radians(degrees), 3, axis)
    c = Vector(center)
    return [m @ (Vector(p) - c) + c for p in points]


def arc(center, u, v, radius, start, end, n):
    c, u, v = Vector(center), Vector(u), Vector(v)
    return [c + (u * math.cos(a) + v * math.sin(a)) * radius for a in (math.radians(start + (end - start) * i / n) for i in range(n + 1))]


class Part:
    """One named object put together from many small closed bodies."""
    def __init__(self, name, pivot=(0, 0, 0), parent="Hull"):
        self.name, self.pivot, self.parent, self.mesh = name, pivot, parent, bmesh.new()

    def take(self, piece, material):
        index = MATERIALS.index(material)
        for f in piece.faces:
            f.material_index = index
        temp = bpy.data.meshes.new("temp")
        piece.to_mesh(temp)
        piece.free()
        self.mesh.from_mesh(temp)
        bpy.data.meshes.remove(temp)

    def solid(self, points, material="Paint", bevel=.012, segments=2):
        piece = hull_of(points)
        if bevel:
            sharp = [e for e in piece.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > .35]
            bmesh.ops.bevel(piece, geom=sharp, offset=bevel, segments=segments, profile=.5, affect="EDGES", clamp_overlap=True)
        self.take(piece, material)

    def lathe(self, profile, center, axis, n=24, material="Paint"):
        """Profile of (distance along the axis, radius); starts and ends on the axis to stay closed."""
        c, a = Vector(center), Vector(axis).normalized()
        u = a.orthogonal().normalized()
        v = a.cross(u)
        piece, rings = bmesh.new(), []
        for t, r in profile:
            if r < 1e-5:
                rings.append([piece.verts.new(c + a * t)])
            else:
                rings.append([piece.verts.new(c + a * t + (u * math.cos(k * math.tau / n) + v * math.sin(k * math.tau / n)) * r) for k in range(n)])
        for p, q in zip(rings, rings[1:]):
            for k in range(n):
                j = (k + 1) % n
                corners = [p[k % len(p)], p[j % len(p)], q[j % len(q)], q[k % len(q)]]
                corners = [x for i, x in enumerate(corners) if x not in corners[:i]]
                if len(corners) > 2:
                    piece.faces.new(corners)
        bmesh.ops.recalc_face_normals(piece, faces=piece.faces)
        self.take(piece, material)

    def tube(self, path, radius, n=8, material="Paint", wobble=0):
        path = [Vector(p) for p in path]
        piece, rings, u = bmesh.new(), [], None
        for i, p in enumerate(path):
            a = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
            u = a.orthogonal().normalized() if u is None else (u - a * u.dot(a)).normalized()
            v = a.cross(u)
            r = radius * (1 + random.uniform(-wobble, wobble))
            rings.append([piece.verts.new(p + (u * math.cos(k * math.tau / n) + v * math.sin(k * math.tau / n)) * r) for k in range(n)])
        for p, q in zip(rings, rings[1:]):
            for k in range(n):
                piece.faces.new((p[k], p[(k + 1) % n], q[(k + 1) % n], q[k]))
        piece.faces.new(rings[0])
        piece.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(piece, faces=piece.faces)
        self.take(piece, material)

    def weld(self, *path):
        """A slightly uneven bead laid along the seam."""
        for a, b in zip(path, path[1:]):
            a, b = Vector(a), Vector(b)
            n = max(2, round((b - a).length / .05))
            self.tube([a.lerp(b, i / n) for i in range(n + 1)], .011, 5, wobble=.28)

    def bolts(self, places, normal, radius=.016, height=.012, material="Paint"):
        for p in places:
            self.lathe([(-.004, 0), (-.004, radius), (height, radius * .82), (height, 0)], p, normal, 6, material)

    def handle(self, a, b, out, radius=.011, material="Paint"):
        a, b, out = Vector(a), Vector(b), Vector(out)
        side = (b - a).normalized() * out.length * .35
        self.tube([a, a + out * .7, a + out + side, b + out - side, b + out * .7, b], radius, 8, material)

    def done(self):
        bmesh.ops.translate(self.mesh, verts=self.mesh.verts, vec=-Vector(self.pivot))
        return finish(self.name, self.mesh, self.pivot, self.parent)


def finish(name, mesh, pivot, parent):
    stale = bpy.data.meshes.get(name)
    if stale and stale.users == 0:
        bpy.data.meshes.remove(stale)
    data = bpy.data.meshes.new(name)
    mesh.to_mesh(data)
    mesh.free()
    for key in MATERIALS:
        data.materials.append(bpy.data.materials["T_" + key])
    data.polygons.foreach_set("use_smooth", [True] * len(data.polygons))
    data.set_sharp_from_angle(angle=math.radians(38))
    return link(name, data, pivot, parent)


# --- hull -----------------------------------------------------------------------------------
p = Part("Hull", parent=None)
p.solid(extrude([(-2.75, .45), (-3.3, .8), (-3.3, 1.02), (3.3, 1.02), (3.3, .75), (3.0, .45)], -1.18, 1.18), bevel=.02)
p.solid(extrude([(-3.38, 1.0), (-1.95, 1.4), (3.38, 1.4), (3.38, 1.0)], -1.2, 1.2), bevel=0)
for s in (1, -1):
    x = sorted((s * 1.15, s * 1.7))
    p.solid(extrude([(-2.98, 1.11), (-1.95, 1.4), (3.38, 1.4), (3.38, 1.11)], *x), bevel=.01, segments=1)
    p.solid(box(*sorted((s * 1.24, s * 1.74)), -3.47, -3.45, .7, 1.02), "Rubber", .004, 1)
    p.solid(box(*sorted((s * 1.24, s * 1.74)), 3.45, 3.47, .62, 1.1), "Rubber", .004, 1)
    # headlight cluster behind a guard
    p.solid(box(*sorted((s * 1.36, s * 1.64)), -3.42, -3.25, 1.05, 1.12), bevel=.008, segments=1)
    for dx, r in ((1.44, .052), (1.565, .038)):
        p.lathe([(-.13, 0), (-.13, r * .5), (-.09, r), (.0, r), (.004, r * 1.12), (.02, r * 1.12), (.02, r * .92), (.008, r * .9)] + [(.008, 0)], (s * dx, -3.42, 1.175), (0, -1, 0), 20)
        p.lathe([(.002, 0), (.002, r * .9), (.012, r * .8), (.02, 0)], (s * dx, -3.42, 1.175), (0, -1, 0), 20, "Lamp")
    for dx in (1.37, 1.505, 1.63):
        p.tube([(s * dx, -3.27, 1.1), (s * dx, -3.32, 1.24), (s * dx, -3.46, 1.25), (s * dx, -3.485, 1.2), (s * dx, -3.485, 1.08)], .009, 8, "Dark")
    p.tube([(s * 1.36, -3.485, 1.2), (s * 1.64, -3.485, 1.2)], .009, 8, "Dark")
    # rear lights, tow hooks, spare track links
    p.solid(box(*sorted((s * 1.38, s * 1.62)), 3.49, 3.53, 1.2, 1.33), bevel=.008)
    for dx, m in ((1.44, "Red"), (1.555, "Lamp")):
        p.lathe([(0, 0), (0, .038), (.012, .038), (.02, .025), (.022, 0)], (s * dx, 3.53, 1.265), (0, 1, 0), 18, m)
    for y, z, d in ((3.42, .86, 1), (-3.36, .82, -1)):
        p.solid(box(*sorted((s * .82, s * 1.02)), *sorted((y - d * .1, y + d * .015)), z - .1, z + .1), bevel=.012)
        p.tube(arc((s * .92, y + d * .01, z), (0, 0, 1), (0, d, 0), .062, -10, 190, 12), .021, 10, "Dark")
        p.bolts([(s * (.92 + a), y + d * .015, z + b) for a in (-.075, .075) for b in (-.075, .075)], (0, d, 0))
# exhaust with louvers
p.solid(box(.45, 1.2, 3.42, 3.52, 1.03, 1.37), "Dark", .008)
for z in (1.02, 1.36):
    p.solid(box(.43, 1.22, 3.49, 3.55, z, z + .03), bevel=.006)
for x in (.43, 1.19):
    p.solid(box(x, x + .03, 3.49, 3.55, 1.02, 1.39), bevel=.006)
for i in range(7):
    c = (.82, 3.525, 1.075 + i * .042)
    p.solid(turned(box(.45, 1.2, 3.497, 3.553, c[2] - .004, c[2] + .004), c, "X", -35), "Dark", 0)
# field telephone, tools and an access plate at the back
p.solid(box(-1.28, -1.05, 3.45, 3.53, 1.08, 1.34), bevel=.012)
p.handle((-1.25, 3.53, 1.15), (-1.25, 3.53, 1.28), (0, .025, 0), .007)
p.bolts([(x, 3.53, z) for x in (-1.09, -1.24) for z in (1.1, 1.32)], (0, 1, 0), .009, .008)
p.solid(box(-.55, .55, 3.38, 3.43, .74, .97), bevel=.01)
p.bolts([(x * .1, 3.43, z) for x in range(-5, 6, 2) for z in (.765, .945)], (0, 1, 0))
p.solid(box(-.85, -.05, 3.49, 3.505, 1.06, 1.36), bevel=.006)
p.bolts([(-.82 + i * .148, 3.505, z) for i in range(6) for z in (1.085, 1.335)], (0, 1, 0), .012)
# belly hatches and torsion bar covers show when the tank climbs
p.solid(box(-.3, .3, -1.9, -1.4, .452, .47), bevel=.004, segments=1)
p.done()

p = Part("Suspension")
for s in (1, -1):
    for i in range(7):
        y = -2.7 + i * .9
        back = min(y + .42, 3.05)
        p.tube([(s * 1.15, back, .56), (s * 1.24, back, .56), (s * 1.27, back - .06, .54), (s * 1.27, y + .05, .37), (s * 1.3, y, .35), (s * 1.38, y, .35)], .055, 10, "Dark")
        p.lathe([(0, 0), (0, .12), (.03, .12), (.045, .1), (.045, 0)], (s * 1.17, back, .56), (s, 0, 0), 16)
    for y in (-2.45, -1.55, 2.35):
        p.tube([(s * 1.24, y, .5), (s * 1.24, y - .12, .92)], .042, 10, "Dark")
    for y, z in ((3.12, .78), (-3.12, .78)):
        p.lathe([(0, 0), (0, .2), (.05, .2), (.08, .16), (.08, 0)], (s * 1.17, y, z), (s, 0, 0), 24)
p.done()

# --- hull armour ----------------------------------------------------------------------------
p = Part("Armor_HullFront")
upper = extrude([(-3.5, 1.0), (-3.38, 1.0), (-1.95, 1.4), (-1.95, 1.47), (-3.5, 1.06)], -1.7, 1.7)
p.solid(upper, bevel=.014)
p.solid(extrude([(-3.5, 1.05), (-3.5, .98), (-2.85, .5), (-2.75, .5), (-3.3, .98)], -1.18, 1.18), bevel=.012)
glacis = lambda y: 1.06 + (y + 3.5) * .41 / 1.55
down = Vector((0, -.48, -.65)).normalized()
low = lambda t: (-3.5 + .65 * t, .98 - .48 * t)
for t in (.1, .9):
    y, z = low(t)
    p.bolts([(-1.05 + i * .3, y, z) for i in range(8)], down, .018)
p.weld((-1.68, -3.485, 1.035), (1.68, -3.485, 1.035))
for s in (1, -1):
    p.weld((s * 1.69, -3.47, glacis(-3.47)), (s * 1.69, -1.97, glacis(-1.97)))
    for y in (-3.33, -2.0):
        p.tube(arc((s * 1.62 if y > -3 else s * 1.2, y, glacis(y) + .005), (0, 1, 0), (0, 0, 1), .042, 0, 180, 8), .011, 8)
p.done()

top = lambda y: .98 + (min(y, -1.95) + 3.3) * .42 / 1.35
bottom = lambda y: .98 - (y + 3.3) * .36 / .25 if y < -3.05 else .62 if y < 3 else .62 + (y - 3) * .28 / .35
breaks = (-3.05, -1.95, 3.0)
for name, s in (("Armor_HullLeft", 1), ("Armor_HullRight", -1)):
    p = Part(name)
    edges = [-3.3, -2.62, -1.95, -.9, .15, 1.2, 2.25, 3.35]
    for a, b in zip(edges, edges[1:]):
        a, b = a + .007, b - .007
        ys = [a, *[k for k in breaks if a < k < b], b]
        p.solid([(s * x, y, z) for x in (1.74, 1.79) for y in ys for z in (bottom(y), top(y))], bevel=.009)
        if a > -2.7:
            p.solid([(s * x, y, z) for x in (1.745, 1.765) for y in (a, min(b, 3.0)) for z in (.47, .64)], "Rubber", .005, 1)
            p.bolts([(s * 1.79, a + .06 + i * (min(b, 3) - a - .12) / 4, .66) for i in range(5)], (s, 0, 0), .012, .01)
        p.solid([(s * x, y, z) for x in (1.785, 1.8) for y in (b - .16, b - .03) for z in (top(b) - .1, top(b) - .03)], bevel=.004, segments=1)
        p.bolts([(s * 1.8, b - d, top(b) - .065) for d in (.06, .13)], (s, 0, 0), .011, .008)
    p.done()

p = Part("Armor_HullRear")
for a, b in ((-1.7, -.905), (-.895, .39), (.41, 1.7)):
    p.solid(box(a, b, 3.38, 3.49, 1.0, 1.42), bevel=.012)
p.solid(box(-1.18, 1.18, 3.3, 3.41, .72, 1.0), bevel=.012)
p.weld((-1.68, 3.44, 1.422), (1.68, 3.44, 1.422))
p.done()

p = Part("Armor_HullTop")
p.solid(box(-1.72, 1.72, -1.95, 1.86, 1.4, 1.45), bevel=.01)
p.solid(box(-1.72, 1.72, 1.872, 3.42, 1.4, 1.45), bevel=.01)
p.lathe([(0, 1.1), (.05, 1.1), (.055, 1.12), (.055, 1.2), (.04, 1.23), (0, 1.23), (0, 1.1)], (0, 0, 1.445), (0, 0, 1), 64)
# driver's hatch with three periscopes
p.solid(box(-.31, .31, -1.8, -1.42, 1.45, 1.475), bevel=.008)
for x in (-.24, .24):
    p.tube([(x - .05, -1.41, 1.475), (x + .05, -1.41, 1.475)], .018, 10)
p.handle((-.08, -1.7, 1.473), (.08, -1.7, 1.473), (0, 0, .025), .007)
for x, turn in ((-.24, 22), (0, 0), (.24, -22)):
    c = (x, -1.885, 1.48)
    p.solid(turned(box(x - .085, x + .085, -1.93, -1.84, 1.445, 1.53), c, "Z", turn), bevel=.008)
    p.solid(turned(box(x - .068, x + .068, -1.936, -1.92, 1.472, 1.518), c, "Z", turn), "Glass", 0)
# engine deck: two grilles, a fan cover, access plates
for s in (1, -1):
    x0, x1 = (.1, 1.22) if s > 0 else (-1.22, -.1)
    for a in ((x0, x1, 1.98, 2.02), (x0, x1, 2.74, 2.78), (x0, x0 + .04, 2.0, 2.76), (x1 - .04, x1, 2.0, 2.76)):
        p.solid(box(*a, 1.445, 1.51), bevel=.007)
    p.solid(box(x0 + .02, x1 - .02, 2.0, 2.76, 1.44, 1.458), "Dark", 0)
    for i in range(15):
        c = ((x0 + x1) / 2, 2.05 + i * .049, 1.482)
        p.solid(turned(box(x0 + .03, x1 - .03, c[1] - .021, c[1] + .021, 1.479, 1.485), c, "X", 38), "Dark", 0)
    p.solid(box((x0 + x1) / 2 - .012, (x0 + x1) / 2 + .012, 2.0, 2.76, 1.46, 1.505), bevel=.003, segments=1)
    p.solid(box(x0, x1, 2.84, 3.32, 1.447, 1.472), bevel=.007)
    p.bolts([(x0 + .05 + i * (x1 - x0 - .1) / 5, y, 1.472) for i in range(6) for y in (2.88, 3.28)], (0, 0, 1), .014)
    p.handle((x0 + .4, 3.08, 1.47), (x0 + .7, 3.08, 1.47), (0, 0, .035), .009)
    # fuel filler, lifting eyes
    p.lathe([(0, 0), (0, .11), (.018, .11), (.022, .085), (.04, .08), (.045, .07), (.045, 0)], (s * 1.5, 1.5, 1.448), (0, 0, 1), 24)
    p.solid(box(s * 1.5 - .07, s * 1.5 + .07, 1.49, 1.51, 1.48, 1.502), bevel=.004, segments=1)
    for y in (-1.78, 3.3):
        p.tube(arc((s * 1.58, y, 1.45), (0, 1, 0), (0, 0, 1), .045, 0, 180, 8), .012, 8)
    p.bolts([(s * 1.66, -1.7 + i * .32, 1.45) for i in range(11)], (0, 0, 1), .013)
# tow cable on the left, tools on the right
cable = [(1.4, -1.0, 1.466), (1.42, -.85, 1.466), (1.38, 0, 1.466), (1.36, .9, 1.466), (1.34, 1.3, 1.466), (1.33, 1.8, 1.466), (1.36, 2.4, 1.466), (1.33, 2.9, 1.466), (1.25, 3.36, 1.466)]
smooth = [Vector(a).lerp(Vector(b), t / 4) for a, b in zip(cable, cable[1:]) for t in range(4)] + [Vector(cable[-1])]
p.tube(smooth, .016, 10, "Steel")
for c in (cable[0], cable[-1]):
    d = -1 if c is cable[0] else 1
    p.tube(arc((c[0], c[1] + d * .06, c[2]), (0, -d, 0), (1, 0, 0), .045, -170, 170, 14), .015, 8, "Steel")
for y in (-.4, .7, 2.1):
    p.solid(box(1.32, 1.45, y - .02, y + .02, 1.447, 1.49), bevel=.005, segments=1)
p.tube([(-1.5, 1.95, 1.475), (-1.5, 3.05, 1.475)], .019, 10, "Canvas")
p.solid([(-1.5 + x, y, 1.475 + z) for y, w in ((3.03, .05), (3.28, .11)) for x in (-w, w) for z in (-.008, .008)], "Dark", .003, 1)
p.tube([(-1.36, 1.95, 1.475), (-1.36, 2.9, 1.475)], .017, 10, "Canvas")
p.solid(box(-1.44, -1.28, 2.86, 2.93, 1.455, 1.497), "Dark", .008)
for y in (2.1, 2.8):
    p.solid(box(-1.55, -1.31, y - .014, y + .014, 1.447, 1.498), bevel=.004, segments=1)
p.done()

# --- turret ---------------------------------------------------------------------------------
T, UP = (0, 0, 1.5), (0, 0, 1)
p = Part("Turret", T)
p.solid([(x * s, y, z) for s in (1, -1) for x, y, z in ((.45, -1.45, 1.52), (1.2, -.7, 1.52), (1.2, 1.2, 1.52), (.95, 1.9, 1.6),
                                                      (.45, -1.2, 2.2), (1.05, -.5, 2.22), (1.05, 1.2, 2.22), (.85, 1.9, 2.18))], bevel=.02)
p.lathe([(-.035, 0), (-.035, 1.05), (.04, 1.05), (.04, 0)], (0, 0, 1.485), UP, 48, "Dark")
# commander's cupola: eight vision blocks around a domed lid
cx, cy = .5, .35
p.lathe([(0, 0), (0, .4), (.03, .4), (.045, .385), (.045, .3), (.075, .295), (.085, .27), (.105, .15), (.11, 0)], (cx, cy, 2.215), UP, 48)
for i in range(8):
    a = i * 45 + 22.5
    block = turned(box(cx - .06, cx + .06, cy - .39, cy - .315, 2.25, 2.33), (cx, cy, 2.3), "Z", a)
    p.solid(block, bevel=.007)
    p.solid(turned(box(cx - .048, cx + .048, cy - .396, cy - .38, 2.275, 2.32), (cx, cy, 2.3), "Z", a), "Glass", 0)
p.handle((cx - .07, cy + .05, 2.32), (cx + .07, cy + .05, 2.32), (0, 0, .028), .008)
p.solid(box(cx - .12, cx + .12, cy + .28, cy + .41, 2.25, 2.3), bevel=.01)
# loader's hatch
hx, hy = -.5, .96
p.lathe([(0, 0), (0, .29), (.022, .29), (.03, .275), (.03, .25), (.045, .245), (.052, .225), (.058, 0)], (hx, hy, 2.212), UP, 40)
p.handle((hx - .07, hy - .08, 2.265), (hx + .07, hy - .08, 2.265), (0, 0, .028), .008)
for x in (-.1, .1):
    p.tube([(hx + x - .04, hy + .28, 2.25), (hx + x + .04, hy + .28, 2.25)], .02, 10)
# commander's panoramic sight
sx, sy = -.6, .42
p.lathe([(0, 0), (0, .2), (.02, .2), (.03, .17), (.07, .165), (.08, .14), (.1, .14), (.1, 0)], (sx, sy, 2.215), UP, 32)
p.solid([(sx + x, sy + y, z) for x, y in ((-.12, -.11), (.12, -.11), (.13, .04), (.08, .13), (-.08, .13), (-.13, .04)) for z in (2.31, 2.49)], bevel=.016)
p.solid(box(sx - .085, sx + .085, sy - .118, sy - .1, 2.345, 2.455), "Glass", .003, 1)
p.solid(box(sx - .115, sx + .115, sy - .16, sy - .1, 2.478, 2.492), bevel=.004, segments=1)
# gunner's main sight with an armoured hood
p.solid([(x, y, z) for x in (-.86, -.5) for y, z in ((-.5, 2.2), (-.5, 2.37), (-.42, 2.4), (.02, 2.38), (.1, 2.2))], bevel=.014)
p.solid(box(-.825, -.68, -.508, -.49, 2.245, 2.35), "Glass", .003, 1)
p.solid(box(-.645, -.535, -.508, -.49, 2.255, 2.34), "Glass", .003, 1)
for a in ((-.86, -.5, -.545, -.49, 2.365, 2.378), (-.86, -.846, -.545, -.49, 2.22, 2.375), (-.514, -.5, -.545, -.49, 2.22, 2.375), (-.668, -.657, -.545, -.49, 2.22, 2.375)):
    p.solid(box(*a), bevel=.003, segments=1)
p.bolts([(x, y, 2.395 - (y + .42) * .045) for x in (-.83, -.53) for y in (-.36, -.16, -.02)], UP, .011, .009)
# machine gun on the cupola ring
mx, mz = .5, 2.44
p.lathe([(0, 0), (0, .035), (.12, .025), (.16, .03), (.16, 0)], (mx, -.02, 2.25), UP, 16, "Dark")
p.solid(box(mx - .035, mx + .035, -.22, .16, mz - .045, mz + .04), "Dark", .008)
p.solid(box(mx - .028, mx + .028, -.18, .08, mz + .035, mz + .055), "Dark", .005, 1)
p.lathe([(0, 0), (0, .026), (.28, .024), (.285, .014), (.72, .012), (.725, .02), (.79, .02), (.79, .008), (.74, .008), (.74, 0)], (mx, -.22, mz), (0, -1, 0), 16, "Dark")
for i in range(6):
    p.lathe([(0, 0), (0, .029), (.012, .029), (.012, 0)], (mx, -.25 - i * .042, mz), (0, -1, 0), 16, "Dark")
p.solid(box(mx + .05, mx + .15, -.14, .06, mz - .07, mz + .035), bevel=.007)
for x in (-.03, .03):
    p.tube([(mx + x, .16, mz), (mx + x, .24, mz + .01), (mx + x, .26, mz - .05)], .009, 8, "Dark")
# roof: blow-off panels, ventilator, lifting eyes, welds
for s in (1, -1):
    x = sorted((s * .06, s * .86))
    p.solid(box(*x, 1.3, 1.86, 2.195, 2.232), bevel=.009)
    p.bolts([(x[0] + .05 + i * .14, y, 2.232) for i in range(6) for y in (1.345, 1.815)], UP, .013)
    p.weld((s * 1.045, -.45, 2.222), (s * 1.045, 1.18, 2.222), (s * .86, 1.86, 2.185))
    for y in (-.62, 1.24):
        p.tube(arc((s * .95, y, 2.205), (0, 1, 0), UP, .045, 0, 180, 8), .013, 8)
    # smoke launchers
    base = Vector((s * 1.36, .1, 1.86))
    p.solid([base + Vector((s * a, b, c)) for a in (-.06, .055) for b in (-.24, .24) for c in (-.09, .09)], bevel=.01)
    for i in range(4):
        d = Vector((s * .8, -.75 + i * .28, .42)).normalized()
        p.lathe([(0, 0), (0, .036), (.05, .036), (.055, .046), (.21, .046), (.215, .05), (.235, .05), (.235, .039), (.15, .039), (.15, 0)], base + Vector((0, -.18 + i * .12, 0)), d, 16, "Dark")
p.lathe([(0, 0), (0, .12), (.03, .12), (.05, .1), (.055, 0)], (.05, -.35, 2.205), UP, 28)
p.bolts([(.05 + math.cos(a) * .105, -.35 + math.sin(a) * .105, 2.235) for a in np.arange(8) * math.tau / 8], UP, .009, .007)
# stowage behind the turret: a rolled tarpaulin, crates
p.lathe([(-.92, 0), (-.92, .07), (-.9, .1), *[(-.8 + i * .1, .1 + .008 * math.sin(i * 2.1)) for i in range(17)], (.9, .1), (.92, .07), (.92, 0)], (0, 2.46, 2.03), (1, 0, 0), 20, "Canvas")
for x in (-.55, 0, .55):
    p.lathe([(-.018, .1), (-.018, .115), (.018, .115), (.018, .1), (-.018, .1)], (x, 2.46, 2.03), (1, 0, 0), 20, "Dark")
for x0, x1 in ((-.95, -.42), (-.38, .12), (.17, .92)):
    p.solid(box(x0, x1, 2.36, 2.58, 1.68, 1.9), "Era" if x0 < 0 else "Paint", .012)
    p.solid(box(x0 - .006, x1 + .006, 2.354, 2.586, 1.86, 1.872), "Era" if x0 < 0 else "Paint", .003, 1)
p.done()

p = Part("Antennas", T, "Turret")
for x, h in ((.78, 1.25), (-.78, 1.0)):
    p.lathe([(0, 0), (0, .05), (.03, .05), (.045, .03), (.13, .024), (.14, .012), (h * .5, .008), (h, .004), (h, 0)], (x, 2.05, 2.15), UP, 10, "Dark")
p.lathe([(0, 0), (0, .035), (.03, .03), (.3, .012), (.3, .02), (.36, .02), (.37, 0)], (.02, 1.08, 2.215), UP, 12, "Dark")
p.done()

p = Part("Armor_TurretFront", T, "Turret")
cheek = [(.32, -2.05, 1.86), (.32, -1.95, 1.7), (.32, -1.35, 1.55), (.32, -1.1, 2.24), (.32, -1.3, 1.55), (1.42, -.75, 1.86), (1.32, -.7, 1.6), (1.2, -.5, 2.24),
         (1.25, -.4, 1.6), (1.3, -.4, 2.1), (.5, -.9, 2.24)]
pieces = cut(cheek, (.86, -1.4, 1.9), (1, .35, 0))
for body in pieces:
    p.solid(body, bevel=.018)
    p.solid(mirror(body), bevel=.018)
a, b, c, d = (Vector(v) for v in ((.32, -2.05, 1.86), (1.42, -.75, 1.86), (1.2, -.5, 2.24), (.32, -1.1, 2.24)))
face = lambda u, v: a.lerp(b, u).lerp(d.lerp(c, u), v)
for s in (1, -1):
    n = (b - a).cross(d - a).normalized()
    n = n if n.z > 0 else -n
    flip = lambda v: Vector((v.x * s, v.y, v.z))
    p.bolts([flip(face(u, v)) for u, v in ((.1, .14), (.1, .84), (.37, .14), (.37, .84), (.62, .14), (.62, .84), (.9, .14), (.88, .84))], flip(n), .02, .014)
    p.tube(arc(flip(face(.24, .9)), (s * .74, .5, 0), n * 1 if s > 0 else flip(n), .05, 0, 180, 8), .013, 8)
p.done()

p = Part("Armor_TurretSides", T, "Turret")
for s in (1, -1):
    for y0, y1 in ((-.42, .535), (.545, 1.5)):
        t0, t1 = (y0 + .42) / 1.92, (y1 + .42) / 1.92
        start = ((1.18, 1.58), (1.36, 1.66), (1.38, 1.95), (1.05, 2.24))
        end = ((1.18, 1.6), (1.34, 1.68), (1.34, 1.95), (1.03, 2.22))
        p.solid([(s * (a[0] + (b[0] - a[0]) * t), y, a[1] + (b[1] - a[1]) * t) for a, b in zip(start, end) for y, t in ((y0, t0), (y1, t1))], bevel=.014)
    p.handle((s * 1.24, .68, 2.075), (s * 1.235, 1.36, 2.07), (s * .04, 0, .04), .011)
    p.bolts([(s * 1.358, .62 + i * .16, z) for i in range(6) for z in (1.72, 1.91)], (s, 0, 0), .014)
p.done()

p = Part("Armor_TurretRear", T, "Turret")
p.solid([(x * s, y, z) for s in (1, -1) for x, y, z in ((1.12, 1.52, 1.68), (1.12, 2.3, 1.74), (1.05, 1.52, 2.18), (1.0, 2.3, 2.14))], bevel=.016)
p.solid(box(-.4, .4, 2.28, 2.325, 1.8, 2.08), bevel=.01)
p.bolts([(x, 2.325, z) for x in (-.36, -.12, .12, .36) for z in (1.83, 2.05)], (0, 1, 0), .013)
p.weld((-1.0, 1.54, 2.183), (1.0, 1.54, 2.183))
p.done()

# --- gun ------------------------------------------------------------------------------------
G, FWD = (0, -1.5, 1.95), (0, -1, 0)
p = Part("Gun", G, "Turret")
p.solid([(x * s, y, z) for s in (1, -1) for x, y, z in ((.29, -1.1, 1.62), (.29, -1.1, 2.2), (.27, -1.75, 1.66), (.27, -1.75, 2.17), (.2, -2.05, 1.76), (.2, -2.05, 2.1))], bevel=.022)
p.lathe([(0, 0), (0, .165), (.02, .175), (.05, .15), (.08, .168), (.11, .144), (.14, .158), (.17, .134), (.2, .145), (.23, .12), (.25, .122), (.25, 0)], (0, -2.03, 1.95), FWD, 32, "Canvas")
sleeve = [(0, 0), (0, .108)]
for a, b, r in ((0, .62, .108), (.64, 1.26, .106)):
    sleeve += [(a + .01, r), (b - .06, r), (b - .055, r + .009), (b - .015, r + .009), (b - .01, r), (b, r - .006), (b + .018, r - .006)]
sleeve += [(1.3, .1), (1.34, .135), (1.4, .152), (1.98, .152), (2.04, .135), (2.08, .1)]
for a, b, r in ((2.1, 2.82, .1), (2.84, 3.56, .097), (3.58, 4.1, .094)):
    sleeve += [(a, r), (b - .06, r), (b - .055, r + .008), (b - .015, r + .008), (b - .01, r), (b, r - .006), (b + .015, r - .006)]
sleeve += [(4.14, .086), (4.2, .086), (4.21, .098), (4.29, .098), (4.3, .092), (4.3, .062), (3.7, .06), (3.7, 0)]
p.lathe(sleeve, (0, -2.25, 1.95), FWD, 40, "Dark")
for k in range(10):  # vents of the bore evacuator
    a = k * math.tau / 10
    p.bolts([(math.cos(a) * .15, -3.72, 1.95 + math.sin(a) * .15)], (math.cos(a), 0, math.sin(a)), .012, .008, "Dark")
p.solid(box(-.035, .035, -6.5, -6.4, 2.03, 2.085), "Dark", .008)
p.solid(box(-.026, .026, -6.4, -6.396, 2.05, 2.077), "Glass", 0)
p.lathe([(0, 0), (0, .034), (.1, .034), (.11, .03), (.11, .014), (.03, .014), (.03, 0)], (-.14, -2.0, 2.0), FWD, 20, "Dark")
p.lathe([(0, 0), (0, .03), (.05, .03), (.05, .023), (.02, .023), (.02, 0)], (.13, -2.02, 2.03), FWD, 20, "Dark")
p.bolts([(s * x, y, 2.19 - (abs(y) - 1.1) * .045) for s in (1, -1) for x, y in ((.2, -1.3), (.2, -1.6))], UP, .018, .014)
p.done()
link("Muzzle", None, (0, -6.55, 1.95), "Gun")
link("CoaxMuzzle", None, (-.14, -2.12, 2.0), "Gun")
link("Periscope", None, (-.6, .3, 2.42), "Turret")
link("CameraTarget", None, (0, 0, 2.2), "Hull")

# --- add-on protection ----------------------------------------------------------------------
count = 0
slope = Vector((0, -.41, 1.55)).normalized()
for row in range(2):
    for col in range(6):
        y0, x0 = -3.2 + row * .58, -1.62 + col * .545
        count += 1
        p = Part(f"ERA_{count:02}")
        p.solid([(x, y, glacis(y) + h) for x in (x0, x0 + .51) for y in (y0, y0 + .53) for h in (.012, .085)], "Era", .012)
        p.solid([(x, y, glacis(y) + h) for x in (x0 + .05, x0 + .46) for y in (y0 + .06, y0 + .47) for h in (.08, .092)], "Era", .006, 1)
        p.bolts([(x, y, glacis(y) + .085) for x in (x0 + .025, x0 + .485) for y in (y0 + .03, y0 + .265, y0 + .5)], slope, .011, .009, "Era")
        for x in (x0 + .12, x0 + .39):
            p.solid([(x + dx, y, glacis(y) + h) for dx in (-.025, .025) for y in (y0 + .1, y0 + .43) for h in (-.005, .02)], "Dark", 0)
        p.done()
for s in (1, -1):
    for i in range(6):
        y0 = -2.55 + i * .62
        count += 1
        z0, z1 = .95, 1.34
        if i == 0:
            z1 = 1.18  # stays under the sloping front of the skirt
        p = Part(f"ERA_{count:02}")
        p.solid([(s * x, y, z) for x in (1.806, 1.87) for y in (y0 + .02, y0 + .58) for z in (z0, z1)], "Era", .012)
        p.solid([(s * x, y, z) for x in (1.865, 1.878) for y in (y0 + .07, y0 + .53) for z in (z0 + .05, z1 - .05)], "Era", .006, 1)
        p.bolts([(s * 1.87, y, z) for y in (y0 + .045, y0 + .3, y0 + .555) for z in (z0 + .025, z1 - .025)], (s, 0, 0), .011, .009, "Era")
        for y in (y0 + .12, y0 + .48):
            p.solid([(s * x, y + d, z) for x in (1.79, 1.81) for d in (-.025, .025) for z in (z0 + .03, z1 - .03)], "Dark", 0)
        p.done()

p = Part("Slat_Turret", T, "Turret")
bar = lambda *a: p.solid(box(*a), "Dark", .004, 1)
for i in range(6):
    z = 1.62 + i * .1
    bar(-1.4, 1.4, 2.62, 2.635, z, z + .035)
    for s in (1, -1):
        bar(*sorted((s * 1.4, s * 1.415)), 1.55, 2.635, z, z + .035)
for s in (1, -1):
    for y in (1.6, 2.1, 2.58):
        bar(*sorted((s * 1.385, s * 1.4)), y, y + .035, 1.6, 2.17)
    for z in (1.76, 2.06):
        p.tube([(s * 1.05, 1.75, z), (s * 1.39, 1.62, z)], .012, 8, "Dark")
        p.tube([(s * 1.05, 2.25, z), (s * 1.39, 2.12, z)], .012, 8, "Dark")
        p.tube([(s * .985, 2.26, z), (s * .985, 2.62, z)], .012, 8, "Dark")
for x in (-1.36, -.7, 0, .7, 1.33):
    bar(x, x + .035, 2.605, 2.62, 1.6, 2.17)
p.done()

for side, s in (("L", 1), ("R", -1)):
    c = Vector((s * 1.0, .9, 2.28))
    p = Part(f"APS_{side}", c, "Turret")
    p.solid(box(c.x - .17, c.x + .17, .62, 1.18, 2.2, 2.245), bevel=.008)
    p.solid(box(c.x - .13, c.x + .13, .66, 1.14, 2.24, 2.31), "Dark", .014)
    p.bolts([(c.x + dx, y, 2.245) for dx in (-.15, .15) for y in (.65, .9, 1.15)], UP, .011, .009)
    for y, ty in ((.72, -.55), (.84, -.18), (.96, .18), (1.08, .55)):
        d = Vector((s, ty, .32)).normalized()
        p.lathe([(-.1, 0), (-.1, .04), (.0, .044), (.14, .044), (.145, .05), (.17, .05), (.17, .04), (.06, .038), (.06, 0)], (c.x + s * .06, y, 2.36), d, 18, "Dark")
    p.solid([(c.x + s * dx, y, z) for dx, z in ((-.12, 2.3), (-.12, 2.43), (-.05, 2.43), (-.02, 2.3)) for y in (.78, 1.02)], bevel=.01)
    p.solid([(c.x + s * (dx + .002), y, z) for dx, z in ((-.046, 2.41), (-.026, 2.33), (-.05, 2.33), (-.06, 2.41)) for y in (.8, 1.0)], "Glass", 0)
    p.done()

# --- running gear ---------------------------------------------------------------------------
SPROCKET, IDLER, END_R, END_Z, PITCH = 3.12, -3.12, .25, .78, .145


def wheel(p, c, r, tire, s, n=28):
    for d in (-1, 1):  # two discs, the guide teeth run between them
        rim, dish = r - tire, .055
        m = c + Vector((d * .1125, 0, 0))
        p.lathe([(-.0775, rim), (-.0775, r - .012), (-.066, r), (.066, r), (.0775, r - .012), (.0775, rim), (-.0775, rim)], m, (1, 0, 0), n, "Rubber" if tire > .02 else "Dark")
        p.lathe([(-.07, 0), (-.07, rim - .03), (-.0775, rim), (.0775, rim), (.07, rim - .025), (.03, rim - .035), (.02, rim * .55), (.045, rim * .45), (.05, 0)]
                if d * s > 0 else [(-.0775, 0), (-.0775, rim), (.0775, rim), (.07, 0)], m, (1, 0, 0), n)
    hub = c + Vector((s * .155, 0, 0))
    p.lathe([(0, 0), (0, .1), (.045, .095), (.06, .05), (.07, .045), (.07, 0)], hub, (s, 0, 0), 20)
    p.bolts([hub + Vector((s * .012, math.cos(a) * .13, math.sin(a) * .13)) for a in np.arange(8) * math.tau / 8], (s, 0, 0), .014, .014)


def gear(p, c, x, teeth, root, tip, width):
    piece, sides = bmesh.new(), []
    for dx in (-width / 2, width / 2):
        ring = []
        for k in range(teeth):
            for f, r in ((-.32, root), (-.14, tip), (.14, tip), (.32, root)):
                a = (k + f) * math.tau / teeth
                ring.append(piece.verts.new((c.x + x + dx, c.y + math.cos(a) * r, c.z + math.sin(a) * r)))
        middle = piece.verts.new((c.x + x + dx, c.y, c.z))
        for i in range(len(ring)):
            piece.faces.new((ring[i], ring[(i + 1) % len(ring)], middle))
        sides.append(ring)
    for i in range(len(sides[0])):
        j = (i + 1) % len(sides[0])
        piece.faces.new((sides[0][i], sides[0][j], sides[1][j], sides[1][i]))
    bmesh.ops.recalc_face_normals(piece, faces=piece.faces)
    p.take(piece, "Steel")


samples = {}
for name, y, z in (("Wheel_L_01", -2.7, .35), ("Sprocket_L", SPROCKET, END_Z), ("Idler_L", IDLER, END_Z)):
    c = Vector((1.49, y, z))
    p = Part(name, c)
    if name.startswith("Sprocket"):
        p.lathe([(-.17, 0), (-.17, .17), (.16, .17), (.175, .15), (.175, .11), (.2, .1), (.21, .07), (.21, 0)], c, (1, 0, 0), 28)
        for x in (-.15, .15):
            gear(p, c, x, 11, .225, .272, .035)
        p.bolts([c + Vector((.172, math.cos(a) * .13, math.sin(a) * .13)) for a in np.arange(11) * math.tau / 11], (1, 0, 0), .012, .014)
    else:
        wheel(p, c, .35 if name.startswith("Wheel") else END_R - .002, .045 if name.startswith("Wheel") else .012, 1)
    samples[name] = p.done()

p = Part("TrackLink")
p.solid(box(-.2, .2, -.056, .056, .006, .034), "Steel", .007, 1)
for s in (1, -1):
    p.solid(box(*sorted((s * .02, s * .188)), -.045, .045, .03, .048), "Rubber", 0)
    p.solid(box(*sorted((s * .2, s * .24)), -.02, .095, .004, .036), "Steel", 0)
p.solid([(x, y, z) for z, w, d in ((.01, .03, .035), (-.075, .014, .012)) for x in (-w, w) for y in (-d, d)], "Steel", 0)
p.lathe([(-.2, 0), (-.2, .013), (.2, .013), (.2, 0)], (0, PITCH / 2, .02), (1, 0, 0), 6, "Steel")
samples["TrackLink"] = p.done()

# --- mapping of the surface -----------------------------------------------------------------


def unwrap(objects, margin):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.data.uv_layers.new(name="UVMap")
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=0, area_weight=0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method="FRACTION", margin=margin, shape_method="AABB")
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.select_all(action="DESELECT")


body = [o for o in tank.objects if o.type == "MESH" and o not in samples.values()]
unwrap(body, .0004)
unwrap(list(samples.values()), .002)

# --- copies of the running gear -------------------------------------------------------------


def copy(name, sample, pivot, mirrored):
    data = sample.data.copy()
    data.name = name
    if mirrored:  # half a turn, so the hub faces outwards on the other side too
        data.transform(Matrix.Rotation(math.pi, 4, "Z"))
    link(name, data, pivot, "Hull")


for side, s in (("L", 1), ("R", -1)):
    for i in range(7):
        if (side, i) != ("L", 0):
            copy(f"Wheel_{side}_{i + 1:02}", samples["Wheel_L_01"], (s * 1.49, -2.7 + i * .9, .35), s < 0)
copy("Sprocket_R", samples["Sprocket_L"], (-1.49, SPROCKET, END_Z), True)
copy("Idler_R", samples["Idler_L"], (-1.49, IDLER, END_Z), True)

circles = [(IDLER, END_Z, END_R), (SPROCKET, END_Z, END_R), (-2.7, .35, .35), (2.7, .35, .35)]
belt = []
for k in range(4000):  # taut belt around the outer wheels
    a = k * math.tau / 4000
    y, z, r = max(circles, key=lambda c: c[0] * math.cos(a) + c[1] * math.sin(a) + c[2])
    belt.append((y + math.cos(a) * r, z + math.sin(a) * r))
belt = np.array(belt + belt[:1])
walked = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(belt, axis=0), axis=1))])
links = round(walked[-1] / PITCH)
step = walked[-1] / links


def on_belt(distance):
    distance %= walked[-1]
    return Vector((0, np.interp(distance, walked, belt[:, 0]), np.interp(distance, walked, belt[:, 1])))


for side, s in (("L", 1), ("R", -1)):
    mesh = bmesh.new()
    for i in range(links):
        a, b = on_belt((i - .5) * step), on_belt((i + .5) * step)
        along = (b - a).normalized()
        out = Vector((1, 0, 0)).cross(along) * -1
        piece = samples["TrackLink"].data.copy()
        across = along.cross(out)
        piece.transform(Matrix.Translation((a + b) / 2 + Vector((s * 1.49, 0, 0))) @ Matrix((across, along, out)).transposed().to_4x4())
        mesh.from_mesh(piece)
        bpy.data.meshes.remove(piece)
    finish(f"Track_{side}", mesh, (0, 0, 0), "Hull")
sample = samples["TrackLink"]
data = sample.data
bpy.data.objects.remove(sample, do_unlink=True)
bpy.data.meshes.remove(data)

for o in tank.objects:  # flat faces stay flat next to rounded edges
    if o.type == "MESH":
        m = o.modifiers.new("Normals", "WEIGHTED_NORMAL")
        m.keep_sharp = True
bpy.context.view_layer.update()
print("links per side", links)
