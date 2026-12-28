"""Houses, bridge and earth-filled barriers in the exact size of the boxes the rules use. Metres, 1 UV = the size of the texture.
blender --background --factory-startup --python build_buildings.py -- <Assets/Art/Environment>"""
import bpy, bmesh, math, random, sys
from mathutils import Matrix, Vector, noise
OUT = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
TILE = {"Concrete": 3.2, "Brick": 1.0, "RoofTiles": 2.6, "Planks": 2.4, "Iron": 2.0, "Hessian": .8, "DryMud": 2.4, "Glass": 1, "Track": 3, "Steel": 1}


class Maker:
    def __init__(self):
        self.bm, self.names = bmesh.new(), []
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def slot(self, name):
        if name not in self.names:
            self.names.append(name)
        return self.names.index(name)

    def face(self, points, material, along=None, smooth=False, shift=(0, 0)):
        """along: direction of the texture's vertical axis"""
        verts = [self.bm.verts.new(p) for p in points]
        f = self.bm.faces.new(verts)
        f.material_index, f.smooth = self.slot(material), smooth
        f.normal_update()
        n = f.normal
        up = Vector(along) if along else (Vector((0, 0, 1)) if abs(n.z) < .8 else Vector((0, 1, 0)))
        up = (up - n * up.dot(n)).normalized()
        side = up.cross(n)
        for loop in f.loops:
            p = loop.vert.co
            loop[self.uv].uv = (p.dot(side) / TILE[material] + shift[0], p.dot(up) / TILE[material] + shift[1])
        return f

    def box(self, low, high, material, turn=None, along=None):
        c = (Vector(low) + Vector(high)) / 2
        h = (Vector(high) - Vector(low)) / 2
        m = Matrix.Translation(c) @ (turn or Matrix.Identity(4))
        p = lambda x, y, z: m @ Vector((x * h.x, y * h.y, z * h.z))
        shift = (random.random(), random.random())
        for q in (((-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)), ((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)), ((-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)),
                  ((1, 1, -1), (-1, 1, -1), (-1, 1, 1), (1, 1, 1)), ((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)), ((-1, 1, -1), (-1, -1, -1), (-1, -1, 1), (-1, 1, 1))):
            self.face([p(*v) for v in q], material, along=along, shift=shift)

    def save(self, name):
        data = bpy.data.meshes.new(name)
        self.bm.to_mesh(data)
        self.bm.free()
        for n in self.names:
            data.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
        o = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(o)
        for other in bpy.data.objects:
            other.select_set(other is o)
        bpy.ops.export_scene.fbx(filepath=f"{OUT}/Models/{name}.fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", add_leaf_bones=False, bake_anim=False)
        xs = [v.co for v in data.vertices]
        print("OUT", name, sum(len(p.vertices) - 2 for p in data.polygons), self.names, [round(min(v[i] for v in xs), 2) for i in range(3)], [round(max(v[i] for v in xs), 2) for i in range(3)])


W, D, THICK = 5.65, 6.65, .35  # half width and depth of the walls, the roof reaches the edge of the box 6 x 7


