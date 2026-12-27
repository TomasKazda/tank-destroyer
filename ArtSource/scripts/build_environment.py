"""Light game versions of the downloaded plants and rocks, and a ruined wall.
blender --background --python build_environment.py -- <folder with the Poly Haven files> <Assets/Art/Environment>"""
import bpy, bmesh, math, random, shutil, sys
import numpy as np
from mathutils import Matrix, Vector, noise

SRC, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
random.seed(11)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def material(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def load(asset):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=f"{SRC}/{asset}/{asset}.gltf")
    return sorted((o for o in set(bpy.data.objects) - before if o.type == "MESH"), key=lambda o: o.name)


def new_object(name, data):
    o = bpy.data.objects.new(name, data)
    scene.collection.objects.link(o)
    return o


def decimated(o, ratio):
    m = o.modifiers.new("d", "DECIMATE")
    m.ratio = ratio
    data = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    o.modifiers.remove(m)
    return data


def export(name, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/Models/{name}.fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", add_leaf_bones=False, bake_anim=False)
    print("OUT", name, {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objects})


def with_alpha(source, target, low, high):
    """The atlas has a black background; brightness gives the cut-out shape."""
    image = bpy.data.images.load(source)
    w, h = image.size
    px = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    alpha = np.clip((px[:, :, :3].max(2) - low) / (high - low), 0, 1)
    color, weight = px[:, :, :3] * (alpha[:, :, None] > .5), (alpha > .5).astype(np.float32)
    for _ in range(12):  # spread the leaf colour outwards, otherwise smaller mip levels get black rims
        c = sum(np.roll(color, s, a) for s in (1, -1) for a in (0, 1))
        n = sum(np.roll(weight, s, a) for s in (1, -1) for a in (0, 1))
        grow = (weight == 0) & (n > 0)
        color[grow], weight[grow] = c[grow] / n[grow][:, None], 1
    mean = color[weight > 0].mean(0)
    color[weight == 0] = mean
    result = bpy.data.images.new("alpha", w, h, alpha=True)
    result.alpha_mode = "CHANNEL_PACKED"
    result.pixels.foreach_set(np.dstack([color, alpha]).astype(np.float32).ravel())
    result.filepath_raw, result.file_format = f"{OUT}/Textures/{target}", "PNG"
    result.save()


# --- firs -----------------------------------------------------------------------------------
CARDS = [(195, 45, 440, 322), (668, 40, 960, 380), (313, 410, 660, 797), (650, 462, 980, 852)]  # twigs in the atlas, pixels from the top left


def twig_axes(o):
    """Start and tip of every twig stem; needles are separate pieces of ten vertices."""
    m = o.data
    n = len(m.vertices)
    e = np.empty(len(m.edges) * 2, np.int32)
    m.edges.foreach_get("vertices", e)
    e = e.reshape(-1, 2)
    co = np.empty(n * 3, np.float32)
    m.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    label = np.arange(n)
    while True:
        a = np.minimum(label[e[:, 0]], label[e[:, 1]])
        new = label.copy()
        np.minimum.at(new, e[:, 0], a)
        np.minimum.at(new, e[:, 1], a)
        new = new[new]
        if (new == label).all():
            break
        label = new
    twig_vertex = np.zeros(n, bool)
    for p in m.polygons:
        if p.material_index == 1:
            twig_vertex[p.vertices[0]] = True
    order = np.argsort(label, kind="stable")
    _, starts, counts = np.unique(label[order], return_index=True, return_counts=True)
    for s, c in zip(starts, counts):
        index = order[s:s + c]
        if c < 25 or c > 130 or not twig_vertex[index].any():
            continue
        p = co[index]
        axis = np.linalg.svd(p - p.mean(0), full_matrices=False)[2][0]
        t = (p - p.mean(0)) @ axis
        a, b = Vector(p[t.argmin()]), Vector(p[t.argmax()])
        yield (a, b) if a.xy.length < b.xy.length else (b, a)


def fir(o, name, wood_ratio, keep, grow):
    wood = o.data.copy()
    bm = bmesh.new()
    bm.from_mesh(wood)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == 1], context="FACES")
    bm.to_mesh(wood)
    bm.free()
    temp = new_object("temp", wood)
    trunk = decimated(temp, wood_ratio)
    bpy.data.objects.remove(temp)
    bm = bmesh.new()
    bm.from_mesh(trunk)
    for f in bm.faces:
        f.material_index = 0
        f.smooth = True
    uv = bm.loops.layers.uv.verify()
    normals = {}
    for i, (a, b) in enumerate(twigs[o.name]):
        if i % keep:
            continue
        along = b - a
        length = max(along.length * 1.35, .28) * grow
        along.normalize()
        x0, y0, x1, y1 = random.choice(CARDS)
        width = length * (x1 - x0) / (y1 - y0) / 2
        up = (Vector((0, 0, 1)) - along * along.z).normalized()
        up = Matrix.Rotation(random.uniform(-.7, .7), 3, along) @ up
        side = along.cross(up)
        a = a - along * length * .12
        rows = []
        for t, v in ((0, 1 - y1 / 1024), (1, 1 - y0 / 1024)):
            for s, u, drop in ((-1, x0, .28), (0, (x0 + x1) / 2, 0), (1, x1, .28)):
                rows.append((bm.verts.new(a + along * length * t + side * width * s - up * width * drop), (u / 1024, v)))
        out = Vector((a.x, a.y, 0)).normalized() if a.xy.length > .05 else Vector((0, 0, 1))
        for v, _ in rows:
            normals[v] = (out * .6 + Vector((0, 0, .8)) + up * .3).normalized()
        for q in ((0, 1, 4, 3), (1, 2, 5, 4)):
            f = bm.faces.new([rows[k][0] for k in q])
            f.material_index, f.smooth = 1, True
            for loop, k in zip(f.loops, q):
                loop[uv].uv = rows[k][1]
    bm.verts.index_update()
    custom = {v.index: n for v, n in normals.items()}
    data = bpy.data.meshes.new(name)
    bm.to_mesh(data)
    bm.free()
    data.materials.append(material("FirBark"))
    data.materials.append(material("FirTwigs"))
    base = [v.normal.copy() for v in data.vertices]
    data.normals_split_custom_set_from_vertices([custom.get(i, n) for i, n in enumerate(base)])
    return new_object(name, data)


