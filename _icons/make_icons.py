import bpy, bmesh, math, os, sys
from mathutils import Vector

OUT = os.path.dirname(os.path.abspath(__file__))
sc = bpy.data.scenes.new("ThiefIconsTmp")
created_obj = []

def hexc(h):
    h = h.lstrip('#')
    r, g, b = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    f = lambda c: c ** 2.2
    return (f(r), f(g), f(b), 1)

def mat(name, hexcol, metal=0.0, rough=0.55):
    m = bpy.data.materials.new("TI_" + name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = hexc(hexcol)
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough
    return m

LEATHER = mat("leather", "#6e4b2d", 0, .6)
TAN = mat("tan", "#9a7448", 0, .65)
DARKL = mat("darkl", "#3a2718", 0, .6)
STEEL = mat("steel", "#a4a9ae", .8, .35)
BRASS = mat("brass", "#b8913a", .9, .35)
BLACK = mat("black", "#1c1c20", 0, .45)
CHAR = mat("char", "#3a3e44", 0, .7)
CHAR2 = mat("char2", "#50555c", 0, .7)
RED = mat("red", "#a8322b", 0, .5)
CANVAS = mat("canvas", "#4d5d6b", 0, .85)
CREAM = mat("cream", "#d3caaf", 0, .7)
LACE = mat("lace", "#e0dccf", 0, .8)
DARKIN = mat("darkin", "#14161a", 0, .9)

def box(sx, sy, sz):
    def f(bm):
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    return f
def cyl(r, h, seg=24):
    def f(bm):
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=h)
    return f
def sph(rx, ry, rz):
    def f(bm):
        bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=14, radius=1.0)
        bmesh.ops.scale(bm, vec=(rx, ry, rz), verts=bm.verts)
    return f

def mk(name, builder, loc, rot=(0, 0, 0), m=None, bevel=0.0, smooth=True):
    bm = bmesh.new(); builder(bm)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = [math.radians(a) for a in rot]
    if m: me.materials.append(m)
    if smooth:
        for p in me.polygons: p.use_smooth = True
    if bevel:
        b = ob.modifiers.new("b", 'BEVEL'); b.width = bevel; b.segments = 4; b.limit_method = 'NONE'
    created_obj.append(ob)
    return ob

def item_set():
    mk("wallet", box(2.0, 1.3, .12), (0, 0, .06), m=LEATHER, bevel=.04)
    for i, a in enumerate((-16, -8, 0, 8, 16)):
        x0 = -0.62 + i * 0.31
        d = Vector((math.sin(math.radians(-a)), math.cos(math.radians(-a)), 0))
        base = Vector((x0, 0.05, 0))
        c = base + d * 0.7
        mk("pick%d" % i, box(.06, 1.4, .04), (c.x, c.y, .15), rot=(0, 0, a), m=STEEL, smooth=False)
        tip = base + d * 1.4
        mk("hook%d" % i, box(.16, .05, .04), (tip.x + .05, tip.y, .15), rot=(0, 0, a), m=STEEL, smooth=False)
        mk("grip%d" % i, box(.1, .34, .06), (base.x + d.x * .2, base.y + d.y * .2, .17), rot=(0, 0, a), m=DARKL, bevel=.02)
    mk("pocket", box(2.0, .75, .1), (0, -.28, .17), m=TAN, bevel=.04)
    mk("strap", box(2.04, .17, .07), (0, -.3, .24), m=DARKL, bevel=.02)
    mk("buckle", box(.26, .28, .08), (.62, -.3, .27), m=BRASS, bevel=.02)
    mk("buckle_in", box(.12, .14, .09), (.62, -.3, .28), m=DARKL, smooth=False)

