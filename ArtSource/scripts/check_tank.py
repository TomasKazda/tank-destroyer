"""Checks the tank model. Run inside Blender: exec(open(path).read()); errors = check_tank()"""
import bpy, bmesh
from mathutils import Vector

WHEELS = [f"Wheel_{s}_{i:02}" for s in "LR" for i in range(1, 8)]
RUNNING = ["Sprocket_L", "Sprocket_R", "Idler_L", "Idler_R", "Track_L", "Track_R"]
ARMOR_HULL = ["Armor_HullFront", "Armor_HullLeft", "Armor_HullRight", "Armor_HullRear", "Armor_HullTop"]
ARMOR_TURRET = ["Armor_TurretFront", "Armor_TurretSides", "Armor_TurretRear"]
SOCKETS = ["Muzzle", "CoaxMuzzle", "Periscope", "CameraTarget"]
REQUIRED = ["Hull", "Turret", "Gun", *SOCKETS, *WHEELS, *RUNNING, *ARMOR_HULL, *ARMOR_TURRET, "APS_L", "APS_R"]


def bounds(names):
    points = [o.matrix_world @ Vector(c) for n in names if (o := bpy.data.objects.get(n)) and o.type == "MESH" for c in o.bound_box]
    return [min(p[a] for p in points) for a in range(3)], [max(p[a] for p in points) for a in range(3)]


def check_tank():
    bpy.context.view_layer.update()
    errors = [f"missing part {n}" for n in REQUIRED if n not in bpy.data.objects]
    for prefix in ("ERA_", "Slat_"):
        if not any(o.name.startswith(prefix) for o in bpy.data.objects):
            errors.append(f"missing any {prefix}*")
    if errors:
        return errors

    def near(what, value, wanted, tolerance=None):
        if abs(value - wanted) > (tolerance or abs(wanted) * .02):
            errors.append(f"{what}: {value:.3f}, expected {wanted}")

    low, high = bounds(["Hull", *ARMOR_HULL, "Track_L", "Track_R"])
    near("hull length", high[1] - low[1], 7.0)
    near("hull width", high[0] - low[0], 3.6)
    near("ground clearance", bounds(["Hull"])[0][2], .45)
    near("total height", bounds(["Turret", *ARMOR_TURRET])[1][2], 2.5)
    for name in WHEELS:
        wheel = bpy.data.objects[name]
        near(name + " radius", wheel.dimensions.z / 2, .35)
        near(name + " height", wheel.matrix_world.translation.z, .35)

    # The tank faces -Y in Blender, which the FBX export turns into +Z in Unity. Its left side is +X.
    for name, parent in (("Turret", "Hull"), ("Gun", "Turret"), ("Muzzle", "Gun"), ("CoaxMuzzle", "Gun"), ("Periscope", "Turret")):
        actual = bpy.data.objects[name].parent
        if not actual or actual.name != parent:
            errors.append(f"{name} must be a child of {parent}")
    near("turret pivot x", bpy.data.objects["Turret"].matrix_world.translation.x, 0, .001)
    near("gun pivot x", bpy.data.objects["Gun"].matrix_world.translation.x, 0, .001)
    if bpy.data.objects["Muzzle"].matrix_world.translation.y > -5:
        errors.append("the gun must point to -Y")
    if bpy.data.objects["Wheel_L_01"].matrix_world.translation.x < 0 or bpy.data.objects["Wheel_L_01"].matrix_world.translation.y > 0:
        errors.append("Wheel_L_01 must be front left (+X, -Y)")

    for o in bpy.data.objects:
        if o.type != "MESH":
            continue
        if any(abs(s - 1) > 1e-4 for s in o.scale):
            errors.append(f"{o.name}: scale not applied")
        mesh = bmesh.new()
        mesh.from_mesh(o.data)
        if all(e.is_manifold for e in mesh.edges) and mesh.calc_volume(signed=True) <= 0:
            errors.append(f"{o.name}: normals point inside")
        mesh.free()
    return errors
