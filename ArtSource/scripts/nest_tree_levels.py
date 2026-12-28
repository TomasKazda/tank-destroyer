"""Simpler levels of the trees made from the best one: the leaves that stay keep their place, turn and picture and only grow, so a tree
does not seem to move when its level changes. Run after build_environment.py or build_props.py.
blender --background --factory-startup --python nest_tree_levels.py -- <Assets/Art/Environment/Models>"""
import bpy, sys
import numpy as np
OUT = sys.argv[sys.argv.index("--") + 1]
#          leaves kept, longer, wider
PLAN = {"Fir": ((.42, 1.18, 1.75), (.13, 1.1, 2.7)), "Broadleaf": ((.42, 1.45, 1.45), (.13, 2.3, 2.3))}


def read(o):
    m = o.data
    n = len(m.vertices)
    co = np.empty(n * 3, np.float64)
    m.vertices.foreach_get("co", co)
    loops = np.empty(len(m.loops), np.int64)
    m.loops.foreach_get("vertex_index", loops)
    uv = np.empty(len(m.loops) * 2)
    m.uv_layers[0].uv.foreach_get("vector", uv)
    nor = np.empty(len(m.loops) * 3)
    m.corner_normals.foreach_get("vector", nor)
    faces = [(p.material_index, list(p.loop_indices)) for p in m.polygons]
    names = [x.name.split(".")[0] for x in m.materials]
    return co.reshape(-1, 3), loops, uv.reshape(-1, 2), nor.reshape(-1, 3), faces, names


def islands(faces, loops, leaf):
    parent = {}

    def find(v):
        while parent.setdefault(v, v) != v:
            parent[v] = parent[parent[v]]
            v = parent[v]
        return v
    own = [f for f in faces if f[0] == leaf]
    for _, ls in own:
        for a in ls[1:]:
            parent[find(loops[a])] = find(loops[ls[0]])
    groups = {}
    for f in own:
        groups.setdefault(find(loops[f[1][0]]), []).append(f)
    return [groups[k] for k in sorted(groups)]


def spread(points):
    """Every next one is the farthest from those before, so that any beginning of the row covers the whole crown."""
    order = [int(np.argmax(points[:, 2]))]
    away = np.linalg.norm(points - points[order[0]], axis=1)
    while len(order) < len(points):
        k = int(np.argmax(away))
        order.append(k)
        away = np.minimum(away, np.linalg.norm(points - points[k], axis=1))
    return order


for tree in ("Fir_A", "Fir_B", "Fir_C", "Broadleaf_A", "Broadleaf_B"):
    kind = tree.split("_")[0]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f"{OUT}/{tree}.fbx")
    objects = {o.name.split("_")[-1].split(".")[0]: o for o in bpy.data.objects if o.type == "MESH"}
    for o in objects.values():  # into plain coordinates, metres and Z up
        o.data.transform(o.matrix_world)
        o.matrix_world.identity()
    co, loops, uv, nor, faces, names = read(objects["LOD0"])
    leaf = names.index("FirTwigs" if kind == "Fir" else "Leaves")
    cards = islands(faces, loops, leaf)
    if kind == "Broadleaf":  # two crossed cards belong together
        middle = [co[[loops[l] for f in c for l in f[1]]].mean(0) for c in cards]
        assert max(np.linalg.norm(middle[i] - middle[i + 1]) for i in range(0, len(cards), 2)) < .5, tree
        cards = [cards[i] + cards[i + 1] for i in range(0, len(cards), 2)]
    middle = np.array([co[[loops[l] for f in c for l in f[1]]].mean(0) for c in cards])
    order = spread(middle)
    made = [objects["LOD0"]]
    for level, (share, longer, wider) in enumerate(PLAN[kind], 1):
        old = objects[f"LOD{level}"]
        wco, wloops, wuv, wnor, wfaces, wnames = read(old)
        wood = wnames.index(next(n for n in wnames if n != names[leaf]))
        V, F, U, N, M = [], [], [], [], []

        def add(c, ls, lo, u, n, material, move=None):
            index = {}
            for f in ls:
                face = []
                for l in f[1]:
                    v = lo[l]
                    if v not in index:
                        index[v] = len(V)
                        V.append(c[v] if move is None else move(c[v]))
                    face.append(index[v])
                    U.append(u[l])
                    N.append(n[l])
                F.append(face)
                M.append(material)
        add(wco, [f for f in wfaces if f[0] == wood], wloops, wuv, wnor, 0)
        for k in order[:max(8, round(len(cards) * share))]:
            points = co[sorted({loops[l] for f in cards[k] for l in f[1]})]
            centre = points.mean(0)
            if kind == "Fir":  # along the twig, held closer to the trunk so that the outline stays
                v = np.array([uv[l] for f in cards[k] for l in f[1]])
                p = np.array([co[loops[l]] for f in cards[k] for l in f[1]])
                way = p[v[:, 1] > v[:, 1].mean()].mean(0) - p[v[:, 1] < v[:, 1].mean()].mean(0)
                way /= np.linalg.norm(way)
                ends = (p - centre) @ way
                base = centre + way * (ends.min() + (ends.max() - ends.min()) * .55)
                into = np.array([1, 1, 0]) * -base * (.045 * (wider - 1))

                def move(q, base=base, way=way, into=into):
                    d = q - base
                    along = way * (d @ way)
                    return base + into + along * longer + (d - along) * wider
            else:
                inward = (middle.mean(0) - centre) * (.09 * (longer - 1))

                def move(q, centre=centre, inward=inward):
                    return centre + inward + (q - centre) * longer
            add(co, cards[k], loops, uv, nor, 1, move)
        data = bpy.data.meshes.new(f"{tree}_LOD{level}")
        data.from_pydata([tuple(v) for v in V], [], F)
        layer = data.uv_layers.new(name="UVMap")
        layer.uv.foreach_set("vector", np.array(U).ravel())
        data.polygons.foreach_set("material_index", M)
        data.polygons.foreach_set("use_smooth", [True] * len(F))
        for n in (wnames[wood], names[leaf]):
            data.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
        data.normals_split_custom_set([tuple(n) for n in N])
        new = bpy.data.objects.new(f"{tree}_LOD{level}", data)
        bpy.context.scene.collection.objects.link(new)
        old.name = "old"
        bpy.data.objects.remove(old)
        new.name = f"{tree}_LOD{level}"
        made.append(new)
    for o in bpy.data.objects:
        o.select_set(o in made)
    made[0].name = f"{tree}_LOD0"
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{tree}.fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", add_leaf_bones=False, bake_anim=False)
    print("OUT", tree, len(cards), "leaves", {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in made}, [round(v, 2) for o in made for v in o.dimensions])
