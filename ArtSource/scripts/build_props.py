"""Game versions of the stage 7 models: broadleaf tree, fern, electricity pole, barrel, crate.
blender --background --factory-startup --python build_props.py -- <polyhaven folder> <Assets/Art/Environment>"""
import bpy, bmesh, math, random, sys
import numpy as np
from mathutils import Matrix, Vector
SRC, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
random.seed(4)
np.random.seed(4)
Z = Vector((0, 0, 1))


def open_file(asset):
    bpy.ops.wm.open_mainfile(filepath=f"{SRC}/{asset}/{asset}_1k.blend", load_ui=False, use_scripts=False)


def material(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def new_object(name, data):
    o = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(o)
    return o


def evaluated(o):
    return bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))


def decimated(data, ratio):
    o = new_object("temp", data)
    m = o.modifiers.new("d", "DECIMATE")
    m.ratio = ratio
    bpy.context.view_layer.update()
    result = evaluated(o)
    bpy.data.objects.remove(o)
    return result


def size(data):
    return sum(len(p.vertices) - 2 for p in data.polygons)


def export(name, objects):
    for o in bpy.data.objects:
        o.select_set(False)
    for o in objects:
        o.hide_set(False)
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/Models/{name}.fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", add_leaf_bones=False, bake_anim=False)
    print("OUT", name, {o.name: size(o.data) for o in objects})


def texture(asset, source, target, alpha=None, side=1024):
    image = bpy.data.images.load(f"{SRC}/{asset}/textures/{source}")
    w, h = image.size
    px = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(px)
    if alpha:
        a = bpy.data.images.load(f"{SRC}/{asset}/textures/{alpha}")
        p = np.empty(w * h * 4, np.float32)
        a.pixels.foreach_get(p)
        px.reshape(-1, 4)[:, 3] = p.reshape(-1, 4)[:, 0]
    save(px, w, h, target, bool(alpha))


def save(px, w, h, target, alpha):
    result = bpy.data.images.new(target, w, h, alpha=alpha)
    if alpha:
        result.alpha_mode = "CHANNEL_PACKED"
    result.pixels.foreach_set(px.ravel())
    result.filepath_raw, result.file_format = f"{OUT}/Textures/{target}", "PNG" if target.endswith("png") else "JPEG"
    result.save()


# --- broadleaf tree: real trunk and branches, leaves as cards with a picture of a leafy branch ------------------
open_file("tree_small_02")
scene = bpy.context.scene
source = bpy.data.objects["tree_small_02_LOD1"].data
slots = [m.name for m in source.materials]
index = np.empty(len(source.polygons), np.int32)
source.polygons.foreach_get("material_index", index)
centres = np.empty(len(source.polygons) * 3, np.float32)
source.polygons.foreach_get("center", centres)
leaves = centres.reshape(-1, 3)[index == slots.index("tree_small_02_leaves")]
bm = bmesh.new()
bm.from_mesh(source)
bm.faces.ensure_lookup_table()
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == slots.index("tree_small_02_leaves")], context="FACES")
wood = bpy.data.meshes.new("wood")
bm.to_mesh(wood)
bm.free()
# thin twigs are hidden by the leaves
print("leaves", len(leaves), "wood", size(wood))
wood = decimated(wood, min(1, 9000 / size(wood)))
wood.materials.clear()
wood.materials.append(material("LeafBark"))
wood.polygons.foreach_set("material_index", [0] * len(wood.polygons))


