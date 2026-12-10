"""
Procedural model generator for Tactical Strike (Unity 6).

Builds low-poly FBX models in Blender (headless) matching the conventions of
the existing Assets/Resources/Models/AssaultRifle.fbx:

  * Blender space: +Y = muzzle / forward, +Z = up, +X = right side
  * Root empty at the weapon origin, named e.g. "Pistol_Root"
  * Magazine mesh named exactly "Magazine" (Unity animates its local position
    during reload), optional "Muzzle_Point" empty at the barrel tip
  * FBX exported with Blender defaults (axis_forward='-Z', axis_up='Y'),
    which round-trips the existing rifle FBX unchanged

Run:
    blender --background --python tools/blender/generate_models.py

Outputs:
    Assets/Resources/Models/TacticalPistol.fbx
    Assets/Resources/Models/CombatShotgun.fbx
    Assets/Resources/Models/FragGrenade.fbx
    tools/blender/<Model>.blend (sources)
"""

import math
import os

import bpy

# --------------------------------------------------------------------------
# Paths
# --------------------------------------------------------------------------

try:
    SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
except NameError:
    SCRIPT_DIR = os.getcwd()

REPO_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
FBX_OUT_DIR = os.path.join(REPO_ROOT, "Assets", "Resources", "Models")
BLEND_OUT_DIR = SCRIPT_DIR

# --------------------------------------------------------------------------
# Helpers
# --------------------------------------------------------------------------


def deg(*angles):
    return tuple(math.radians(a) for a in angles)


def make_material(name, color, metallic=0.0, roughness=0.5, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = None
    for node in mat.node_tree.nodes:
        if node.type == 'BSDF_PRINCIPLED':
            bsdf = node
            break
    if bsdf is None:
        bsdf = mat.node_tree.nodes.new('BSDF_PRINCIPLED')

    def set_input(node, names, value):
        for key in names:
            if key in node.inputs:
                node.inputs[key].default_value = value
                return

    set_input(bsdf, ("Base Color",), (*color, 1.0))
    set_input(bsdf, ("Metallic",), metallic)
    set_input(bsdf, ("Roughness",), roughness)
    if emission is not None:
        set_input(bsdf, ("Emission Color", "Emission"), (*emission, 1.0))
        set_input(bsdf, ("Emission Strength",), emission_strength)
    return mat


def finish(obj, bevel=0.0, smooth=False):
    """Bake scale/rotation into the mesh, then optionally bevel / smooth."""
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if bevel > 0.0:
        mod = obj.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if smooth:
        try:
            bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35.0))
        except Exception:
            for poly in obj.data.polygons:
                poly.use_smooth = True
    return obj


def box(name, loc, dims, mat, rot=(0.0, 0.0, 0.0), bevel=None):
    bpy.ops.mesh.primitive_cube_add(location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.dimensions = dims
    obj.rotation_euler = deg(*rot)
    if mat is not None:
        obj.data.materials.append(mat)
    if bevel is None:
        bevel = min(0.012, min(dims) * 0.22)
    if bevel > 0.0:
        finish(obj, bevel=bevel)
    else:
        finish(obj)
    return obj


def cylinder(name, loc, radius, depth, mat, rot=(0.0, 0.0, 0.0), vertices=24):
    bpy.ops.mesh.primitive_cylinder_add(
        radius=radius, depth=depth, vertices=vertices,
        location=loc, rotation=deg(*rot))
    obj = bpy.context.active_object
    obj.name = name
    if mat is not None:
        obj.data.materials.append(mat)
    finish(obj, smooth=True)
    return obj


def sphere(name, loc, scale, mat, segments=32, rings=16):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=1.0,
        location=loc, scale=scale)
    obj = bpy.context.active_object
    obj.name = name
    if mat is not None:
        obj.data.materials.append(mat)
    finish(obj, smooth=True)
    return obj


def torus(name, loc, major_radius, minor_radius, mat, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_radius, minor_radius=minor_radius,
        major_segments=32, minor_segments=10,
        location=loc, rotation=deg(*rot))
    obj = bpy.context.active_object
    obj.name = name
    if mat is not None:
        obj.data.materials.append(mat)
    finish(obj, smooth=True)
    return obj


def empty(name, loc):
    bpy.ops.object.empty_add(type='PLAIN_AXES', location=loc)
    obj = bpy.context.active_object
    obj.name = name
    return obj