def wall(m, a, b, top, openings, material, broken=None, base=-1.5):
    """From a to b seen from outside left to right. Openings: from, to, bottom, top, kind."""
    a, b = Vector(a), Vector(b)
    way = (b - a).normalized()
    out = Vector((way.y, -way.x, 0))
    length = (b - a).length
    at = lambda u, z, deep=0: a + way * u - out * deep + Vector((0, 0, z))
    step = .25
    us, zs = {0, length}, {base, 0, .55, top}
    for o in openings:
        us |= {o[0], o[1]}
        zs |= {o[2], o[3]}
    if broken:
        us |= {i * step for i in range(int(length / step) + 1)}
        zs |= {i * step for i in range(int(top / step) + 1)}
    us, zs = sorted(us), sorted(z for z in zs if z <= top)
    hole = lambda u, z: any(o[0] < u < o[1] and o[2] < z < o[3] for o in openings)
    gone = lambda u, z: broken is not None and z > .3 and broken(u, z)
    solid = {}
    for i, (u0, u1) in enumerate(zip(us, us[1:])):
        for k, (z0, z1) in enumerate(zip(zs, zs[1:])):
            u, z = (u0 + u1) / 2, (z0 + z1) / 2
            solid[i, k] = not hole(u, z) and not gone(u, z)
    for (i, k), there in solid.items():
        if not there:
            continue
        u0, u1, z0, z1 = us[i], us[i + 1], zs[k], zs[k + 1]
        near = broken and any(gone((u0 + u1) / 2 + du, (z0 + z1) / 2 + dz) for du in (-.3, 0, .3) for dz in (-.3, 0, .3))
        kind = "Brick" if near or z1 <= .56 and material != "Planks" else material
        m.face([at(u0, z0), at(u1, z0), at(u1, z1), at(u0, z1)], kind)
        if broken:
            m.face([at(u1, z0, THICK), at(u0, z0, THICK), at(u0, z1, THICK), at(u1, z1, THICK)], "Concrete")
        for di, dk, edge in ((-1, 0, ((u0, z0), (u0, z1))), (1, 0, ((u1, z1), (u1, z0))), (0, -1, ((u1, z0), (u0, z0))), (0, 1, ((u0, z1), (u1, z1)))):
            if solid.get((i + di, k + dk), True):
                continue
            inside = hole(sum(us[i + di:i + di + 2]) / 2, sum(zs[k + dk:k + dk + 2]) / 2)
            p, q = edge
            deep = .2 if inside and not broken else THICK
            side = [at(*p, 0), at(*q, 0), at(*q, deep), at(*p, deep)]
            for order in (side, side[::-1]):  # seen from both sides
                m.face(order, material if inside else "Brick")
    for u0, u1, z0, z1, kind in openings:
        if broken and gone((u0 + u1) / 2, (z0 + z1) / 2):
            continue
        frame = lambda x0, x1, y0, y1, d0, d1, mat="Planks": m.box(*bounds([at(x, y, d) for x in (x0, x1) for y in (y0, y1) for d in (d0, d1)]), mat, along=(0, 0, 1) if y1 - y0 > x1 - x0 else tuple(way))
        if kind == "door":
            m.face([at(u0, z0, .14), at(u1, z0, .14), at(u1, z1, .14), at(u0, z1, .14)], "Planks", along=tuple(way))
            frame(u0, u1, z1 - .09, z1, .04, .16)
        elif kind == "gate":
            m.face([at(u0, z0, .1), at(u1, z0, .1), at(u1, z1, .1), at(u0, z1, .1)], "Planks", along=tuple(way))
            for x in (u0 + .06, (u0 + u1) / 2, u1 - .06):
                frame(x - .06, x + .06, z0, z1, .03, .1)
            for y in (z0 + .5, z1 - .4):
                frame(u0, u1, y - .07, y + .07, .02, .1)
        else:
            shut = kind == "shut"
            m.face([at(u0, z0, .18), at(u1, z0, .18), at(u1, z1, .18), at(u0, z1, .18)], "Planks" if shut else "Glass", along=tuple(way) if shut else None)
            if not shut:
                for x in (u0 + .04, (u0 + u1) / 2, u1 - .04):
                    frame(x - .035, x + .035, z0, z1, .12, .18)
                for y in (z0 + .04, z0 + (z1 - z0) * .66, z1 - .04):
                    frame(u0, u1, y - .035, y + .035, .12, .18)
                for x in (u0 - .5, u1 + .04):  # open shutters
                    frame(x, x + .46, z0, z1, -.05, 0)
            frame(u0 - .08, u1 + .08, z0 - .09, z0, -.09, .18, "Concrete")


def bounds(points):
    return [min(p[i] for p in points) for i in range(3)], [max(p[i] for p in points) for i in range(3)]


