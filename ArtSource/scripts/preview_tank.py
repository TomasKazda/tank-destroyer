"""Close-up previews for checking the model. preview(folder, {name: (camera, target, lens)})"""
import bpy, math
from mathutils import Vector

VIEWS = {"front": ((4.2, -9.5, 2.6), (0, -1.5, 1.2), 50), "rear": ((-4.5, 8.5, 3.4), (0, .8, 1.2), 50), "side": ((11, 0, 1.6), (0, -.6, 1.2), 42),
         "top": ((1.6, 5.2, 6.2), (0, .6, 1.4), 45), "turret": ((-2.6, -3.6, 3.5), (0, .1, 2.0), 42), "tracks": ((4.2, -4.6, .75), (1.6, -2.0, .65), 48)}


def preview(folder, views=VIEWS, size=(1400, 800), sky=True):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 24
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = *size, 100
    scene.view_settings.view_transform = "AgX"
    if sky:
        world = scene.world or bpy.data.worlds.new("Preview")
        scene.world = world
        world.use_nodes = True
        back = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
        back.inputs[0].default_value, back.inputs[1].default_value = (.55, .62, .7, 1), .9
    sun = bpy.data.objects.get("PreviewSun")
    if not sun:
        sun = bpy.data.objects.new("PreviewSun", bpy.data.lights.new("PreviewSun", "SUN"))
        scene.collection.objects.link(sun)
    sun.data.energy, sun.data.angle, sun.data.color = 5, .02, (1, .85, .66)
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    floor = bpy.data.objects.get("PreviewFloor")
    if not floor:
        mesh = bpy.data.meshes.new("PreviewFloor")
        mesh.from_pydata([(-40, -40, -.05), (40, -40, -.05), (40, 40, -.05), (-40, 40, -.05)], [], [(0, 1, 2, 3)])
        floor = bpy.data.objects.new("PreviewFloor", mesh)
        scene.collection.objects.link(floor)
    camera = bpy.data.objects["PreviewCamera"]
    camera.data.type = "PERSP"
    camera.data.clip_end = 200
    scene.camera = camera
    for name, (place, target, lens) in views.items():
        camera.location = place
        camera.rotation_euler = (Vector(target) - Vector(place)).to_track_quat("-Z", "Y").to_euler()
        camera.data.lens = lens
        scene.render.filepath = f"{folder}/{name}.png"
        bpy.ops.render.render(write_still=True)


def preview_baked(folder, textures, sky, views=VIEWS, size=(1600, 900)):
    """Shows the tank the way Unity will: only with the baked textures."""
    def surface(name):
        m = bpy.data.materials.new("Preview" + name)
        m.use_nodes = True
        t = m.node_tree
        lit = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")

        def image(kind, data):
            n = t.nodes.new("ShaderNodeTexImage")
            n.image = bpy.data.images.load(f"{textures}/{name}_{kind}.png", check_existing=False)
            n.image.colorspace_settings.name = "Non-Color" if data else "sRGB"
            n.image.alpha_mode = "CHANNEL_PACKED"
            return n
        color, mask, normal = image("BaseColor", False), image("Mask", True), image("Normal", True)
        split, shade = t.nodes.new("ShaderNodeSeparateColor"), t.nodes.new("ShaderNodeMix")
        shade.data_type, shade.blend_type = "RGBA", "MULTIPLY"
        shade.inputs[0].default_value = .8
        invert, bump = t.nodes.new("ShaderNodeInvert"), t.nodes.new("ShaderNodeNormalMap")
        for a, b in ((mask.outputs[0], split.inputs[0]), (color.outputs[0], shade.inputs[6]), (split.outputs[1], shade.inputs[7]), (shade.outputs[2], lit.inputs["Base Color"]),
                     (split.outputs[0], lit.inputs["Metallic"]), (mask.outputs[1], invert.inputs["Color"]), (invert.outputs[0], lit.inputs["Roughness"]),
                     (normal.outputs[0], bump.inputs["Color"]), (bump.outputs[0], lit.inputs["Normal"])):
            t.links.new(a, b)
        return m, [n.image for n in (color, mask, normal)]

    scene = bpy.context.scene
    made = {k: surface(k) for k in ("TankBody", "TankRunning")}
    kept = {}
    for o in bpy.data.collections["Tank"].objects:
        if o.type == "MESH" and o.data.name not in kept:
            kept[o.data.name] = list(o.data.materials)
            new = made["TankRunning" if o.name.startswith(("Wheel_", "Sprocket_", "Idler_", "Track_")) else "TankBody"][0]
            for i in range(len(o.data.materials)):
                o.data.materials[i] = new
    old_world, world = scene.world, bpy.data.worlds.new("PreviewSky")
    world.use_nodes = True
    t = world.node_tree
    env = t.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(sky, check_existing=False)
    scene.world = world
    try:
        t.links.new(env.outputs[0], next(n for n in t.nodes if n.type == "BACKGROUND").inputs[0])
        floor = bpy.data.objects.get("PreviewFloor")
        if floor and not floor.data.materials:
            ground = bpy.data.materials.new("PreviewGround")
            ground.diffuse_color = (.16, .13, .085, 1)
            ground.use_nodes = True
            next(n for n in ground.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.16, .13, .085, 1)
            floor.data.materials.append(ground)
        preview(folder, views, size, sky=False)
    finally:
        for name, materials in kept.items():
            for i, m in enumerate(materials):
                bpy.data.meshes[name].materials[i] = m
        scene.world = old_world
        images = [env.image] + [i for _, group in made.values() for i in group]
        bpy.data.worlds.remove(world)
        for m, _ in made.values():
            bpy.data.materials.remove(m)
        for i in images:
            bpy.data.images.remove(i)
