"""Shared geometry, embedded PBR maps and headless delivery."""
import json
import math
import random
import struct
import tempfile
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector

try:
    import numpy as np
except ImportError:
    np = None

BASE = Path(__file__).resolve().parent
TILE_SIZE = 4.0
FLOOR_THICKNESS = .30
WALL_HEIGHT = 4.50
WALL_THICKNESS = .50
FLOOR_TO_FLOOR = WALL_HEIGHT + FLOOR_THICKNESS
DOOR_OPENING_WIDTH = 2.40
DOOR_OPENING_HEIGHT = 3.20
INCLUDE_GODOT_COLLISION_SUFFIX = True

FLOOR, WALL, TRIM = "stone_floor", "stone_wall", "stone_trim"
IRON, WOOD, GOLD = "dark_iron", "dark_wood", "aged_gold"
RUNE = "Mat_RuneIndicator"
# RGB bytes, roughness, metallic
PALETTE = {
    FLOOR: ((95, 99, 115), .80, 0),
    WALL: ((80, 84, 101), .85, 0),
    TRIM: ((116, 119, 134), .71, 0),
    IRON: ((61, 65, 78), .45, .82),
    WOOD: ((90, 50, 34), .68, 0),
    GOLD: ((193, 136, 62), .39, .78),
}
rng = random.Random()


def field(kind, u, v, sin):
    # Integer frequencies keep both axes periodic even after domain warping.
    rand = random.Random(kind)
    x = math.tau*u
    y = math.tau*v
    a = x + .19*sin(2*y+x) + .07*sin(5*y-3*x)
    b = y + .23*sin(x-y) + .05*sin(7*x+3*y)
    h = 0
    for freq, weight in ((3, .42), (9, .23), (22, .15), (52, .10), (95, .07)):
        for _ in range(5):
            i = rand.randint(1, freq)
            j = rand.randint(-freq, freq)
            h += weight * sin(i*a+j*b+rand.random()*6) / 2.5
    if kind == WOOD:
        grain = 21*x + 1.7*sin(4*x+y) + .6*sin(7*x-2*y) + h
        h = .65*h + .25*sin(grain) - .44*abs(sin(2*grain))**12
    elif kind in (FLOOR, WALL, TRIM):
        h -= .17*(1-abs(sin(a+2*b+3*h)))**8
    return h


def maps(kind):
    color, rough, metal = PALETTE[kind]
    n = 256 if np is not None else 128
    if np is not None:
        v, u = np.indices((n, n))/n
        h = field(kind, u, v, np.sin)
        dx, dy = (np.roll(h, 1, axis)-np.roll(h, -1, axis) for axis in (1, 0))
        length = np.sqrt(1+dx*dx+dy*dy)
        one = np.ones_like(h)
        def rgba(*channels):
            return np.stack((*channels, one), axis=-1).clip(0, 1).astype('f').ravel()
        return (rgba(*(c/255*(1+.54*h) for c in color)),
                rgba(*([rough-.15*h]*3)),
                rgba(.5+.5*dx/length, .5+.5*dy/length, .5+.5/length)), n
    h = [[field(kind, x/n, y/n, math.sin) for x in range(n)] for y in range(n)]
    rgb, r, normal = [], [], []
    for y, row in enumerate(h):
        for x, value in enumerate(row):
            dx = row[x-1]-row[(x+1)%n]
            dy = h[y-1][x]-h[(y+1)%n][x]
            k = .5/math.sqrt(1+dx*dx+dy*dy)
            rgb.extend([min(1, max(0, c/255*(1+.54*value))) for c in color]+[1])
            r.extend([min(1, max(0, rough-.15*value))]*3+[1])
            normal.extend((.5+k*dx, .5+k*dy, .5+k, 1))
    return (rgb, r, normal), n