firs = load("fir_sapling_medium")
twigs = {o.name: list(twig_axes(o)) for o in firs}
for o, letter in zip(firs, "ABC"):
    export(f"Fir_{letter}", [fir(o, f"Fir_{letter}_LOD0", .45, 1, 1.25), fir(o, f"Fir_{letter}_LOD1", .22, 3, 2.1), fir(o, f"Fir_{letter}_LOD2", .03, 13, 4.4)])
T = f"{SRC}/fir_sapling_medium/textures/fir_sapling_medium_"
with_alpha(T + "twigs_diff_1k.jpg", "FirTwigs_BaseColor.png", .035, .11)
shutil.copy(T + "twigs_nor_gl_1k.jpg", f"{OUT}/Textures/FirTwigs_Normal.jpg")
shutil.copy(T + "branches_diff_1k.jpg", f"{OUT}/Textures/FirBark_BaseColor.jpg")
shutil.copy(T + "branches_nor_gl_1k.jpg", f"{OUT}/Textures/FirBark_Normal.jpg")

# --- grass: patches of several clumps -------------------------------------------------------
grass = {o.name.replace("grass_medium_01_", "").replace("_LOD0", ""): o for o in load("grass_medium_01")}


def blades(bm):
    todo = set(bm.verts)
    while todo:
        stack, one = [todo.pop()], []
        while stack:
            v = stack.pop()
            one.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w in todo:
                    todo.remove(w)
                    stack.append(w)
        yield one


