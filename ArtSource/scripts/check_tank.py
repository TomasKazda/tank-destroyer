"""Checks the tank model. Run inside Blender: exec(open(path).read()); errors = check_tank()"""
import bpy, bmesh, math
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

WHEELS = [f"Wheel_{s}_{i:02}" for s in "LR" for i in range(1, 8)]
RUNNING = ["Sprocket_L", "Sprocket_R", "Idler_L", "Idler_R", "Track_L", "Track_R"]
ARMOR_HULL = ["Armor_HullFront", "Armor_HullLeft", "Armor_HullRight", "Armor_HullRear", "Armor_HullTop"]
ARMOR_TURRET = ["Armor_TurretFront", "Armor_TurretSides", "Armor_TurretRear"]
SOCKETS = ["Muzzle", "CoaxMuzzle", "Periscope", "CameraTarget"]
REQUIRED = ["Hull", "Turret", "Gun", *SOCKETS, *WHEELS, *RUNNING, *ARMOR_HULL, *ARMOR_TURRET, "APS_L", "APS_R"]


ADDONS = ("ERA_", "Slat_", "APS_")
RUNNING_SET = ("Wheel_", "Sprocket_", "Idler_", "Track_")  # own 2048 texture; copies share one mapping
ONE_OF_EACH = ("Wheel_L_01", "Sprocket_L", "Idler_L")


def tank_meshes():
    return [o for o in bpy.data.collections["Tank"].objects if o.type == "MESH"]


def triangles(o):
    """World-space corner positions and UVs, both shaped (triangles, 3, n)."""
    mesh = o.data
    mesh.calc_loop_triangles()
    loops = np.empty(len(mesh.loop_triangles) * 3, np.int32); mesh.loop_triangles.foreach_get("loops", loops)
    corner = np.empty(len(mesh.loops), np.int32); mesh.loops.foreach_get("vertex_index", corner)
    co = np.empty(len(mesh.vertices) * 3); mesh.vertices.foreach_get("co", co)
    m = np.array(o.matrix_world)
    co = co.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
    uv = None
    if mesh.uv_layers.active:
        uv = np.empty(len(mesh.loops) * 2); mesh.uv_layers.active.uv.foreach_get("vector", uv)
        uv = uv.reshape(-1, 2)[loops].reshape(-1, 3, 2)
    return co[corner[loops]].reshape(-1, 3, 3), uv


def covered_twice(uv, size=2048):
    """Share of the used texture that more than one triangle claims."""
    hits = np.zeros((size, size), np.uint8)
    for t in uv * size - .5:
        x0, y0 = np.maximum(np.ceil(t.min(0)).astype(int), 0)
        x1, y1 = np.minimum(np.floor(t.max(0)).astype(int), size - 1)
        if x1 < x0 or y1 < y0:
            continue
        x, y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        a, b, c = t
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(area) < 1e-9:
            continue
        inside = np.ones(x.shape, bool)
        for p, q in ((a, b), (b, c), (c, a)):
            inside &= ((q[0] - p[0]) * (y - p[1]) - (q[1] - p[1]) * (x - p[0])) * np.sign(area) > .02 * abs(q - p).max()
        hits[y0:y1 + 1, x0:x1 + 1] += inside
    return (hits > 1).sum() / max(1, (hits > 0).sum())


def check_detail():
    errors = []
    data = {o.name: triangles(o) for o in tank_meshes()}
    total = sum(len(co) for name, (co, _) in data.items() if not name.startswith(ADDONS))
    if not 60000 <= total <= 100000:
        errors.append(f"{total} triangles without add-ons, expected 60000 to 100000")

    missing = [name for name, (_, uv) in data.items() if uv is None]
    errors += [f"{name}: no UV map" for name in missing]
    if not missing:
        body = [n for n in data if not n.startswith(RUNNING_SET)]
        for label, names in (("body", body), ("running gear", ONE_OF_EACH)):
            uv = np.concatenate([data[n][1] for n in names])
            if uv.min() < -1e-4 or uv.max() > 1.0001:
                errors.append(f"{label}: UV outside the texture")
            if (share := covered_twice(uv)) > .003:
                errors.append(f"{label}: {share:.1%} of the texture is used twice")
            density = {}
            for n in names:
                co, uv = data[n]
                area = np.linalg.norm(np.cross(co[:, 1] - co[:, 0], co[:, 2] - co[:, 0]), axis=1).sum()
                e, f = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
                density[n] = math.sqrt(np.abs(e[:, 0] * f[:, 1] - e[:, 1] * f[:, 0]).sum() / area)
            low, high = min(density, key=density.get), max(density, key=density.get)
            if density[high] > density[low] * 1.25:
                errors.append(f"{label}: texture density differs too much, {low} {density[low]:.4f}, {high} {density[high]:.4f}")
    return errors + check_movement(data)


def family(name):
    o = bpy.data.objects[name]
    return {name}.union(*[family(c.name) for c in o.children])


def check_movement(data):
    """Turns the turret all the way round with the gun at both stops and looks for contact with the hull."""
    def tree(co):
        return BVHTree.FromPolygons(co.reshape(-1, 3).tolist(), np.arange(len(co) * 3).reshape(-1, 3).tolist())

    turret, gun = family("Turret"), family("Gun")
    pivot = np.array(bpy.data.objects["Turret"].matrix_world.translation)
    trunnion = np.array(bpy.data.objects["Gun"].matrix_world.translation)
    hull = tree(np.concatenate([co for n, (co, _) in data.items() if n not in turret]))
    fixed = np.concatenate([co for n, (co, _) in data.items() if n in turret - gun])
    fixed = fixed[np.linalg.norm(fixed[:, :, :2] - pivot[:2], axis=2).max(1) > 1.12]  # the ring itself sits in the hull
    moving = np.concatenate([co for n, (co, _) in data.items() if n in gun])
    errors = []
    for elevation in (-8, 20):
        lift = np.array(Matrix.Rotation(math.radians(-elevation), 3, "X"))
        everything = np.concatenate([fixed, (moving - trunnion) @ lift.T + trunnion]) - pivot
        for yaw in range(0, 360, 10):
            turn = np.array(Matrix.Rotation(math.radians(yaw), 3, "Z"))
            if hits := hull.overlap(tree(everything @ turn.T + pivot)):
                errors.append(f"turret at {yaw} deg, gun at {elevation} deg: {len(hits)} contacts with the hull")
    return errors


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
