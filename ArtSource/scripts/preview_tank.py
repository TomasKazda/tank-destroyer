"""Close-up previews for checking the model. preview(folder, {name: (camera, target, lens)})"""
import bpy, math
from mathutils import Vector

VIEWS = {"front": ((4.2, -9.5, 2.6), (0, -1.5, 1.2), 50), "rear": ((-4.5, 8.5, 3.4), (0, .8, 1.2), 50), "side": ((11, 0, 1.6), (0, -.6, 1.2), 42),
         "top": ((1.6, 5.2, 6.2), (0, .6, 1.4), 45), "turret": ((-2.6, -3.6, 3.5), (0, .1, 2.0), 42), "tracks": ((4.2, -4.6, .75), (1.6, -2.0, .65), 48)}


def preview(folder, views=VIEWS, size=(1400, 800)):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 24
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = *size, 100
    scene.view_settings.view_transform = "AgX"
    world = scene.world or bpy.data.worlds.new("Preview")
    scene.world = world
    world.use_nodes = True
    sky = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    sky.inputs[0].default_value, sky.inputs[1].default_value = (.55, .62, .7, 1), .9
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