def material(kind):
    if kind in bpy.data.materials:
        return bpy.data.materials[kind]
    mat = bpy.data.materials.new(kind)
    mat.use_nodes = True
    tree = mat.node_tree
    bs = next(node for node in tree.nodes if node.type == 'BSDF_PRINCIPLED')

    def socket(*names):
        return next((bs.inputs[s] for s in names if s in bs.inputs), None)

    def set_value(value, *names):
        target = socket(*names)
        if target is not None:
            target.default_value = value

    set_value(.37, "Specular IOR Level", "Specular")
    if kind == RUNE:
        set_value((.9, .17, .01, 1), "Base Color")
        set_value((1, .095, .006, 1), "Emission Color", "Emission")
        set_value(2.5, "Emission Strength")
        return mat
    set_value(PALETTE[kind][2], "Metallic")
    buffers, n = maps(kind)
    for index, (channel, pixels) in enumerate(zip(("Base Color", "Roughness", "Normal"), buffers)):
        img = bpy.data.images.new(kind+"_"+channel, width=n, height=n, alpha=False)
        img.colorspace_settings.name = 'Non-Color' if index else 'sRGB'
        img.pixels.foreach_set(pixels)
        img.update()
        img.pack()
        tex = tree.nodes.new('ShaderNodeTexImage')
        tex.image = img
        tex.location = (-850, 300-350*index)
        output = tex.outputs["Color"]
        if channel == "Normal":
            normal = tree.nodes.new('ShaderNodeNormalMap')
            normal.location = (-490, -400)
            tree.links.new(output, normal.inputs["Color"])
            output = normal.outputs["Normal"]
        if socket(channel) is not None:
            tree.links.new(output, socket(channel))
    return mat


class Parts:
    """Batch masonry into one mesh per logical node. Coordinates are local."""
    def __init__(self, name, pivot=(0, 0, 0), parent=None):
        mesh = bpy.data.meshes.new(name)
        self.obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(self.obj)
        self.obj.parent = parent
        self.obj.location = pivot
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def solid(self, points, faces, kind, bevel=0):
        bm = bmesh.new()
        verts = [bm.verts.new(p) for p in points]
        for indices in faces:
            bm.faces.new([verts[i] for i in indices])
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        if bevel:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel,
                            segments=1, affect='EDGES', clamp_overlap=True)
        bm.normal_update()
        slots = self.obj.data.materials
        if kind and slots.find(kind) < 0:
            slots.append(material(kind))
        slot = slots.find(kind) if kind else 0
        lookup = {v: self.bm.verts.new(v.co) for v in bm.verts}
        du, dv = rng.random(), rng.random()
        for f in bm.faces:
            face = self.bm.faces.new([lookup[v] for v in f.verts])
            face.material_index = slot
            if kind:
                up = Vector((0, 0, 1)) if abs(f.normal.z) < .85 else Vector((0, 1, 0))
                u = up.cross(f.normal).normalized()
                v = f.normal.cross(u)
                for loop in face.loops:
                    p = loop.vert.co
                    loop[self.uv].uv = (p.dot(u)/1.65+du, p.dot(v)/1.65+dv)
        bm.free()

    def prism(self, polygon, depth, kind=TRIM, bevel=.012, y=0):
        # Polygon in XZ, extruded along Y
        n = len(polygon)
        points = [(x, y+d, z) for d in (-depth/2, depth/2) for x, z in polygon]
        faces = [list(range(n)), list(range(n, 2*n))]
        faces += [(i, (i+1)%n, n+(i+1)%n, n+i) for i in range(n)]
        self.solid(points, faces, kind, bevel)

    def box(self, center, size, kind=TRIM, bevel=.015, swap=False, rise=0, tilt=0):
        # rise along local X, tilt shears the top along X
        x, y, z = center
        w, d, h = size
        assert min(size) > 0
        points = []
        for k in (-.5, .5):
            for i, j in ((-.5,-.5), (.5,-.5), (.5,.5), (-.5,.5)):
                a, b = i*w+k*tilt, j*d
                if swap:
                    a, b = b, a
                points.append((x+a, y+b, z+k*h+i*rise))
        self.solid(points, [(0,1,2,3), (4,5,6,7), (0,1,5,4), (1,2,6,5),
                            (2,3,7,6), (3,0,4,7)], kind, bevel)

    def finish(self):
        bmesh.ops.recalc_face_normals(self.bm, faces=list(self.bm.faces))
        self.bm.to_mesh(self.obj.data)
        self.bm.free()
        self.obj.data.update()
        return self.obj


