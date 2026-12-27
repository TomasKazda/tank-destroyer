"""Paints the tank and bakes it for Unity. Run inside Blender: exec(...); bake_tank(size_body, size_running).
Output: Assets/Art/Tank/Textures/Tank{Body,Running}_{BaseColor,Normal,Mask}.png, Mask = metallic, occlusion, -, smoothness."""
import bpy, math, os
import numpy as np

ROOT = os.path.dirname(os.path.dirname(bpy.data.filepath))
OUT = os.path.join(ROOT, "Assets", "Art", "Tank", "Textures")
TEX = os.path.join(ROOT, "ArtSource", "textures")


def srgb(text):
    c = [int(text[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)


#            base colour, metallic, roughness, edge wear, dirt, grain of the bump
SURFACES = {"Paint": ("4E5238", 0, .72, 1.0, 1.0, .35), "Era": ("6B6549", 0, .78, .8, 1.0, .45), "Dark": ("30312D", .25, .58, .8, .7, .25),
            "Steel": ("77726A", 1, .42, .5, .9, .6), "Rubber": ("1D1C1B", 0, .88, 0, 1.2, .5), "Glass": ("0B1A1E", 0, .06, 0, .15, 0),
            "Canvas": ("756A4C", 0, .95, 0, .8, 1.6), "Lamp": ("B9B5A8", .2, .15, 0, .3, 0), "Red": ("7A1410", 0, .2, 0, .3, 0)}


class Graph:
    def __init__(self, tree):
        self.t = tree
        tree.nodes.clear()

    def node(self, kind, inputs=None, **props):
        n = self.t.nodes.new(kind)
        for k, v in props.items():
            setattr(n, k, v)
        for k, v in (inputs or {}).items():
            if isinstance(v, bpy.types.NodeSocket):
                self.t.links.new(v, n.inputs[k])
            else:
                n.inputs[k].default_value = v
        return n

    def math(self, op, a, b=0, clamp=False):
        return self.node("ShaderNodeMath", {0: a, 1: b}, operation=op, use_clamp=clamp).outputs[0]

    def ramp(self, x, low, high):
        return self.node("ShaderNodeMapRange", {"Value": x, "From Min": low, "From Max": high}, interpolation_type="SMOOTHSTEP").outputs[0]

    def noise(self, at, scale, detail=6, rough=.6):
        return self.node("ShaderNodeTexNoise", {"Vector": at, "Scale": scale, "Detail": detail, "Roughness": rough}).outputs[0]

    def mix(self, f, a, b, mode="MIX"):
        n = self.node("ShaderNodeMix", data_type="RGBA", blend_type=mode)
        for i, v in ((0, f), (6, a), (7, b)):
            if isinstance(v, bpy.types.NodeSocket):
                self.t.links.new(v, n.inputs[i])
            else:
                n.inputs[i].default_value = v
        return n.outputs[2]

    def image(self, name, at, scale, data=False):
        img = bpy.data.images.load(os.path.join(TEX, name), check_existing=True)
        img.colorspace_settings.name = "Non-Color" if data else "sRGB"
        move = self.node("ShaderNodeVectorMath", {0: at, 1: (scale,) * 3}, operation="MULTIPLY").outputs[0]
        return self.node("ShaderNodeTexImage", {"Vector": move}, image=img, projection="BOX", projection_blend=.3).outputs[0]


def paint(key):
    """Returns the sockets that the bake passes read."""
    color, metal, rough, wear, dirt, grain = SURFACES[key]
    m = bpy.data.materials["T_" + key]
    g = Graph(m.node_tree)
    geo = g.node("ShaderNodeNewGeometry")
    at = g.node("ShaderNodeTexCoord").outputs["Object"]
    x, y, z = g.node("ShaderNodeSeparateXYZ", {0: at}).outputs
    up = g.node("ShaderNodeSeparateXYZ", {0: geo.outputs["Normal"]}).outputs[2]
    low = g.node("ShaderNodeAttribute", attribute_type="OBJECT", attribute_name="low").outputs["Fac"]  # 1: running gear, dirty all over

    big, mid, fine = g.noise(at, 1.3), g.noise(at, 7), g.noise(at, 45, 4, .7)
    streaks = g.noise(g.node("ShaderNodeVectorMath", {0: at, 1: (22, 22, 1.1)}, operation="MULTIPLY").outputs[0], 1, 4)
    crevice = g.math("SUBTRACT", 1, g.node("ShaderNodeAmbientOcclusion", {"Distance": .09}, samples=8, only_local=True).outputs["AO"])
    soft = g.node("ShaderNodeBevel", {"Radius": .014}, samples=6).outputs[0]
    edge = g.math("SUBTRACT", 1, g.node("ShaderNodeVectorMath", {0: soft, 1: geo.outputs["Normal"]}, operation="DOT_PRODUCT").outputs["Value"])

    # paint: uneven, sun-bleached on top, scratched
    base = srgb(color)
    c = g.mix(g.ramp(big, .35, .7), tuple(v * .82 for v in base[:3]) + (1,), tuple(min(1, v * 1.2) for v in base[:3]) + (1,))
    c = g.mix(g.math("MULTIPLY", g.ramp(fine, .45, .75), .22), c, tuple(min(1, v * 1.7) for v in base[:3]) + (1,))
    if key in ("Paint", "Era"):
        worn = g.image("green_metal_rust_Diffuse.jpg", at, .9)
        c = g.mix(.28, c, g.node("ShaderNodeRGBToBW", {0: worn}).outputs[0], "OVERLAY")
        c = g.mix(g.math("MULTIPLY", g.ramp(streaks, .52, .75), .3), c, tuple(v * .55 for v in base[:3]) + (1,))
    r = g.math("ADD", rough, g.math("MULTIPLY", g.math("SUBTRACT", mid, .5), .3), True)
    k = metal

    # rust on bare steel
    if key == "Steel":
        rust = g.math("MULTIPLY", g.ramp(g.math("ADD", mid, g.math("MULTIPLY", crevice, .5)), .5, .72), .85)
        c = g.mix(rust, c, g.image("rust_coarse_01_Diffuse.jpg", at, .8))
        k = g.math("SUBTRACT", 1, rust)
        r = g.math("ADD", r, g.math("MULTIPLY", rust, .4), True)

    # chipped edges: dark primer first, bare metal in the middle of the chip
    if wear:
        chip = g.math("ADD", g.math("MULTIPLY", edge, 1.9 * wear), g.math("MULTIPLY", g.math("SUBTRACT", mid, .56), 1.1))
        chip = g.math("ADD", chip, g.math("MULTIPLY", g.math("SUBTRACT", fine, .5), .5))
        primer, bare = g.ramp(chip, .16, .22), g.ramp(chip, .27, .36)
        c = g.mix(g.math("MULTIPLY", primer, .75), c, srgb("3A2F26"))
        c = g.mix(g.math("MULTIPLY", bare, .9), c, srgb("85817A"))
        k = g.node("ShaderNodeMix", {0: g.math("MULTIPLY", bare, .9), 2: k, 3: 1.0}).outputs[0]
        r = g.node("ShaderNodeMix", {0: bare, 2: r, 3: .42}).outputs[0]

    # dust settles in corners and on flat tops, mud covers the lower third
    dust = g.math("ADD", g.math("MULTIPLY", crevice, .95), g.math("MULTIPLY", g.ramp(up, .6, 1), .3))
    dust = g.math("ADD", dust, g.math("MULTIPLY", g.math("MULTIPLY", g.ramp(z, 1.5, .5), g.math("SUBTRACT", 1, low)), .38))
    dust = g.math("ADD", dust, g.math("MULTIPLY", low, .16))
    dust = g.math("MULTIPLY", g.math("MULTIPLY", dust, g.ramp(g.math("ADD", big, g.math("MULTIPLY", mid, .6)), .45, 1.05)), dirt, True)
    c = g.mix(g.math("MULTIPLY", dust, .8), c, srgb("8C7B5E"))
    body = g.math("SUBTRACT", 1, low)  # wheels and links are baked at the origin, their height means nothing
    height = g.math("MAXIMUM", g.math("MULTIPLY", g.ramp(z, 1.05, .45), body), g.math("MULTIPLY", low, .66))
    mud = g.math("ADD", g.math("SUBTRACT", height, .95), g.math("ADD", g.math("MULTIPLY", mid, .95), g.math("MULTIPLY", crevice, .4)))
    mud = g.math("MULTIPLY", g.ramp(mud, .32, .5), min(1, dirt) * .92)
    c = g.mix(mud, c, g.mix(.45, g.image("brown_mud_03_Diffuse.jpg", at, .8), srgb("7A6A50")))
    cover = g.math("MAXIMUM", g.math("MULTIPLY", dust, .85), mud)
    k = g.math("MULTIPLY", k, g.math("SUBTRACT", 1, cover))
    r = g.node("ShaderNodeMix", {0: cover, 2: r, 3: .93}).outputs[0]

    # soot around the exhaust and at the muzzle
    for place, size in (((.82, 3.5, 1.24), .75), ((0, -6.55, 1.95), .5)):
        away = g.node("ShaderNodeVectorMath", {0: at, 1: place}, operation="DISTANCE").outputs["Value"]
        soot = g.math("MULTIPLY", g.ramp(away, size, .12), g.ramp(g.math("ADD", big, mid), .6, 1.25))
        c = g.mix(g.math("MULTIPLY", soot, g.math("MULTIPLY", g.math("SUBTRACT", 1, low), .85)), c, srgb("141210"))

    # relief
    relief = g.math("ADD", g.math("MULTIPLY", fine, grain * .5), g.math("MULTIPLY", mud, g.math("ADD", .8, g.noise(at, 28, 5))))
    if wear:
        relief = g.math("SUBTRACT", relief, g.math("MULTIPLY", primer, .35))
    if key == "Canvas":
        relief = g.math("ADD", relief, g.node("ShaderNodeTexWave", {"Vector": at, "Scale": 60, "Distortion": 3}).outputs[1])
    bump = g.node("ShaderNodeBump", {"Strength": .5, "Distance": .006, "Height": relief, "Normal": g.node("ShaderNodeBevel", {"Radius": .006}, samples=8).outputs[0]}).outputs[0]

    out = g.node("ShaderNodeOutputMaterial")
    lit = g.node("ShaderNodeBsdfPrincipled", {"Base Color": c, "Metallic": k, "Roughness": r, "Normal": bump})
    emit = g.node("ShaderNodeEmission")
    target = g.node("ShaderNodeTexImage")
    return dict(tree=m.node_tree, out=out, lit=lit, emit=emit, target=target, BaseColor=c, Metallic=k, Roughness=r)


def bake_tank(size_body=4096, size_running=2048, ao_samples=48):
    source = bpy.data.collections["Tank"]
    scene = bpy.data.scenes.get("Bake") or bpy.data.scenes.new("Bake")
    for o in list(scene.collection.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    back = bpy.context.window.scene
    bpy.context.window.scene = scene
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
    scene.world = scene.world or bpy.data.worlds.new("Bake")
    scene.world.light_settings.distance = .7

    def merged(name, names, low, keep=None):
        verts, copies = 0, []
        for n in names:
            o = source.objects[n]
            data = o.data.copy()
            if keep:
                keep(data)
            if n.startswith(("Wheel", "Sprocket", "Idler")) is False:
                data.transform(o.matrix_world)
            c = bpy.data.objects.new(n, data)
            scene.collection.objects.link(c)
            copies.append(c)
        bpy.ops.object.select_all(action="DESELECT")
        for c in copies:
            c.select_set(True)
        bpy.context.view_layer.objects.active = copies[0]
        if len(copies) > 1:
            bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active
        o.name, o["low"] = "Bake_" + name, float(low)
        return o

    def one_link(data):
        import bmesh
        bm = bmesh.new()
        bm.from_mesh(data)
        bm.faces.ensure_lookup_table()
        each = len(bm.faces) // 101
        bmesh.ops.delete(bm, geom=bm.faces[each:], context="FACES")
        bm.to_mesh(data)
        bm.free()

    def family(name):
        return {name}.union(*[family(c.name) for c in source.objects[name].children])

    running = ("Wheel_", "Sprocket_", "Idler_", "Track_")
    meshes = [o.name for o in source.objects if o.type == "MESH" and not o.name.startswith(running)]
    turret = family("Turret")
    bpy.context.view_layer.update()
    sets = {"TankBody": (size_body, [merged("Hull", [n for n in meshes if n not in turret], 0), merged("Turret", [n for n in meshes if n in turret], 0)]),
            "TankRunning": (size_running, [merged("Wheel", ["Wheel_L_01"], 1), merged("Sprocket", ["Sprocket_L"], 1), merged("Idler", ["Idler_L"], 1),
                                           merged("Link", ["Track_L"], 1, one_link)])}
    graphs = [paint(k) for k in SURFACES]
    os.makedirs(OUT, exist_ok=True)
    everything = [o for _, objects in sets.values() for o in objects]

    for name, (size, objects) in sets.items():
        pixels = {}
        for kind in ("BaseColor", "Metallic", "Roughness", "Normal", "AO"):
            image = bpy.data.images.new(f"{name}_{kind}", size, size, alpha=False, float_buffer=False)
            image.colorspace_settings.name = "sRGB" if kind == "BaseColor" else "Non-Color"
            for g in graphs:
                g["target"].image = image
                g["tree"].nodes.active = g["target"]
                if kind in ("Normal", "AO"):
                    g["tree"].links.new(g["lit"].outputs[0], g["out"].inputs[0])
                else:
                    g["tree"].links.new(g[kind], g["emit"].inputs[0])
                    g["tree"].links.new(g["emit"].outputs[0], g["out"].inputs[0])
            scene.cycles.samples = ao_samples if kind == "AO" else 8
            for i, o in enumerate(objects):  # one at a time: the turret must not leave its shadow on the hull
                for other in everything:
                    other.hide_render = other is not o
                bpy.ops.object.select_all(action="DESELECT")
                o.select_set(True)
                bpy.context.view_layer.objects.active = o
                bpy.ops.object.bake(type={"Normal": "NORMAL", "AO": "AO"}.get(kind, "EMIT"), use_clear=i == 0, margin=max(4, size // 512))
            flat = np.empty(size * size * 4, np.float32)
            image.pixels.foreach_get(flat)
            pixels[kind] = flat.reshape(-1, 4)
            if kind in ("BaseColor", "Normal"):
                image.filepath_raw = os.path.join(OUT, f"{name}_{kind}.png")
                image.file_format = "PNG"
                image.save()
        mask = np.ones((size * size, 4), np.float32)
        mask[:, 0], mask[:, 1], mask[:, 2], mask[:, 3] = pixels["Metallic"][:, 0], pixels["AO"][:, 0], 0, 1 - pixels["Roughness"][:, 0]
        packed = bpy.data.images.new(f"{name}_Mask", size, size, alpha=True)
        packed.colorspace_settings.name = "Non-Color"
        packed.alpha_mode = "CHANNEL_PACKED"
        packed.pixels.foreach_set(mask.ravel())
        packed.filepath_raw = os.path.join(OUT, f"{name}_Mask.png")
        packed.file_format = "PNG"
        packed.save()
        for image in [i for i in bpy.data.images if i.name.startswith(name + "_")]:
            bpy.data.images.remove(image)
    for g in graphs:
        g["tree"].links.new(g["lit"].outputs[0], g["out"].inputs[0])
    for o in everything:
        data = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        if data.users == 0:
            bpy.data.meshes.remove(data)
    bpy.context.window.scene = back
    bpy.data.scenes.remove(scene)