def parent_keep(child, parent):
    bpy.ops.object.select_all(action='DESELECT')
    child.select_set(True)
    parent.select_set(True)
    bpy.context.view_layer.objects.active = parent
    bpy.ops.object.parent_set(type='OBJECT', keep_transform=True)


def build_root(root_name, objects, magazine_child=None):
    """Parent everything under a fresh root empty at the origin."""
    root = empty(root_name, (0.0, 0.0, 0.0))
    for obj in objects:
        if obj is not root:
            parent_keep(obj, root)
    if magazine_child is not None:
        magazine, child = magazine_child
        parent_keep(child, magazine)
    return root


def export_model(root, file_stem):
    blend_path = os.path.join(BLEND_OUT_DIR, file_stem + ".blend")
    fbx_path = os.path.join(FBX_OUT_DIR, file_stem + ".fbx")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)

    bpy.ops.object.select_all(action='SELECT')
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        apply_unit_scale=True,
        global_scale=1.0,
        axis_forward='-Z',
        axis_up='Y',
        object_types={'EMPTY', 'MESH'},
        use_mesh_modifiers=True,
        bake_anim=False,
        embed_textures=False,
    )
    print(f"EXPORTED {file_stem}: {fbx_path}")
    return fbx_path


def fresh_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# --------------------------------------------------------------------------
# Shared palette (linear values, matching the game's material colours)
# --------------------------------------------------------------------------


def palette():
    return {
        "gunmetal": make_material("Gunmetal", (0.045, 0.05, 0.055), 0.85, 0.38),
        "polymer": make_material("PolymerBlack", (0.018, 0.02, 0.022), 0.10, 0.65),
        "steel": make_material("SteelLight", (0.32, 0.35, 0.38), 0.90, 0.30),
        "darksteel": make_material("DarkSteel", (0.03, 0.033, 0.036), 0.80, 0.45),
        "accent": make_material("AccentOrange", (0.90, 0.32, 0.04), 0.20, 0.45),
        "olive": make_material("OliveDrab", (0.070, 0.100, 0.055), 0.35, 0.55),
        "brass": make_material("Brass", (0.55, 0.35, 0.08), 1.00, 0.35),
        "sight": make_material("SightGlass", (0.10, 0.90, 0.95), 0.0, 0.20,
                               emission=(0.05, 0.50, 0.55), emission_strength=2.0),
        "bore": make_material("BoreBlack", (0.004, 0.004, 0.004), 0.20, 0.80),
    }


# --------------------------------------------------------------------------
# Tactical pistol  (weapon slot 1)
# --------------------------------------------------------------------------