def thinned(source, name, target):
    """Fewer blades, each wider, so the tuft covers as much ground from afar."""
    bm = bmesh.new()
    bm.from_mesh(source)
    all_blades = sorted(blades(bm), key=lambda b: -max((v.co - w.co).length for v in (b[0], b[-1]) for w in b))
    total, kept = sum(len(f.verts) - 2 for f in bm.faces), 0
    drop = []
    for k, b in enumerate(all_blades):
        size = sum(len(f.verts) - 2 for f in {f for v in b for f in v.link_faces})
        if kept + size > target or k % 3 == 2:
            drop += b
            continue
        kept += size
        p = np.array([v.co for v in b])
        middle, axes = p.mean(0), np.linalg.svd(p - p.mean(0), full_matrices=False)[2]
        for v, q in zip(b, p):
            v.co += Vector(axes[1] * ((q - middle) @ axes[1]) * (min(6, (total / target) ** .6) - 1))
    bmesh.ops.delete(bm, geom=drop, context="VERTS")
    data = bpy.data.meshes.new(name)
    bm.to_mesh(data)
    bm.free()
    data.materials.append(material("Grass"))
    data.normals_split_custom_set_from_vertices([(v.co * .25 + Vector((0, 0, 1))).normalized() for v in data.vertices])  # lit like the ground below
    return new_object(name, data)


for k, kinds in enumerate((["mid_a", "mid_b", "small_a", "mid_c", "small_b", "mid_b"], ["tall_a", "tall_b", "mid_b", "tall_c", "small_a", "tall_a"],
                           ["mid_c", "tall_c", "small_b", "mid_a", "tall_b", "small_a"])):
    bm = bmesh.new()
    for i, kind in enumerate(kinds):
        piece = decimated(grass[kind], {"mid_a": .16, "mid_b": .24, "mid_c": .22, "small_a": .3, "small_b": .35}.get(kind, .7))
        a = i * math.tau / 6 + random.uniform(-.4, .4)
        r = random.uniform(.08, .42)
        piece.transform(Matrix.Translation((math.cos(a) * r, math.sin(a) * r, -.01)) @ Matrix.Rotation(random.uniform(0, 6), 4, "Z") @ Matrix.Scale(random.uniform(1.5, 2.2), 4))
        bm.from_mesh(piece)
    for f in bm.faces:
        f.material_index, f.smooth = 0, True
    data = bpy.data.meshes.new("patch")
    bm.to_mesh(data)
    bm.free()
    letter = "ABC"[k]
    export(f"Grass_{letter}", [thinned(data, f"Grass_{letter}_LOD{level}", target) for level, target in enumerate((800, 220, 56))])
T = f"{SRC}/grass_medium_01/textures/grass_medium_01_"
with_alpha(T + "diff_1k.jpg", "Grass_BaseColor.png", .02, .07)

# --- shrubs ---------------------------------------------------------------------------------
shrub = load("shrub_04")[0]
bm = bmesh.new()
bm.from_mesh(shrub.data)
bm.verts.ensure_lookup_table()
xs = np.array([v.co.x for v in bm.verts])
middles = np.linspace(xs.min(), xs.max(), 9)[1::2]
for _ in range(30):  # four bushes stand side by side
    nearest = np.abs(xs[:, None] - middles).argmin(1)
    middles = np.array([xs[nearest == i].mean() for i in range(4)])
cuts = [-9, *((middles[1:] + middles[:-1]) / 2), 9]
bm.free()
for k, (a, b) in enumerate(list(zip(cuts, cuts[1:]))[1:]):
    bm = bmesh.new()
    bm.from_mesh(shrub.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not a < v.co.x < b], context="VERTS")
    middle = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
    bmesh.ops.transform(bm, matrix=Matrix.Scale(6, 4) @ Matrix.Translation((-middle.x, -middle.y, 0)), verts=bm.verts)
    data = bpy.data.meshes.new(f"Shrub_{'ABC'[k]}")
    bm.to_mesh(data)
    bm.free()
    temp = new_object("temp", data)
    light = decimated(temp, .45)
    bpy.data.objects.remove(temp)
    light.materials.clear()
    light.materials.append(material("Shrub"))
    o = new_object(f"Shrub_{'ABC'[k]}", light)
    export(o.name, [o])