def cluster_pictures():
    """Four leafy balls photographed from the side without light; the picture is colour and shape."""
    pics = bpy.data.scenes.new("Pics")
    bpy.context.window.scene = pics
    pics.render.engine = "CYCLES"
    pics.cycles.samples = 24
    pics.render.film_transparent = True
    pics.view_settings.view_transform = "Standard"
    pics.render.resolution_x = pics.render.resolution_y = 1024
    pics.render.image_settings.file_format = "PNG"
    pics.render.image_settings.color_mode = "RGBA"
    m = bpy.data.materials["tree_small_02_leaves"]
    m.node_tree.nodes.clear()
    n, link = m.node_tree.nodes, m.node_tree.links
    load = lambda f: bpy.data.images.load(f"{SRC}/tree_small_02/textures/{f}", check_existing=True)
    color, alpha = n.new("ShaderNodeTexImage"), n.new("ShaderNodeTexImage")
    color.image, alpha.image = load("tree_small_02_leaves_diff_1k.png"), load("tree_small_02_leaves_alpha_1k.png")
    alpha.image.colorspace_settings.name = "Non-Color"
    shade, tint = n.new("ShaderNodeObjectInfo"), n.new("ShaderNodeMix")
    tint.data_type, tint.blend_type = "RGBA", "MULTIPLY"
    tint.inputs[0].default_value = 1
    grey = n.new("ShaderNodeMapRange")
    grey.inputs[3].default_value, grey.inputs[4].default_value = .55, 1.25
    link.new(shade.outputs["Random"], grey.inputs[0])
    link.new(color.outputs[0], tint.inputs[6])
    link.new(grey.outputs[0], tint.inputs[7])
    emit, clear, mix, out = (n.new(k) for k in ("ShaderNodeEmission", "ShaderNodeBsdfTransparent", "ShaderNodeMixShader", "ShaderNodeOutputMaterial"))
    link.new(tint.outputs[2], emit.inputs[0])
    link.new(alpha.outputs[0], mix.inputs[0])
    link.new(clear.outputs[0], mix.inputs[1])
    link.new(emit.outputs[0], mix.inputs[2])
    link.new(mix.outputs[0], out.inputs[0])
    kinds = [bpy.data.objects[f"tree_small_02_leaves_{k}_LOD0"].data for k in "abcd"]
    for q in range(4):
        cx, cz = (q % 2) * 2 - 1, (q // 2) * 2 - 1
        for i in range(46):
            r, a = .74 * math.sqrt(random.random()), random.uniform(0, math.tau)
            o = bpy.data.objects.new("leaf", random.choice(kinds))
            pics.collection.objects.link(o)
            o.location = (cx + r * math.cos(a), random.uniform(-.4, .4), cz + r * math.sin(a) * .85)
            o.rotation_euler = (random.uniform(0, 6.3), random.uniform(0, 6.3), random.uniform(0, 6.3))
            o.scale = (random.uniform(1.1, 1.5),) * 3
    camera = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    camera.data.type, camera.data.ortho_scale = "ORTHO", 4
    camera.location, camera.rotation_euler = (0, -5, 0), (math.pi / 2, 0, 0)
    pics.collection.objects.link(camera)
    pics.camera = camera
    pics.render.filepath = f"{bpy.app.tempdir}cluster.png"
    bpy.ops.render.render(write_still=True, scene="Pics")
    image = bpy.data.images.load(pics.render.filepath)
    px = np.empty(1024 * 1024 * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(1024, 1024, 4)
    rgb, a = px[:, :, :3].copy(), px[:, :, 3].copy()
    has = a > .6
    rgb[~has] = 0
    weight = has.astype(np.float32)
    for _ in range(16):
        c = sum(np.roll(rgb, s, x) for s in (1, -1) for x in (0, 1))
        k = sum(np.roll(weight, s, x) for s in (1, -1) for x in (0, 1))
        grow = (weight == 0) & (k > 0)
        rgb[grow], weight[grow] = c[grow] / k[grow][:, None], 1
    rgb[weight == 0] = rgb[has].mean(0)
    save(np.dstack([rgb, a]).astype(np.float32), 1024, 1024, "Leaves_BaseColor.png", True)
    bpy.context.window.scene = scene


cluster_pictures()


def groups(points, count):
    """k-means, enough rounds for an even spread"""
    pick = points[np.random.choice(len(points), min(30000, len(points)), False)]
    middle = pick[np.random.choice(len(pick), count, False)]
    for _ in range(12):
        near = np.concatenate([((part[:, None] - middle[None]) ** 2).sum(2).argmin(1) for part in np.array_split(pick, 20)])
        middle = np.array([pick[near == i].mean(0) if (near == i).any() else middle[i] for i in range(count)])
    return middle


crown = leaves.mean(0) - Vector((0, 0, .5))
SCALE = 2.1


def tree(name, turn, wood_ratio, cards, width):
    bm = bmesh.new()
    if wood_ratio:
        bm.from_mesh(decimated(wood.copy(), wood_ratio) if wood_ratio < 1 else wood)
    for f in bm.faces:
        f.smooth, f.material_index = True, 0
    uv = bm.loops.layers.uv.verify()
    normals = {}
    for i, p in enumerate(groups(leaves, cards)):
        out = (Vector(p) - Vector(crown)).normalized()
        q = random.randrange(4)
        for face in range(2):
            look = (out + Vector((random.gauss(0, .5), random.gauss(0, .5), random.gauss(0, .35)))).normalized() if face == 0 else side
            side = look.cross(Z if abs(look.z) < .9 else Vector((1, 0, 0))).normalized()
            side = Matrix.Rotation(random.uniform(-.6, .6), 3, look) @ side
            up = side.cross(look)
            w = width * random.uniform(.8, 1.2)
            corners = []
            for u, v in ((0, 0), (1, 0), (1, 1), (0, 1)):
                vert = bm.verts.new(Vector(p) + side * w * (u - .5) + up * w * (v - .5) - look * .08)
                normals[vert] = (out * .8 + (vert.co - Vector(p)).normalized() * .3 + Z * .35).normalized()
                corners.append((vert, (.5 * (q % 2 + .02 + .96 * u), .5 * (q // 2 + .02 + .96 * v))))
            f = bm.faces.new([c[0] for c in corners])
            f.material_index, f.smooth = 1, True
            for loop, c in zip(f.loops, corners):
                loop[uv].uv = c[1]
    bm.verts.index_update()
    custom = {v.index: n for v, n in normals.items()}
    data = bpy.data.meshes.new(name)
    bm.to_mesh(data)
    bm.free()
    data.materials.append(material("LeafBark"))
    data.materials.append(material("Leaves"))
    move = Matrix.Rotation(turn, 4, "Z") @ Matrix.Scale(SCALE, 4)
    base = [v.normal.copy() for v in data.vertices]
    turned = Matrix.Rotation(turn, 3, "Z")
    data.transform(move)
    data.normals_split_custom_set_from_vertices([turned @ custom.get(i, n) for i, n in enumerate(base)])
    return new_object(name, data)


for letter, turn in (("A", 0), ("B", 2.2)):
    if letter == "B":
        leaves = leaves * np.array([1.15, .9, .88], np.float32)
        wood.transform(Matrix.Diagonal((1.15, .9, .88, 1)))
        crown = Vector(leaves.mean(0)) - Vector((0, 0, .5))
    export(f"Broadleaf_{letter}", [tree(f"Broadleaf_{letter}_LOD0", turn, 1, 420, .62), tree(f"Broadleaf_{letter}_LOD1", turn, .22, 130, 1.0), tree(f"Broadleaf_{letter}_LOD2", turn, .04, 26, 1.95)])
texture("tree_small_02", "tree_small_02_diff_1k.jpg", "LeafBark_BaseColor.jpg")

# --- fern -------------------------------------------------------------------------------------------------------
open_file("fern_02")
plants = sorted((o for o in bpy.data.objects if o.type == "MESH" and size(o.data) > 100), key=lambda o: o.name)
print("fern", [(o.name, size(o.data), [round(v, 2) for v in o.dimensions]) for o in plants])
for letter, o in zip("AB", plants):
    data = decimated(evaluated(o), min(1, 700 / size(o.data)))
    middle = sum((v.co for v in data.vertices), Vector()) / len(data.vertices)
    data.transform(Matrix.Scale(1.4, 4) @ Matrix.Translation((-middle.x, -middle.y, -min(v.co.z for v in data.vertices))))
    data.materials.clear()
    data.materials.append(material("Fern"))
    data.normals_split_custom_set_from_vertices([(v.co * .5 + Z).normalized() for v in data.vertices])
    export(f"Fern_{letter}", [new_object(f"Fern_{letter}", data)])
texture("fern_02", "fern_02_diff_1k.jpg", "Fern_BaseColor.png", "fern_02_alpha_1k.png")

# --- electricity poles ------------------------------------------------------------------------------------------
open_file("modular_electricity_poles")
for letter, preset in (("A", "preset_02"), ("B", "preset_03")):
    parts = [o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith(preset)]
    bm = bmesh.new()
    for o in parts:
        wooden = "_pole" in o.name
        data = evaluated(o)
        target = 150 if wooden else 90 if "connection_single" in o.name or "bolt" in o.name else 700
        if size(data) > target:
            data = decimated(data, target / size(data))
        data.transform(o.matrix_world)
        start = len(bm.faces)
        bm.from_mesh(data)
        bm.faces.ensure_lookup_table()
        for f in bm.faces[start:]:
            f.material_index, f.smooth = 0 if wooden else 1, True
    foot = next(o for o in parts if o.name.endswith("_pole") or "_pole" in o.name).matrix_world.translation
    bmesh.ops.translate(bm, vec=-Vector((foot.x, foot.y, 0)), verts=bm.verts)
    data = bpy.data.meshes.new("pole")
    bm.to_mesh(data)
    bm.free()
    for n in ("PoleWood", "PolePieces"):
        data.materials.append(material(n))
    data.set_sharp_from_angle(angle=math.radians(50))
    data.transform(Matrix.Scale(1.25, 4))
    export(f"Pole_{letter}", [new_object(f"Pole_{letter}", data)])
    print("POLE", letter, "height", max(v.co.z for v in data.vertices), "wide", max(v.co.x for v in data.vertices), max(v.co.y for v in data.vertices))
texture("modular_electricity_poles", "modular_electricity_poles_diff_1k.jpg", "PoleWood_BaseColor.jpg")
texture("modular_electricity_poles", "modular_electricity_poles_pieces_diff_1k.png", "PolePieces_BaseColor.jpg")

# --- barrel and crate -------------------------------------------------------------------------------------------
for asset, name, target, tex in (("Barrel_01", "Barrel", 900, "Barrel_01_explosive_diff_1k.png"), ("wooden_crate_01", "Crate", 900, "wooden_crate_01_diff_1k.jpg")):
    open_file(asset)
    o = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: size(o.data))
    data = evaluated(o)
    print(name, size(data), [round(v, 2) for v in o.dimensions])
    data = decimated(data, min(1, target / size(data)))
    middle = sum((v.co for v in data.vertices), Vector()) / len(data.vertices)
    data.transform(Matrix.Translation((-middle.x, -middle.y, -min(v.co.z for v in data.vertices))))
    data.materials.clear()
    data.materials.append(material(name))
    export(name, [new_object(name, data)])
    texture(asset, tex, f"{name}_BaseColor.jpg")
texture("Barrel_01", "Barrel_01_explosive_nor_gl_1k.png", "Barrel_Normal.jpg")
print("OUT done")