def build_pistol(m):
    g, p, s = m["gunmetal"], m["polymer"], m["steel"]
    parts = []

    # Slide and top rib
    parts.append(box("Slide", (0.0, 0.05, 0.075), (0.062, 0.44, 0.075), g, bevel=0.010))
    parts.append(box("Slide_TopRib", (0.0, 0.04, 0.118), (0.024, 0.34, 0.018), m["darksteel"], bevel=0.004))
    parts.append(box("EjectionPort", (0.033, 0.10, 0.080), (0.004, 0.09, 0.030), p, bevel=0.0))
    for i, y in enumerate((-0.08, -0.115, -0.15)):
        parts.append(box(f"SlideSerration_L{i}", (-0.033, y, 0.075), (0.004, 0.012, 0.050), s, bevel=0.0))
        parts.append(box(f"SlideSerration_R{i}", (0.033, y, 0.075), (0.004, 0.012, 0.050), s, bevel=0.0))

    # Barrel + muzzle bore (axis Y)
    parts.append(cylinder("Barrel", (0.0, 0.295, 0.075), 0.016, 0.09, s, rot=(90, 0, 0)))
    parts.append(cylinder("Muzzle_Bore", (0.0, 0.342, 0.075), 0.009, 0.012, m["bore"], rot=(90, 0, 0)))

    # Sights
    parts.append(box("FrontSight", (0.0, 0.24, 0.140), (0.014, 0.018, 0.045), g, bevel=0.003))
    parts.append(box("FrontSight_Dot", (0.0, 0.24, 0.158), (0.008, 0.006, 0.012), m["sight"], bevel=0.0))
    parts.append(box("RearSight_L", (-0.016, -0.14, 0.140), (0.014, 0.026, 0.040), g, bevel=0.003))
    parts.append(box("RearSight_R", (0.016, -0.14, 0.140), (0.014, 0.026, 0.040), g, bevel=0.003))

    # Frame / dust cover / accessory rail
    parts.append(box("Frame_Receiver", (0.0, 0.0, 0.005), (0.056, 0.36, 0.070), p, bevel=0.010))
    parts.append(box("DustCover", (0.0, 0.16, -0.010), (0.052, 0.16, 0.045), g, bevel=0.008))
    parts.append(box("AccessoryRail", (0.0, 0.17, -0.045), (0.040, 0.14, 0.018), p, bevel=0.004))
    for i, y in enumerate((0.12, 0.17, 0.22)):
        parts.append(box(f"RailSlot{i}", (0.0, y, -0.058), (0.050, 0.012, 0.008), m["darksteel"], bevel=0.0))

    # Trigger guard + trigger
    parts.append(torus("TriggerGuard", (0.0, 0.02, -0.055), 0.038, 0.007, g, rot=(0, 90, 0)))
    parts.append(box("Trigger", (0.0, 0.015, -0.050), (0.012, 0.018, 0.055), s, rot=(-15, 0, 0), bevel=0.003))

    # Grip (tilted back, top toward muzzle) + side panels + screws
    grip_rot = (-18, 0, 0)
    parts.append(box("Grip", (0.0, -0.13, -0.130), (0.058, 0.110, 0.240), p, rot=grip_rot, bevel=0.012))
    parts.append(box("GripPanel_L", (-0.032, -0.13, -0.130), (0.006, 0.085, 0.160), g, rot=grip_rot, bevel=0.003))
    parts.append(box("GripPanel_R", (0.032, -0.13, -0.130), (0.006, 0.085, 0.160), g, rot=grip_rot, bevel=0.003))
    for side in (-1, 1):
        parts.append(cylinder(f"GripScrew_{'L' if side < 0 else 'R'}",
                              (side * 0.036, -0.155, -0.085), 0.008, 0.006, s, rot=(0, 90, 0), vertices=16))
    parts.append(box("Beavertail", (0.0, -0.22, 0.020), (0.045, 0.090, 0.035), p, bevel=0.008))
    parts.append(box("Hammer", (0.0, -0.20, 0.090), (0.030, 0.050, 0.045), g, rot=(20, 0, 0), bevel=0.006))

    # Controls
    parts.append(box("SafetyLever", (0.036, -0.08, 0.040), (0.012, 0.070, 0.020), m["accent"], bevel=0.003))
    parts.append(cylinder("TakedownPin", (0.030, 0.08, 0.020), 0.008, 0.010, s, rot=(0, 90, 0), vertices=16))

    muzzle = empty("Muzzle_Point", (0.0, 0.36, 0.075))
    parts.append(muzzle)

    # Magazine: separate mesh (animated on reload) with a baseplate child
    magazine = box("Magazine", (0.0, -0.165, -0.170), (0.045, 0.080, 0.200), g, rot=grip_rot, bevel=0.006)
    baseplate = box("MagazineBaseplate", (0.0, -0.190, -0.272), (0.056, 0.096, 0.026), p, rot=grip_rot, bevel=0.005)
    parts.append(magazine)

    root = build_root("Pistol_Root", parts, magazine_child=(magazine, baseplate))
    return root


# --------------------------------------------------------------------------
# Combat shotgun  (weapon slot 2) — side-by-side twin barrels, box magazine
# --------------------------------------------------------------------------