def item_master():
    mk("case", box(1.9, 1.25, .46), (0, 0, .23), m=BLACK, bevel=.06)
    mk("band", box(1.94, .06, .48), (0, -.05, .24), m=CHAR, bevel=.01)
    for sx in (-1, 1):
        for sy in (-1, 1):
            mk("corner", box(.22, .22, .5), (sx * .86, sy * .52, .25), m=BRASS, bevel=.03)
    mk("clasp", box(.26, .09, .14), (0, -.64, .34), m=BRASS, bevel=.02)
    mk("hinge1", box(.2, .08, .1), (-.55, .64, .34), m=BRASS, bevel=.02)
    mk("hinge2", box(.2, .08, .1), (.55, .64, .34), m=BRASS, bevel=.02)
    mk("pick", cyl(.045, 1.7), (.0, .0, .56), rot=(0, 90, 18), m=BRASS)
    mk("pickhook", box(.05, .2, .06), (.77, .26, .56), rot=(0, 0, 18), m=BRASS, smooth=False)
    mk("pickhandle", cyl(.09, .4), (-.74, -.24, .56), rot=(0, 90, 18), m=RED)

def item_cutters():
    pv = Vector((0, 0, 0)); z = .16
    for th, jth in ((168, -14), (-168, 14)):
        d = Vector((math.cos(math.radians(th)), math.sin(math.radians(th)), 0))
        c = pv + d * 1.0
        mk("bar", cyl(.065, 2.0), (c.x, c.y, z), rot=(0, 90, th), m=STEEL)
        g = pv + d * 1.45
        mk("grip", cyl(.12, 1.1), (g.x, g.y, z), rot=(0, 90, th), m=RED)
        for e in (-1, 1):
            ge = g + d * e * .55
            mk("gripcap", sph(.12, .12, .12), (ge.x, ge.y, z), m=RED)
        jd = Vector((math.cos(math.radians(jth)), math.sin(math.radians(jth)), 0))
        jc = pv + jd * .42
        mk("jaw", box(.85, .2, .2), (jc.x, jc.y, z), rot=(0, 0, jth), m=STEEL, bevel=.04)
        jt = pv + jd * .88
        mk("jawtip", box(.3, .12, .2), (jt.x + .05, jt.y + (.04 if jth < 0 else -.04), z), rot=(0, 0, jth + (-14 if jth < 0 else 14)), m=STEEL, bevel=.02)
    mk("pivot", cyl(.17, .36), (0, 0, z), m=CHAR2)
    mk("pivotcap", cyl(.09, .42), (0, 0, z), m=BRASS)

def item_bag():
    mk("body", box(1.3, .72, 1.1), (0, 0, .55), m=CHAR, bevel=.13)
    mk("flap", box(1.34, .8, .14), (0, 0, 1.08), m=CHAR2, bevel=.06)
    mk("flapfront", box(1.34, .12, .62), (0, -.38, .82), m=CHAR2, bevel=.05)
    mk("pocket", box(1.0, .14, .42), (0, -.42, .3), m=CHAR2, bevel=.05)
    mk("buckle", box(.2, .07, .2), (0, -.47, .62), m=BRASS, bevel=.02)
    mk("strapv", box(.14, .06, .5), (0, -.45, .8), m=BLACK, bevel=.015)
    mk("sidep", box(.14, .42, .5), (.7, 0, .4), m=CHAR2, bevel=.05)
    mk("hp1", box(.1, .1, .22), (-.3, 0, 1.22), m=BLACK, bevel=.02)
    mk("hp2", box(.1, .1, .22), (.3, 0, 1.22), m=BLACK, bevel=.02)
    mk("handle", box(.7, .09, .09), (0, 0, 1.33), m=BLACK, bevel=.03)

def item_gloves():
    mk("palm", box(.95, 1.0, .2), (0, 0, .1), m=BLACK, bevel=.07)
    lens = (.62, .72, .66, .5)
    for i, (x, L, phi) in enumerate(zip((-.34, -.115, .115, .34), lens, (7, 2, -2, -7))):
        base = Vector((x, .42, 0))
        d = Vector((-math.sin(math.radians(phi)), math.cos(math.radians(phi)), 0))
        c = base + d * (L / 2)
        mk("f%d" % i, cyl(.1, L), (c.x, c.y, .1), rot=(-90, 0, phi), m=BLACK)
        t = base + d * L
        mk("ft%d" % i, sph(.1, .1, .1), (t.x, t.y, .1), m=BLACK)
        mk("kn%d" % i, box(.16, .05, .05), (x, .3, .21), m=CHAR, bevel=.015)
    base = Vector((.4, -.05, 0)); phi = -52
    d = Vector((-math.sin(math.radians(phi)), math.cos(math.radians(phi)), 0))
    c = base + d * .3
    mk("thumb", cyl(.12, .6), (c.x, c.y, .1), rot=(-90, 0, phi), m=BLACK)
    t = base + d * .6
    mk("thumbt", sph(.12, .12, .12), (t.x, t.y, .1), m=BLACK)
    mk("cuff", box(1.02, .34, .26), (0, -.67, .13), m=DARKL, bevel=.06)
    mk("cuffstrap", box(1.04, .08, .28), (0, -.62, .14), m=BRASS, bevel=.015)