T = f"{SRC}/shrub_04/textures/shrub_04_"
with_alpha(T + "diff_1k.jpg", "Shrub_BaseColor.png", .03, .1)
shutil.copy(T + "nor_gl_1k.jpg", f"{OUT}/Textures/Shrub_Normal.jpg")

# --- rocks and the fallen trunk -------------------------------------------------------------
for asset, name, target in (("rock_moss_set_01", "Rock", 2600), ("dead_tree_trunk_02", "Trunk", 5000)):
    for k, o in enumerate(load(asset)[:4]):
        size = sum(len(p.vertices) - 2 for p in o.data.polygons)
        data = decimated(o, min(1, target / size))
        data.materials.clear()
        data.materials.append(material(name))
        low = min(v.co.z for v in data.vertices)
        data.transform(Matrix.Translation((0, 0, -low)))
        r = new_object(f"{name}_{'ABCD'[k]}", data)
        export(r.name, [r])
    T = f"{SRC}/{asset}/textures/{asset}_"
    shutil.copy(T + "diff_1k.jpg", f"{OUT}/Textures/{name}_BaseColor.jpg")
    shutil.copy(T + "nor_gl_1k.jpg", f"{OUT}/Textures/{name}_Normal.jpg")

# --- ruined house corner: brick columns with a broken top, flaking plaster, rubble -------------
ROW, HALF = .0769, .125
bm = bmesh.new()
uv = bm.loops.layers.uv.verify()


def block(low, high, mat, turn=None):
    c = [(low[i] + high[i]) / 2 for i in range(3)]
    made = bmesh.ops.create_cube(bm, size=1)["verts"]
    m = Matrix.Translation(c) @ (turn or Matrix.Identity(4)) @ Matrix.Diagonal([high[i] - low[i] for i in range(3)] + [1])
    bmesh.ops.transform(bm, matrix=m, verts=made)
    shift = Vector((random.random(), random.randrange(13) * ROW)) if turn else Vector((0, 0))
    for f in {f for v in made for f in v.link_faces}:
        f.normal_update()
        f.material_index = mat
        n = max(range(3), key=lambda i: abs(f.normal[i]))
        for loop in f.loops:
            p = loop.vert.co if not turn else m.inverted() @ loop.vert.co * .25
            loop[uv].uv = Vector((p[1 if n == 0 else 0], p[1 if n == 2 else 2])) + shift
        if mat == 1:
            for loop in f.loops:
                loop[uv].uv *= .5


def wall(along_x, length, start_height, end_height, openings):
    def place(a0, a1, b0, b1, z0, z1, mat):
        block(*(((a0, b0, z0), (a1, b1, z1)) if along_x else ((b0, a0, z0), (b1, a1, z1))), mat)
    seed = 3.1 if along_x else 9.7
    count = int(length / HALF)
    tops = []
    for i in range(count):
        t = i / count
        h = start_height + (end_height - start_height) * t + noise.noise((i * .16, seed, 0)) * .9 + noise.noise((i * .7, seed, 4)) * .3
        tops.append(max(2, round(h / ROW)) * ROW)
    for i, top in enumerate(tops):
        a = i * HALF
        hole = next((o for o in openings if o[0] <= a < o[1]), None)
        spans = [(0, top)] if not hole else [(0, min(hole[2], top))] + ([(hole[3], top)] if top > hole[3] + .15 else [])
        for z0, z1 in spans:
            if z1 > z0:
                place(a, a + HALF, 0, .38, z0, z1, 0)
        for side, (b0, b1) in enumerate(((-.018, 0), (.38, .398))):
            for part in range(4):  # narrow strips give the plaster a ragged edge
                left = a + part * HALF / 4
                covered = lambda h: (noise.noise((left * 1.1, h * 1.3, seed + side * 5)) + noise.noise((left * 5, h * 5, seed)) * .35 + noise.noise((left * 17, h * 17, seed)) * .14
                                     - .25 * max(0, h - top + .8) > .06 and not (hole and hole[2] - .02 < h < hole[3]))
                z = 0
                while z < top - .12:
                    run = z
                    while run < top - .12 and covered(run):
                        run += .025
                    if run > z:
                        place(left, left + HALF / 4, b0, b1, z, min(run, top - .05), 1)
                    z = run + .025