def build_shotgun(m):
    g, p, s = m["gunmetal"], m["polymer"], m["steel"]
    parts = []

    # Receiver, top rail, ejection port, pins, accent stripes
    parts.append(box("Receiver_Body", (0.0, -0.05, 0.030), (0.095, 0.42, 0.130), g, bevel=0.015))
    parts.append(box("TopRail", (0.0, -0.02, 0.105), (0.050, 0.30, 0.020), p, bevel=0.004))
    parts.append(box("EjectionPort", (0.049, 0.02, 0.055), (0.004, 0.10, 0.035), p, bevel=0.0))
    parts.append(box("ReceiverStripe_L", (-0.049, -0.05, 0.060), (0.004, 0.18, 0.025), m["accent"], bevel=0.0))
    parts.append(box("ReceiverStripe_R", (0.049, -0.05, 0.060), (0.004, 0.18, 0.025), m["accent"], bevel=0.0))
    for side in (-1, 1):
        parts.append(cylinder(f"ReceiverPin_{'L' if side < 0 else 'R'}",
                              (side * 0.050, -0.16, 0.010), 0.009, 0.008, s, rot=(0, 90, 0), vertices=16))
    parts.append(box("LoadingPort", (0.0, -0.02, -0.045), (0.060, 0.20, 0.030), s, bevel=0.005))

    # Twin barrels (axis Y), rib, bands, muzzle caps + bores
    for side, tag in ((-1, "L"), (1, "R")):
        x = side * 0.038
        parts.append(cylinder(f"Barrel_{tag}", (x, 0.37, 0.065), 0.026, 0.52, g, rot=(90, 0, 0)))
        parts.append(cylinder(f"MuzzleCap_{tag}", (x, 0.635, 0.065), 0.028, 0.030, p, rot=(90, 0, 0)))
        parts.append(cylinder(f"MuzzleBore_{tag}", (x, 0.652, 0.065), 0.014, 0.010, m["bore"], rot=(90, 0, 0)))
        parts.append(cylinder(f"BarrelBand_{tag}", (x, 0.30, 0.065), 0.031, 0.025, m["darksteel"], rot=(90, 0, 0)))
    parts.append(cylinder("FrontBand_L", (-0.038, 0.55, 0.065), 0.031, 0.025, m["accent"], rot=(90, 0, 0)))
    parts.append(cylinder("FrontBand_R", (0.038, 0.55, 0.065), 0.031, 0.025, m["accent"], rot=(90, 0, 0)))
    parts.append(box("BarrelRib", (0.0, 0.37, 0.098), (0.020, 0.50, 0.014), p, bevel=0.003))

    # Heat shield over the barrels with vent slots
    parts.append(box("HeatShield", (0.0, 0.38, 0.105), (0.075, 0.34, 0.016), g, bevel=0.005))
    for i, y in enumerate((0.27, 0.34, 0.41, 0.48)):
        parts.append(box(f"HeatShieldSlot{i}", (0.0, y, 0.114), (0.040, 0.030, 0.004), p, bevel=0.0))

    # Magazine tube + pump forend with grip ribs
    parts.append(cylinder("MagazineTube", (0.0, 0.28, -0.005), 0.022, 0.40, g, rot=(90, 0, 0)))
    parts.append(box("PumpForend", (0.0, 0.24, -0.020), (0.085, 0.22, 0.075), p, bevel=0.020))
    for i, y in enumerate((0.18, 0.24, 0.30)):
        parts.append(box(f"PumpRib{i}", (0.0, y, -0.062), (0.090, 0.018, 0.012), g, bevel=0.003))

    # Charging handle (right side)
    parts.append(cylinder("ChargingHandleShaft", (0.055, -0.02, 0.070), 0.011, 0.05, s, rot=(0, 90, 0), vertices=16))
    parts.append(sphere("ChargingHandleKnob", (0.085, -0.02, 0.070), (0.018, 0.018, 0.018), p, segments=20, rings=12))

    # Stock (drops toward the butt) + recoil pad
    stock_rot = (10, 0, 0)
    parts.append(box("Stock", (0.0, -0.37, -0.010), (0.075, 0.30, 0.110), p, rot=stock_rot, bevel=0.015))
    parts.append(box("Buttpad", (0.0, -0.515, -0.038), (0.082, 0.030, 0.140), m["darksteel"], rot=stock_rot, bevel=0.008))
    parts.append(box("StockPanel_L", (-0.040, -0.37, -0.010), (0.004, 0.20, 0.070), g, rot=stock_rot, bevel=0.002))
    parts.append(box("StockPanel_R", (0.040, -0.37, -0.010), (0.004, 0.20, 0.070), g, rot=stock_rot, bevel=0.002))

    # Pistol grip + trigger group
    grip_rot = (-18, 0, 0)
    parts.append(box("Grip", (0.0, -0.20, -0.130), (0.060, 0.100, 0.200), p, rot=grip_rot, bevel=0.012))
    parts.append(torus("TriggerGuard", (0.0, -0.10, -0.055), 0.032, 0.007, g, rot=(0, 90, 0)))
    parts.append(box("Trigger", (0.0, -0.095, -0.060), (0.012, 0.018, 0.050), s, rot=(-15, 0, 0), bevel=0.003))

    # Sights
    parts.append(box("FrontSight", (0.0, 0.55, 0.130), (0.014, 0.020, 0.050), g, bevel=0.003))
    parts.append(box("FrontSight_Dot", (0.0, 0.55, 0.152), (0.008, 0.006, 0.012), m["sight"], bevel=0.0))
    parts.append(box("RearSightBase", (0.0, -0.18, 0.120), (0.055, 0.030, 0.015), g, bevel=0.003))
    parts.append(box("RearSight_L", (-0.018, -0.18, 0.140), (0.014, 0.026, 0.045), g, bevel=0.003))
    parts.append(box("RearSight_R", (0.018, -0.18, 0.140), (0.014, 0.026, 0.045), g, bevel=0.003))

    muzzle = empty("Muzzle_Point", (0.0, 0.67, 0.065))
    parts.append(muzzle)

    # Box magazine (animated on reload) with baseplate + ammo window, parented to it
    mag_rot = (-8, 0, 0)
    magazine = box("Magazine", (0.0, 0.020, -0.170), (0.070, 0.110, 0.220), g, rot=mag_rot, bevel=0.008)
    baseplate = box("MagazineBaseplate", (0.0, 0.035, -0.285), (0.080, 0.120, 0.030), p, rot=mag_rot, bevel=0.005)
    window = box("MagazineWindow", (0.037, 0.020, -0.170), (0.004, 0.050, 0.120), m["accent"], rot=mag_rot, bevel=0.0)
    parts.append(magazine)

    root = build_root("Shotgun_Root", parts)
    parent_keep(baseplate, magazine)
    parent_keep(window, magazine)
    return root