def roof(m, eaves, ridge, material, broken=None):
    """Two slopes along y; broken(x, y) says where the tiles are missing."""
    x1, y1, thick = 5.97, 6.97, .16
    pitch = math.atan2(ridge - eaves, x1)
    drop = Vector((math.cos(pitch), 0, -math.sin(pitch)))
    n = 14 if broken else 1
    long = x1 / math.cos(pitch)
    for s in (-1, 1):
        at = lambda d, y, h=0: Vector((s * (drop.x * d + math.sin(pitch) * h), y, ridge + drop.z * d + math.cos(pitch) * h))
        rows, columns = (n, 16) if broken else (1, 1)
        for i in range(rows):
            for k in range(columns):
                d0, d1, y0, y1_ = long * i / rows, long * (i + 1) / rows, -y1 + 2 * y1 * k / columns, -y1 + 2 * y1 * (k + 1) / columns
                if broken and broken(s * (d0 + d1) / 2, (y0 + y1_) / 2):
                    continue
                q = [at(d0, y0), at(d1, y0), at(d1, y1_), at(d0, y1_)]
                m.face(q if s > 0 else q[::-1], material, along=tuple(at(0, 0) - at(1, 0)))
                q = [at(d0, y0, -thick), at(d1, y0, -thick), at(d1, y1_, -thick), at(d0, y1_, -thick)]
                m.face(q[::-1] if s > 0 else q, "Planks")
        q = [at(long, -y1), at(long, -y1, -thick), at(long, y1, -thick), at(long, y1)]
        m.face(q if s > 0 else q[::-1], "Planks", along=(0, 0, 1))
        for y in (-y1, y1):
            q = [at(0, y), at(0, y, -thick), at(long, y, -thick), at(long, y)]
            m.face(q if (s > 0) == (y < 0) else q[::-1], "Planks", along=tuple(at(0, 0) - at(1, 0)))
        if broken:
            for k in range(14):  # rafters and battens under the tiles
                y = -6.4 + k * 12.8 / 13
                p = [at(d, y + w, h) for d in (.1, long - .2) for w in (-.05, .05) for h in (-.3, -.17)]
                a, b = at(.1, y, -.24), at(long - .2, y, -.24)
                m.box((-(b - a).length / 2, -.05, -.07), ((b - a).length / 2, .05, .07), "Planks") if False else beam(m, a, b, .1, .14)
            for i in range(12):
                a, b = at(.3 + i * (long - .5) / 11, -6.4, -.15), at(.3 + i * (long - .5) / 11, 6.4, -.15)
                beam(m, a, b, .05, .04)
    if material == "RoofTiles":
        y = -6.95
        while y < 6.9:  # ridge tiles
            if not (broken and broken(0, y)):
                ring = [Vector((math.cos(a) * .17, 0, math.sin(a) * .13 - .02)) for a in (0, math.pi / 4, math.pi / 2, math.pi * .75, math.pi)]
                for p, q in zip(ring, ring[1:]):
                    m.face([p + Vector((0, y, ridge)), p + Vector((0, y + .44, ridge + .015)), q + Vector((0, y + .44, ridge + .015)), q + Vector((0, y, ridge))], "RoofTiles")
            y += .42


def beam(m, a, b, wide, high):
    way = (b - a).normalized()
    side = way.cross(Vector((0, 0, 1))).normalized()
    up = side.cross(way)
    p = lambda t, x, z: (a if t == 0 else b) + side * wide / 2 * x + up * high / 2 * z
    for q in (((0, -1, -1), (1, -1, -1), (1, -1, 1), (0, -1, 1)), ((1, 1, -1), (0, 1, -1), (0, 1, 1), (1, 1, 1)), ((0, -1, 1), (1, -1, 1), (1, 1, 1), (0, 1, 1)), ((0, 1, -1), (1, 1, -1), (1, -1, -1), (0, -1, -1))):
        m.face([p(*v) for v in q][::-1], "Planks", along=tuple(side))


