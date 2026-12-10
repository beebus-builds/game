"""
Tactical Strike - procedural high-detail model generator.
Rebuilds the weapon and soldier FBX assets with far more detail, proper
beveled edges and PBR-friendly material names. Run with:

    blender -b --factory-startup --python tools/generate_models.py

Conventions (kept compatible with the pre-existing FBX assets):
  * Units are meters, Blender Z-up.
  * Weapons are built along +Y (muzzle toward +Y) with origin near the receiver.
  * The soldier stands on z=0, faces -Y (becomes +Z in Unity after the
    -90 deg X correction in ShooterGame.cs).
  * Limb empties are named Arm_L / Arm_R / Leg_L / Leg_R so Unity can rotate
    them for walk/aim animation.
  * Magazine meshes/empties are named "Magazine" so reload animation works.
"""
import bpy
import math
import os
from math import radians, sin, cos, pi

OUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "Models")

# ---------------------------------------------------------------- helpers ---

_created = []

def track(obj):
    _created.append(obj)
    return obj

def clear_scene():
    global _created
    _created = []
    bpy.ops.wm.read_factory_settings(use_empty=True)

def new_mat(name, color, metallic=0.0, roughness=0.6):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    m.metallic = metallic
    m.roughness = roughness
    return m

def assign(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)

def bevel(obj, width=0.004, segments=2):
    if width <= 0:
        return
    mod = obj.modifiers.new("EdgeBevel", 'BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)

def cube(name, loc, size, mat, bevel_w=0.004, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    bevel(o, bevel_w, 2)
    assign(o, mat)
    return track(o)

def cyl(name, loc, radius, depth, mat, axis='Z', vertices=20, rot_extra=(0, 0, 0), bevel_w=0.0, radius_top=None):
    r_top = radius if radius_top is None else radius_top
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc)
    o = bpy.context.active_object
    o.name = name
    if radius_top is not None:  # rebuild as tapered cylinder
        bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius, radius2=radius_top, depth=depth, location=loc)
        bpy.data.objects.remove(o, do_unlink=True)
        o = bpy.context.active_object
        o.name = name
    # rotate cylinder axis onto requested axis
    if axis == 'Y':
        o.rotation_euler.rotate_axis('X', radians(90))
    elif axis == 'X':
        o.rotation_euler.rotate_axis('Y', radians(90))
    o.rotation_euler = (o.rotation_euler.x + rot_extra[0], o.rotation_euler.y + rot_extra[1], o.rotation_euler.z + rot_extra[2])
    bpy.ops.object.transform_apply(rotation=True)
    bevel(o, bevel_w, 2)
    assign(o, mat)
    return track(o)

def sphere(name, loc, radius, mat, scale=(1, 1, 1), segments=24, rings=16, partial_sweep=None):
    if partial_sweep:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius,
                                             location=loc,
                                             calc_uvs=True)
        o = bpy.context.active_object
        # cut top/bottom by deleting nothing; use scale flatten instead
    else:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    assign(o, mat)
    return track(o)

def cone(name, loc, radius1, radius2, depth, mat, axis='Z', segments=4, rot_extra=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=segments, radius1=radius1, radius2=radius2, depth=depth, location=loc)
    o = bpy.context.active_object
    o.name = name
    if axis == 'Y':
        o.rotation_euler.rotate_axis('X', radians(90))
    elif axis == 'X':
        o.rotation_euler.rotate_axis('Y', radians(90))
    o.rotation_euler = (o.rotation_euler.x + rot_extra[0], o.rotation_euler.y + rot_extra[1], o.rotation_euler.z + rot_extra[2])
    bpy.ops.object.transform_apply(rotation=True)
    bevel(o, min(radius1, radius2) * 0.25, 2)
    assign(o, mat)
    return track(o)

def empty(name, loc):
    o = bpy.data.objects.new(name, None)
    o.empty_display_type = 'PLAIN_AXES'
    o.empty_display_size = 0.06
    o.location = loc
    bpy.context.scene.collection.objects.link(o)
    return track(o)

def parent(child, parent_obj):
    child.parent = parent_obj
    child.matrix_parent_inverse = parent_obj.matrix_world.inverted()

def export_fbx(filename):
    bpy.ops.object.select_all(action='DESELECT')
    for o in _created:
        o.select_set(True)
    bpy.context.view_layer.objects.active = _created[0]
    out = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=out,
        use_selection=True,
        object_types={'MESH', 'EMPTY'},
        global_scale=1.0,
        apply_unit_scale=True,
        bake_space_transform=False,
        add_leaf_bones=False,
    )
    print("EXPORTED", out)

# ------------------------------------------------------------- materials ----

def weapon_mats():
    return {
        "PM_Receiver": new_mat("PM_Receiver", (0.085, 0.089, 0.096), 0.85, 0.42),
        "PM_Receiver_Dark": new_mat("PM_Receiver_Dark", (0.045, 0.047, 0.052), 0.80, 0.50),
        "PM_Polymer": new_mat("PM_Polymer", (0.075, 0.076, 0.082), 0.05, 0.78),
        "PM_Polymer_Tan": new_mat("PM_Polymer_Tan", (0.28, 0.23, 0.15), 0.02, 0.82),
        "PM_Steel": new_mat("PM_Steel", (0.42, 0.44, 0.47), 1.0, 0.28),
        "PM_Steel_Dark": new_mat("PM_Steel_Dark", (0.115, 0.12, 0.13), 0.95, 0.38),
        "PM_Glass": new_mat("PM_Glass", (0.05, 0.11, 0.13), 0.9, 0.06),
        "PM_Brass": new_mat("PM_Brass", (0.55, 0.42, 0.16), 1.0, 0.30),
    }

def soldier_mats():
    return {
        "SM_Uniform": new_mat("SM_Uniform", (0.135, 0.155, 0.115), 0.0, 0.92),
        "SM_Uniform_Dark": new_mat("SM_Uniform_Dark", (0.095, 0.11, 0.083), 0.0, 0.92),
        "SM_Vest": new_mat("SM_Vest", (0.155, 0.145, 0.115), 0.0, 0.85),
        "SM_Pouch": new_mat("SM_Pouch", (0.21, 0.195, 0.145), 0.0, 0.88),
        "SM_Gear": new_mat("SM_Gear", (0.075, 0.078, 0.082), 0.15, 0.70),
        "SM_Boots": new_mat("SM_Boots", (0.075, 0.062, 0.048), 0.05, 0.55),
        "SM_Helmet": new_mat("SM_Helmet", (0.125, 0.14, 0.105), 0.05, 0.55),
        "SM_Balaclava": new_mat("SM_Balaclava", (0.055, 0.058, 0.062), 0.0, 0.85),
        "SM_Goggles": new_mat("SM_Goggles", (0.05, 0.075, 0.09), 0.85, 0.08),
        "SM_Pad": new_mat("SM_Pad", (0.09, 0.09, 0.088), 0.0, 0.80),
    }