# --------------------------------------------------------------------------
# Fragmentation grenade  (thrown throwable, ~0.24 m tall incl. fuse)
# --------------------------------------------------------------------------


def build_grenade(m):
    parts = []
    body_z = -0.025

    # Pineapple body (ellipsoid) with segmentation rings
    parts.append(sphere("Grenade_Body", (0.0, 0.0, body_z), (0.062, 0.062, 0.085),
                        m["olive"], segments=32, rings=20))
    parts.append(torus("BodyRing_Top", (0.0, 0.0, body_z + 0.050), 0.048, 0.0075, m["darksteel"]))
    parts.append(torus("BodyRing_Mid", (0.0, 0.0, body_z), 0.060, 0.0075, m["accent"]))
    parts.append(torus("BodyRing_Bottom", (0.0, 0.0, body_z - 0.050), 0.048, 0.0075, m["darksteel"]))
    parts.append(cylinder("BaseCap", (0.0, 0.0, -0.108), 0.040, 0.012, m["darksteel"], vertices=24))

    # Neck + fuse head
    parts.append(cylinder("Neck", (0.0, 0.0, 0.075), 0.026, 0.035, m["darksteel"], vertices=24))
    parts.append(cylinder("FuseHead", (0.0, 0.0, 0.105), 0.020, 0.030, m["steel"], vertices=24))
    parts.append(sphere("FuseCap", (0.0, 0.0, 0.122), (0.018, 0.018, 0.011), m["steel"], segments=20, rings=12))
    parts.append(box("Striker", (0.0, 0.025, 0.095), (0.020, 0.015, 0.040), m["steel"], rot=(20, 0, 0), bevel=0.003))

    # Safety lever down the right side + hinge pin + pull ring
    parts.append(box("SafetyLever", (0.058, 0.0, 0.010), (0.012, 0.028, 0.170), m["steel"], bevel=0.004))
    parts.append(cylinder("LeverHingePin", (0.045, 0.0, 0.100), 0.008, 0.030, m["darksteel"], rot=(0, 90, 0), vertices=16))
    parts.append(cylinder("SafetyPin", (0.030, -0.020, 0.105), 0.004, 0.050, m["brass"], rot=(0, 90, 0), vertices=12))
    parts.append(torus("PullRing", (0.075, -0.035, 0.105), 0.020, 0.0045, m["brass"], rot=(20, 70, 0)))

    root = build_root("Grenade_Root", parts)
    return root


# --------------------------------------------------------------------------
# Main
# --------------------------------------------------------------------------


def main():
    os.makedirs(FBX_OUT_DIR, exist_ok=True)
    m = palette()

    builders = (
        ("TacticalPistol", build_pistol),
        ("CombatShotgun", build_shotgun),
        ("FragGrenade", build_grenade),
    )
    for stem, builder in builders:
        fresh_scene()
        m = palette()
        root = builder(m)
        export_model(root, stem)

    print("ALL MODELS EXPORTED")


main()