def house(name, ridge, kind, broken=False):
    random.seed(name)
    seed = random.uniform(0, 90)
    m = Maker()
    eaves = ridge - 1.72
    top = eaves - .06  # under the roof at the outer face of the wall
    body = "Planks" if kind == "barn" else "Concrete"
    windows = lambda places, floors: [(u, u + 1.05, z + .95, z + 2.15, random.choice(("open", "open", "shut"))) for z in floors for u in places if z + 2.2 < top]
    floors = (0, 2.35) if top > 4.6 else (0,)
    w, d = 2 * W, 2 * D
    if kind == "barn":
        sides = [[(4.2, 7.4, 0, min(2.6, top - .2), "gate")], [(2, 3, 1.3, 2.0, "shut"), (9, 10, 1.3, 2.0, "shut")], [(4.4, 5.5, 0, 2.1, "door")], [(5.6, 8.4, 0, min(2.6, top - .2), "gate")]]
    else:
        sides = [[(5.2, 6.25, 0, 2.15, "door")] + [o for o in windows((1.6, 8.6), floors)] + ([(5.2, 6.25, 3.3, 4.5, "open")] if len(floors) > 1 else []), windows((1.8, 5.2, 8.6, 11.2), floors),
                 windows((2.2, 8.0), floors), windows((2.6, 6.6, 10.2), floors)]
        sides = [[o for o in s if o[3] < top - .08] for s in sides]
    corners = [(-W, -D, 0), (W, -D, 0), (W, D, 0), (-W, D, 0)]
    hit = None
    if broken:
        centre = Vector((W, D * .4, top * .75))

        def hit(p):
            away = (p - centre).length
            return away + noise.noise(p * .9 + Vector((seed, 0, 0))) * 1.6 + noise.noise(p * 3.1) * .5 < 2.7
    for i, openings in enumerate(sides):
        a, b = Vector(corners[i]), Vector(corners[(i + 1) % 4])
        way = (b - a).normalized()
        wall(m, a, b, top, openings, body, (lambda u, z, a=a, way=way: hit(a + way * u + Vector((0, 0, z)))) if broken else None)
    for y, turn in ((-D, 1), (D, -1)):  # gables
        q = [Vector((-W, y, top)), Vector((W, y, top)), Vector((0, y, ridge - .1))]
        m.face(q if turn > 0 else [q[1], q[0], q[2]], "Planks" if kind != "tall" else body)
    if broken:
        # a room of its own behind the hole: a shell that comes in ends here, where the rules stop it
        i, d = W - .6, D - .6
        for a, b in (((-i, -d), (i, -d)), ((i, -d), (i, d)), ((i, d), (-i, d)), ((-i, d), (-i, -d))):
            m.face([(*a, 0), (*b, 0), (*b, eaves - .02), (*a, eaves - .02)], "Concrete")
        for s in (-1, 1):
            q = [(0, -d, ridge - .5), (0, d, ridge - .5), (s * i, d, eaves - .28 + .72 * .1), (s * i, -d, eaves - .28 + .72 * .1)]
            m.face(q if s < 0 else q[::-1], "Planks", along=(0, 1, 0))
        roof(m, eaves, ridge, "RoofTiles" if kind != "barn" else "Iron", lambda x, y: Vector((x - 4.2, y - 2.6, 0)).length + noise.noise(Vector((x * .5 + seed, y * .5, 0))) * 2.2 + noise.noise(Vector((x * 1.9, y * 1.9, seed))) * .8 < 3.3)
        for _ in range(150):  # rubble inside and at the foot of the wall
            a, r = random.uniform(0, 6.3), abs(random.gauss(0, 1.5))
            x, y = min(5.85, W - .4 + r * math.cos(a) * .8), max(-6.7, min(6.7, D * .4 + r * math.sin(a) * 1.3))
            s = random.choice((1, 1, 1.6, .6))
            z = max(0, .5 - r * .25) * random.random()
            m.box((x - .13 * s, y - .06 * s, z), (x + .13 * s, y + .06 * s, z + .08 * s), "Brick", Matrix.Rotation(random.uniform(0, 6.3), 4, "Z") @ Matrix.Rotation(random.gauss(0, .5), 4, "X"))
        for _ in range(5):
            a = Vector((random.uniform(2.5, 5), D * .4 + random.uniform(-2, 2), random.uniform(.1, .5)))
            beam(m, a, a + Vector((random.uniform(-1.4, .5), random.uniform(-1.8, 1.8), random.uniform(.2, 1.6))), .1, .14)
    else:
        roof(m, eaves, ridge, "RoofTiles" if kind != "barn" else "Iron")
    if kind != "barn":  # chimney, no higher than the rules allow
        m.box((-1.5, -2.6, eaves + .8), (-.85, -1.95, ridge + .1), "Brick")
        m.box((-1.58, -2.68, ridge + .02), (-.77, -1.87, ridge + .13), "Concrete")
    m.save(name)