wall(True, 7.5, 3.4, 1.0, [(2.5, 3.6, .95, 2.35)])
wall(False, 5.0, 3.3, .5, [(2.0, 3.0, 0, 2.1)])
for _ in range(230):
    side = random.random() < .5
    d, off = random.uniform(0, 7.5 if side else 5), random.gauss(.2, .75)
    x, y = (d, off) if side else (off, d)
    z = max(0, .22 - abs(off - .2) * .16) * random.random()
    s = random.choice((1, 1, .6))
    turn = Matrix.Rotation(random.uniform(0, 6.3), 4, "Z") @ Matrix.Rotation(random.gauss(0, .35), 4, "X") @ Matrix.Rotation(random.gauss(0, .3), 4, "Y")
    block((x - .125 * s, y - .06, z), (x + .125 * s, y + .06, z + .07), 0, turn)
data = bpy.data.meshes.new("Ruin")
bm.to_mesh(data)
bm.free()
data.materials.append(material("Brick"))
data.materials.append(material("Plaster"))
export("Ruin", [new_object("Ruin", data)])

# --- ground and wall surfaces: colour with smoothness in alpha, normals, occlusion in the mask ----


def surface(asset, name, height_from_color=True):
    images = {}
    for kind in ("Diffuse", "arm"):
        image = bpy.data.images.load(f"{SRC}/{asset}/{kind}.jpg")
        px = np.empty(image.size[0] * image.size[1] * 4, np.float32)
        image.pixels.foreach_get(px)
        images[kind] = px.reshape(-1, 4)
    size = image.size[0]
    luma = images["Diffuse"][:, :3].mean(1)
    lo, hi = np.percentile(luma, (2, 98))
    height = np.clip((luma - lo) / (hi - lo), 0, 1)
    mask = np.stack([images["arm"][:, 2], images["arm"][:, 0], height, 1 - images["arm"][:, 1]], 1)  # metallic, occlusion, height, smoothness
    result = bpy.data.images.new(name, size, size, alpha=True)
    result.alpha_mode = "CHANNEL_PACKED"
    result.colorspace_settings.name = "Non-Color"
    result.pixels.foreach_set(mask.astype(np.float32).ravel())
    result.filepath_raw, result.file_format = f"{OUT}/Textures/{name}_Mask.png", "PNG"
    result.save()
    shutil.copy(f"{SRC}/{asset}/Diffuse.jpg", f"{OUT}/Textures/{name}_BaseColor.jpg")
    shutil.copy(f"{SRC}/{asset}/nor_gl.jpg", f"{OUT}/Textures/{name}_Normal.jpg")


for asset, name in (("sparse_grass", "Meadow"), ("forrest_ground_01", "ForestFloor"), ("brown_mud_03", "Mud"), ("rocky_trail", "Track"), ("rock_face_03", "Cliff"),
                    ("red_brick_03", "Brick"), ("painted_plaster_wall", "Plaster")):
    surface(asset, name)
shutil.copy(f"{SRC}/kloppenheim_06_puresky/sky.exr", f"{OUT}/Textures/Sky.exr")
print("OUT done")