def collider(name, center, size, parent=None, **kwargs):
    if INCLUDE_GODOT_COLLISION_SUFFIX:
        part = Parts(name+"-colonly", center, parent)
        part.box((0, 0, 0), size, None, 0, **kwargs)
        obj = part.finish()
        obj.hide_render = True
        obj.display_type = 'WIRE'


def tiles(part, center, width, depth, rows):
    x, y, top = center
    part.box((x, y, top-.21), (width, depth, FLOOR_THICKNESS-.12), WALL, .008)
    for j in range(rows):
        d = depth/rows
        count = rng.choice((rows, rows+1))
        edges = [0]+[(i+rng.uniform(-.27, .27))*width/count for i in range(1, count)]+[width]
        for a, b in zip(edges, edges[1:]):
            drop = 0 if j == 0 and a == 0 else rng.uniform(0, .014)
            part.box((x+(a+b-width)/2, y+(j+.5)*d-depth/2, top-(.14+drop)/2),
                     (b-a-.024, d-.024, .14-drop), FLOOR, .012)


def masonry(part, start, end, swap=False):
    def block(a, b, low, high, depth, kind=TRIM, bevel=.014):
        mid = (a+b)/2
        part.box((0 if swap else mid, mid if swap else 0, (low+high)/2),
                 (b-a, depth, high-low), kind, bevel, swap)

    # Recess the grout behind the pilasters, including the exposed end caps.
    block(start+.035, end-.035, .65, 4.1, .29, WALL, 0)
    for low, high, depth in [(0,.18,.5), (.18,.53,.46), (.53,.65,.49),
                             (1.81,1.94,.445), (4.1,4.2,.445),
                             (4.2,4.35,.47), (4.35,4.5,.5)]:
        edge = .35 if start == .28 and (low == 0 or high == WALL_HEIGHT) else start
        block(edge, end, low, high, depth)
    for low, high, count in ((.65,1.81,3), (1.94,4.1,5)):
        h = (high-low)/count
        for row in range(count):
            a = start
            while a < end:
                b = a+rng.uniform(.67, 1.01)
                if row%2 and a == start:
                    b = a+.41
                if b > end-.32:
                    b = end
                block(a+.007, b-.007, low+h*row+.009, low+h*(row+1)-.009,
                      rng.uniform(.35,.406), WALL, .018)
                a = b
    for x in (start+.12, end-.12):
        if abs(abs(x)-1.88) < .001:
            for low, high in ((.65,.79),(.79,1.81),(1.94,3.94),(3.94,4.1)):
                block(x-.12,x+.12,low,high,.496 if high-low < .2 else .462)


def export(path, objects):
    options = dict(filepath=str(path), export_format='GLB', export_yup=True,
                   export_image_format='AUTO', export_materials='EXPORT',
                   export_tangents=True, export_animations=False,
                   use_renderable=False, use_visible=False)
    operator = bpy.ops.export_scene.gltf
    supported = operator.get_rna_type().properties.keys()
    result = operator(**{k: v for k, v in options.items() if k in supported})
    assert 'FINISHED' in result
    with path.open('rb') as stream:
        magic, version, size, length, chunk = struct.unpack('<4s4I', stream.read(20))
        assert magic == b'glTF' and version == 2 and size == path.stat().st_size
        data = json.loads(stream.read(length))
    nodes = data['nodes']
    names = [node['name'] for node in nodes]
    assert set(names) == {o.name for o in objects}, names
    for o in objects:
        node = nodes[names.index(o.name)]
        assert node.get("scale", [1,1,1]) == [1,1,1]
        if o.parent:
            assert names.index(o.name) in nodes[names.index(o.parent.name)]['children']
        if o.hide_render:
            assert all('material' not in p for p in data['meshes'][node['mesh']]['primitives'])
    assert all('bufferView' in image for image in data['images'])
    for mat in data['materials']:
        if mat['name'] in PALETTE:
            pbr = mat['pbrMetallicRoughness']
            assert 'baseColorTexture' in pbr and 'metallicRoughnessTexture' in pbr
            assert 'normalTexture' in mat
    return ", ".join(o.name + (" < "+o.parent.name if o.parent else "") for o in objects)