house("House_5", 4.4, "barn")
house("House_6", 5.4, "low")
house("House_7", 6.4, "tall")
house("House_5_Hit", 4.4, "low", True)
house("House_6_Hit", 5.4, "low", True)
house("House_7_Hit", 6.4, "tall", True)

# --- bridge: 16 x 52 m, its middle at the height of the road ------------------------------------------
m = Maker()
for i in range(26):  # deck in slabs, the joints show
    y = -26 + i * 2
    m.box((-8, y + .02, -.37), (8, y + 1.98, .03), "Concrete")
m.face([(-3.4, -26, .045), (3.4, -26, .045), (3.4, 26, .045), (-3.4, 26, .045)], "Track", along=(0, 1, 0))
for s in (-1, 1):
    m.box((s * 7.5 - .45, -26, .03), (s * 7.5 + .45, 26, .16), "Concrete")
    for i in range(20):
        y = -26 + i * 2.6
        m.box((s * 8.1 - .15, y, -.15), (s * 8.1 + .15, y + .5, .95), "Concrete")
        m.box((s * 8.1 - .09, y + .5, -.15), (s * 8.1 + .09, y + 2.6, .8), "Concrete")
        m.box((s * 8.1 - .15, y + .5, .72), (s * 8.1 + .15, y + 2.6, .9), "Concrete")
    m.box((s * 8.1 - .22, -26, -.5), (s * 8.1 + .22, 26, -.15), "Concrete")
for x in (-6, -3, 0, 3, 6):  # girders
    m.box((x - .12, -25, -1.25), (x + .12, 25, -.37), "Steel")
    m.box((x - .32, -25, -1.31), (x + .32, 25, -1.25), "Steel")
for y in (-8.5, 8.5):
    m.box((-7.6, y - .7, -1.95), (7.6, y + .7, -1.31), "Concrete")
    for x in (-5.4, 0, 5.4):
        ring = [Vector((math.cos(a) * .75, math.sin(a) * .75, 0)) for a in [i * math.tau / 20 for i in range(20)]]
        for p, q in zip(ring, ring[1:] + ring[:1]):
            c = Vector((x, y, 0))
            m.face([c + p + Vector((0, 0, -10)), c + q + Vector((0, 0, -10)), c + q + Vector((0, 0, -1.95)), c + p + Vector((0, 0, -1.95))], "Concrete")
for s in (-1, 1):
    m.box((-8.3, min(s * 21.5, s * 25.9), -6), (8.3, max(s * 21.5, s * 25.9), -1.31), "Concrete")
    m.box((-8.3, min(s * 25.2, s * 25.9), -1.31), (8.3, max(s * 25.2, s * 25.9), -.37), "Concrete")
m.save("Bridge")