def item_shoes():
    mk("sole", box(2.1, .82, .14), (0, 0, .07), m=CREAM, bevel=.06)
    mk("body", sph(1.05, .4, .42), (.1, 0, .36), m=CANVAS)
    mk("heel", box(.7, .62, .72), (-.58, 0, .5), m=CANVAS, bevel=.2)
    mk("toecap", sph(.34, .4, .22), (.88, 0, .22), m=CREAM)
    mk("collar", sph(.3, .24, .08), (-.58, 0, .86), m=DARKIN)
    mk("tongue", box(.34, .3, .1), (-.12, 0, .8), rot=(0, -22, 0), m=CANVAS, bevel=.03)
    for i, x in enumerate((.1, .32, .54)):
        zt = .36 + .42 * math.sqrt(max(0, 1 - ((x - .1) / 1.05) ** 2))
        mk("lace%d" % i, box(.07, .4, .05), (x, 0, zt + .01), rot=(0, -12 * (1 + i * .6), 0), m=LACE, bevel=.012)
    mk("stripe", box(.9, .02, .08), (.0, -.395, .3), m=LACE, smooth=False)

ITEMS = {"Set": item_set, "Master": item_master, "Cutters": item_cutters,
         "Bag": item_bag, "Gloves": item_gloves, "Shoes": item_shoes}

cam = bpy.data.cameras.new("tic"); cam.type = 'ORTHO'; cam.ortho_scale = 3.1
co = bpy.data.objects.new("tic", cam); sc.collection.objects.link(co); sc.camera = co
co.location = (3.4, -3.4, 3.2)
tgt = Vector((0, 0, .45))
co.rotation_euler = (tgt - Vector(co.location)).to_track_quat('-Z', 'Y').to_euler()

sun = bpy.data.lights.new("tis", 'SUN'); sun.energy = 3.2; sun.angle = math.radians(12)
so = bpy.data.objects.new("tis", sun); sc.collection.objects.link(so)
so.rotation_euler = (math.radians(48), math.radians(8), math.radians(35))

w = bpy.data.worlds.new("tiw"); w.use_nodes = True
bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (.62, .62, .66, 1); bg.inputs[1].default_value = 1.0
sc.world = w

r = sc.render
engine = None
for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT', 'CYCLES'):
    try:
        r.engine = eng; engine = eng; break
    except Exception:
        pass
if os.environ.get("TI_CYCLES"):
    r.engine = 'CYCLES'; sc.cycles.samples = 48; engine = 'CYCLES'
r.resolution_x = 512; r.resolution_y = 512; r.resolution_percentage = 100
r.film_transparent = True
r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA'
try: sc.view_settings.view_transform = 'Standard'
except Exception: pass

print("ENGINE", engine)
for name, fn in ITEMS.items():
    start = len(created_obj)
    try:
        cam.ortho_scale = 3.9 if name == "Cutters" else 3.1
        tg = Vector((-.5, 0, .3)) if name == "Cutters" else Vector((0, 0, .45))
        co.rotation_euler = (tg - Vector(co.location)).to_track_quat('-Z', 'Y').to_euler()
        fn()
        r.filepath = os.path.join(OUT, name + ".png")
        bpy.ops.render.render(write_still=True, scene=sc.name)
        print("DONE", name)
    except Exception as e:
        print("ERR", name, repr(e))
    for ob in created_obj[start:]:
        bpy.data.objects.remove(ob, do_unlink=True)
    del created_obj[start:]
print("ALLDONE")