def preview(path, points, view):
    scene = bpy.context.scene
    render = scene.render
    scene.view_settings.exposure = -1.15
    render.resolution_x, render.resolution_y, render.resolution_percentage = 1280, 720, 100
    render.image_settings.file_format = 'PNG'
    render.filepath = str(path)
    scene.world = bpy.data.worlds.new("Midnight")
    scene.world.color = (.034, .04, .071)
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    direction = Vector(view).normalized()
    q = (-direction).to_track_quat('-Z', 'Y')
    cam.rotation_euler = q.to_euler()
    lo, hi = bounds([q.inverted() @ p for p in points])
    target = q @ ((lo+hi)/2)
    cam.location = target+direction*24
    cam.data.ortho_scale = 1.17*max(hi.x-lo.x, (hi.y-lo.y)*16/9)
    bpy.ops.mesh.primitive_plane_add(size=120, location=(0,0,min(p.z for p in points)-.002))
    ground = bpy.data.materials.new("Studio")
    ground.diffuse_color = (.025,.03,.052,1)
    bpy.context.object.data.materials.append(ground)
    for offset, power, color in [((-4,-4,6), 1650, (1,.66,.41)),
                                 ((4,-3,3), 950, (.49,.62,1)),
                                 ((1,4,5), 2350, (.42,.39,1))]:
        lamp = Vector(offset)
        if view[1] > 0:
            lamp.y *= -1
        bpy.ops.object.light_add(type='AREA', location=target+lamp)
        light = bpy.context.object
        light.rotation_euler = (-lamp).to_track_quat('-Z','Y').to_euler()
        light.data.energy, light.data.color, light.data.size = power, color, 4
    for engine in ('CYCLES','BLENDER_EEVEE_NEXT','BLENDER_EEVEE'):
        try:
            render.engine = engine
            if engine == 'CYCLES':
                scene.cycles.device = 'CPU'
                scene.cycles.samples = 6
                scene.cycles.max_bounces = 2
                scene.cycles.use_denoising = True
            if 'FINISHED' in bpy.ops.render.render(write_still=True):
                assert struct.unpack('>II', path.read_bytes()[16:24]) == (1280,720)
                return
        except (TypeError, RuntimeError) as error:
            print(engine, error)
    raise RuntimeError("Render gagal")


def bounds(points):
    return tuple(Vector([fn(p[i] for p in points) for i in range(3)]) for fn in (min,max))


def build(name, generate, view):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    rng.seed(name)
    generate()
    bpy.context.view_layer.update()
    objects = list(bpy.context.scene.objects)
    visible = [o for o in objects if not o.hide_render]
    points = [o.matrix_world @ v.co for o in visible for v in o.data.vertices]
    lo, hi = bounds(points)
    triangles = sum(len(o.data.loop_triangles) for o in visible)
    glb = BASE/'exports'/(name+'.glb')
    png = BASE/'previews'/(name+'.png')
    for path in (glb,png):
        path.parent.mkdir(exist_ok=True)
    nodes = export(glb, objects)
    # Publish only complete renders, even when rebuilding an existing asset.
    with tempfile.TemporaryDirectory(dir=png.parent) as staging:
        pending = Path(staging)/png.name
        preview(pending, points, view)
        pending.replace(png)
    summary = (f"{name}: {len(points)} vertices, {triangles} triangles, "
               f"W/D/H {tuple(round(v,3) for v in hi-lo)} m, "
               f"GLB {glb.stat().st_size} B, PNG {png.stat().st_size} B\n  {nodes}")
    print(summary, flush=True)
    return summary