# --- barrier of baskets filled with earth: 26 x 3 m, 3.2 m high, middle in the origin ---------------------------
random.seed(3)
m = Maker()
n, long, deep, low, high = 20, 1.3, 1.5, -1.6, 1.52
for row in range(2):
    s = -1 if row == 0 else 1
    for i in range(n):
        x0, seed = -13 + i * long, random.uniform(0, 99)
        size = high - random.uniform(0, .1)

        def cloth(corner, way, up, wide, tall, out):
            nu, nv = 4, 6
            grid = [[None] * (nv + 1) for _ in range(nu + 1)]
            for a in range(nu + 1):
                for b in range(nv + 1):
                    u, v = a / nu, b / nv
                    swell = .07 * math.sin(math.pi * u) * (.5 + .5 * abs(math.sin(math.pi * v * 3))) + .02 * noise.noise(Vector((u * 4 + seed, v * 6, 0)))
                    grid[a][b] = corner + way * wide * u + up * tall * v + out * (swell - .08)
            for a in range(nu):
                for b in range(nv):
                    m.face([grid[a][b], grid[a + 1][b], grid[a + 1][b + 1], grid[a][b + 1]], "Hessian", smooth=True)
        z = Vector((0, 0, 1))
        if s < 0:
            cloth(Vector((x0, -1.5, low)), Vector((1, 0, 0)), z, long, size - low, Vector((0, -1, 0)))
        else:
            cloth(Vector((x0 + long, 1.5, low)), Vector((-1, 0, 0)), z, long, size - low, Vector((0, 1, 0)))
        if i == 0:
            cloth(Vector((-13, 0 if s < 0 else 1.5, low)), Vector((0, -1, 0)), z, 1.5, size - low, Vector((-1, 0, 0)))
        if i == n - 1:
            cloth(Vector((13, -1.5 if s < 0 else 0, low)), Vector((0, 1, 0)), z, 1.5, size - low, Vector((1, 0, 0)))
        y = s * 1.49
        for h in (.0, .27, .53, .8, 1):  # wire
            zz = low + (size - low) * h
            m.box((x0, y - .008, zz - .008), (x0 + long, y + .008, zz + .008), "Steel")
        for x in (x0, x0 + long / 3, x0 + long * 2 / 3):
            m.box((x - .008, y - .008, low), (x + .008, y + .008, size), "Steel")
        cells = 3  # earth on top
        for a in range(cells):
            for b in range(cells):
                def top(a, b):
                    x, yy = x0 + long * a / cells, (min(0, s * 1.42) + 1.42 * b / cells)
                    edge = 0 if a in (0, cells) or b in (0, cells) else 1
                    return Vector((x, yy, size - .16 + edge * .12 + .05 * noise.noise(Vector((x * 2, yy * 2, 5)))))
                m.face([top(a, b), top(a + 1, b), top(a + 1, b + 1), top(a, b + 1)], "DryMud", smooth=True)
m.save("Barrier")

# --- dug-in launcher: earth bank with a ring of sandbags, 4.8 x 4.8 m -------------------------------------------
random.seed(8)
m = Maker()


def bag(at, turn, long=.62):
    n, k = 10, 6
    turn = Matrix.Rotation(turn + random.uniform(-.07, .07), 3, "Z") @ Matrix.Rotation(random.uniform(-.05, .05), 3, "Y")
    grid = []
    for i in range(n + 1):
        t = i / n * 2 - 1
        full = (1 - abs(t) ** 3.2) ** .5
        ring = []
        for j in range(k):
            a = math.tau * j / k
            p = Vector((t * long / 2, math.cos(a) * .165 * (.55 + .45 * full), math.sin(a) * .1 * (.35 + .65 * full)))
            ring.append(Vector(at) + turn @ (p + Vector((0, 0, .008 * noise.noise(p * 9 + Vector(at))))))
        grid.append(ring)
    for a, b in zip(grid, grid[1:]):
        for j in range(k):
            m.face([a[j], b[j], b[(j + 1) % k], a[(j + 1) % k]][::-1], "Hessian", smooth=True)


for row in range(5):
    for side in range(4):
        t = Matrix.Rotation(side * math.pi / 2, 3, "Z")
        for i in range(8):
            x = -2.05 + i * .58 + (.29 if row % 2 else 0)
            for y in ((-2.28, -1.96) if row < 4 else (-2.12,)):
                bag(t @ Vector((x, y, .09 + row * .175)), side * math.pi / 2)
n = 14
top = lambda i, j: Vector((-1.85 + 3.7 * i / n, -1.85 + 3.7 * j / n, (.93 + .06 * noise.noise(Vector((i * .5, j * .5, 2)))) if 0 < i < n and 0 < j < n else .8))
for i in range(n):
    for j in range(n):
        m.face([top(i, j), top(i + 1, j), top(i + 1, j + 1), top(i, j + 1)], "DryMud", smooth=True)
for i in range(5):  # boards under the tripod
    m.box((-.62 + i * .25, -.6, .97), (-.4 + i * .25, .6, 1.0), "Planks", along=(1, 0, 0))
m.save("Site")
print("OUT done")
