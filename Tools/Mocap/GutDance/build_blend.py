"""Builds FinalBoss_IntroGut.blend: boss rig + body mocap (keys every 3 frames) + arm IK keyed from the original video.

usage: blender -b --factory-startup -P build_blend.py -- <SK_FinalBoss.fbx> <unity_pose.json> <out.blend> <ref video>
unity_pose.json: per-frame model-space position/rotation of every humanoid bone, sampled in Unity from the mocap clip.
"""
import bpy, json, sys, math
from mathutils import Matrix, Quaternion, Vector

FBX, POSE, OUT, VIDEO = sys.argv[sys.argv.index("--") + 1:][:4]
BODY_STEP = 3
IK_ARMS = ("LeftArm", "LeftForeArm", "RightArm", "RightForeArm")

# Arm key poses read off the original video every 0.5 s, in the dancer's own frame:
# (out, up, forward) hand direction from the shoulder, reach = hand distance / arm length, elbow = where the elbow points.
DOWN, BACK_DOWN, OUT_ELBOW, OUT_DOWN = (0.3, -1, -0.3), (0.3, -0.6, -1), (1, 0, -0.2), (1, -1, -0.2)
ARM_KEYS = [
    # time, left (dir, reach, elbow), right (dir, reach, elbow)
    (0.0, ((0.7, -0.7, -0.1), 0.9, BACK_DOWN), ((1, -0.25, 0.2), 0.85, BACK_DOWN)),
    (0.5, ((0.7, -0.7, -0.1), 0.9, BACK_DOWN), ((1, -0.2, 0.2), 0.85, BACK_DOWN)),
    (1.0, ((0.75, -0.65, -0.1), 0.9, BACK_DOWN), ((1, -0.1, 0.2), 0.85, BACK_DOWN)),
    (1.5, ((1, -0.5, 0), 0.95, BACK_DOWN), ((0.8, 0.55, 0.1), 0.95, OUT_DOWN)),
    (2.0, ((1, 0.1, 0), 0.95, BACK_DOWN), ((0.7, 0.7, 0.1), 0.95, OUT_DOWN)),
    (2.5, ((1, -0.2, 0), 0.95, BACK_DOWN), ((0.5, 0.85, 0.1), 0.95, OUT_ELBOW)),
    (3.0, ((1, -0.3, -0.1), 0.95, BACK_DOWN), ((1, 0.05, 0.2), 0.9, BACK_DOWN)),
    (3.5, ((0.3, -1, 0.1), 0.9, DOWN), ((0.4, -0.1, 1), 0.55, OUT_DOWN)),
    (4.0, ((1, -0.35, 0.1), 0.9, BACK_DOWN), ((0.45, 1, 0.15), 0.95, OUT_ELBOW)),
    (4.5, ((0.3, -1, 0), 0.9, DOWN), ((0.1, 1, 0.25), 0.9, OUT_ELBOW)),
    (5.0, ((0.25, -1, 0.1), 0.95, DOWN), ((-0.3, 0.25, 0.9), 0.45, OUT_DOWN)),
    (5.5, ((0.3, -1, 0.1), 0.95, DOWN), ((-0.2, 0.15, 0.9), 0.45, OUT_ELBOW)),
    (6.0, ((0.4, -1, 0), 0.95, DOWN), ((-0.2, 0.15, 0.9), 0.45, OUT_ELBOW)),
    (6.5, ((0.3, 1, 0.1), 0.9, OUT_ELBOW), ((1, 0.3, 0), 0.95, BACK_DOWN)),
    (7.0, ((1, -0.4, -0.2), 0.9, BACK_DOWN), ((0.8, 0, 0.6), 0.85, OUT_DOWN)),
    (7.5, ((0.7, -0.7, 0.1), 0.9, BACK_DOWN), ((0.7, -0.7, 0.1), 0.9, BACK_DOWN)),
    (8.0, ((0.8, 0.3, 0.3), 0.6, (0.3, -1, -0.2)), ((-0.3, -0.3, 1), 0.5, OUT_DOWN)),
    (8.4, ((0.8, 0.3, 0.3), 0.6, (0.3, -1, -0.2)), ((-0.3, -0.3, 1), 0.5, OUT_DOWN)),
]

# Elbow hinge at rest in Unity model space, measured by bending Unity's "Forearm Stretch" muscle on SK_FinalBoss.
# The IK may only bend around this axis, so Blender and Unity agree on how far the upper arm (and its sleeve) twists.
ELBOW_HINGE = {"Left": (-0.068, 0.908, -0.414), "Right": (-0.099, -0.953, 0.285)}

# Unity model space (x right, y up, z forward) -> Blender (x, y forward, z up): swap y/z, verified on the rest pose.
M = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))


def u_rot(q):
    return Quaternion((q[6], q[3], q[4], q[5])).to_matrix()


def main():
    U = json.load(open(POSE))
    names, fps = U["bones"], U["fps"]
    rest = {n: r for n, r in zip(names, U["rest"])}
    frames = [{n: r for n, r in zip(names, F)} for F in U["frames"]]
    n_frames = len(frames)

    bpy.ops.wm.read_homefile()
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=FBX)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    arm.name = "FinalBoss_Rig"
    sc = bpy.context.scene
    sc.render.fps = int(round(fps))
    sc.frame_start, sc.frame_end = 1, n_frames

    # IK control bones live under the upper chest so hands follow the body between keys.
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    for side in "LR":
        s = "Left" if side == "L" else "Right"
        hand, fore = eb[s + "Hand"], eb[s + "ForeArm"]
        ik = eb.new("IK_Hand." + side)
        ik.head, ik.tail = hand.head.copy(), hand.head + Vector((0, 0, 0.12))
        pole = eb.new("IK_Elbow." + side)
        pole.head = fore.head + Vector((0, -0.45, 0))
        pole.tail = pole.head + Vector((0, 0, 0.08))
        for b in (ik, pole):
            b.parent, b.use_deform = eb["Spine"], False
        fore.align_roll(M @ Vector(ELBOW_HINGE[s]))
    bpy.ops.object.mode_set(mode='POSE')
    coll = arm.data.collections.new("IK_Controls")
    for side in "LR":
        for n in ("IK_Hand.", "IK_Elbow."):
            b = arm.data.bones[n + side]
            coll.assign(b)
            b.color.palette = 'THEME01' if side == "L" else 'THEME04'

    relink_textures(FBX)
    pb, bones = arm.pose.bones, arm.data.bones
    order = [b.name for b in bones]  # parents always come before children
    for p in pb:
        p.rotation_mode = 'QUATERNION'

    def body_pose(f):
        D = {}
        for name in order:
            b = bones[name]
            if name in rest and name in frames[f]:
                q0, q = rest[name], frames[f][name]
                R = M @ (u_rot(q) @ u_rot(q0).transposed()) @ M
                D[name] = Matrix.Translation(M @ Vector(q[:3])) @ (R @ b.matrix_local.to_3x3()).to_4x4()
            elif b.parent:
                D[name] = D[b.parent.name] @ b.parent.matrix_local.inverted() @ b.matrix_local
            else:
                D[name] = b.matrix_local.copy()
        return D

    def basis(name, D):
        b = bones[name]
        if b.parent is None:
            return b.matrix_local.inverted() @ D[name]
        rel = b.parent.matrix_local.inverted() @ b.matrix_local
        return rel.inverted() @ D[b.parent.name].inverted() @ D[name]

    action = bpy.data.actions.new("A_FinalBoss_IntroGut")
    arm.animation_data_create().action = action
    body_frames = sorted(set(range(0, n_frames, BODY_STEP)) | {n_frames - 1})
    prev_q, poses = {}, {}
    for f in range(n_frames):
        poses[f] = body_pose(f)
    for f in body_frames:
        D = poses[f]
        for name in names:
            if name in IK_ARMS or name not in pb:
                continue
            B = basis(name, D)
            loc, q, _ = B.decompose()
            if name in prev_q and prev_q[name].dot(q) < 0:
                q.negate()
            prev_q[name] = q
            p = pb[name]
            p.rotation_quaternion = q
            p.keyframe_insert("rotation_quaternion", frame=f + 1, group=name)
            if name == "Hips":
                p.location = loc
                p.keyframe_insert("location", frame=f + 1, group=name)

    for side in "LR":
        s = "Left" if side == "L" else "Right"
        c = pb[s + "ForeArm"].constraints.new('IK')
        c.target, c.subtarget = arm, "IK_Hand." + side
        c.pole_target, c.pole_subtarget = arm, "IK_Elbow." + side
        c.chain_count = 2
        pb[s + "ForeArm"].lock_ik_x = pb[s + "ForeArm"].lock_ik_y = True

    def chest_frame(f):
        q0, q = rest["Spine"], frames[f]["Spine"]
        return M @ (u_rot(q) @ u_rot(q0).transposed()) @ M

    upper = {s: (bones[s + "ForeArm"].head_local - bones[s + "Arm"].head_local).length for s in ("Left", "Right")}
    lower = {s: (bones[s + "Hand"].head_local - bones[s + "ForeArm"].head_local).length for s in ("Left", "Right")}

    def char_vec(v, sign):
        # dancer frame (out, up, forward) -> Blender world for that side; Unity x is the character's right.
        return M @ Vector((sign * v[0], v[1], v[2]))

    def key_bone(name, f, target_world, D):
        b = bones[name]
        A = D["Spine"] @ b.parent.matrix_local.inverted() @ b.matrix_local
        pb[name].location = A.to_3x3().inverted() @ (target_world - A.translation)
        pb[name].keyframe_insert("location", frame=f + 1, group=name)

    for t, left, right in ARM_KEYS:
        f = min(int(round(t * fps)), n_frames - 1)
        D, R = poses[f], chest_frame(f)
        for s, sign, (d, reach, elbow) in (("Left", -1, left), ("Right", 1, right)):
            shoulder = D[s + "Arm"].translation
            length = upper[s] + lower[s]
            hand = shoulder + (R @ char_vec(d, sign)).normalized() * reach * length
            pole = (shoulder + hand) / 2 + (R @ char_vec(elbow, sign)).normalized() * 0.45
            key_bone("IK_Hand." + s[0], f, hand, D)
            key_bone("IK_Elbow." + s[0], f, pole, D)
    last = n_frames - 1
    for name in ("IK_Hand.L", "IK_Hand.R", "IK_Elbow.L", "IK_Elbow.R"):
        pb[name].keyframe_insert("location", frame=last + 1, group=name)

    calibrate_pole_angles(arm, ARM_KEYS, fps)

    add_reference(sc, VIDEO, n_frames)
    style_viewport(arm)
    add_export_text()
    sc.frame_set(1)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_as_mainfile(filepath=OUT, relative_remap=True)
    print("saved", OUT)


def calibrate_pole_angles(arm, keys, fps):
    # Pole angle depends on bone roll; pick the angle that puts the elbow nearest its pole on bent keys.
    sc = bpy.context.scene
    for s, idx in (("Left", 1), ("Right", 2)):
        c = arm.pose.bones[s + "ForeArm"].constraints[0]
        test = [int(round(k[0] * fps)) + 1 for k in keys if k[idx][1] < 0.8] or [1]
        best = (1e9, 0.0)
        for deg in range(-180, 180, 5):
            c.pole_angle = math.radians(deg)
            err = 0.0
            for fr in test:
                sc.frame_set(fr)
                m = arm.matrix_world
                sh = m @ arm.pose.bones[s + "Arm"].head
                el = m @ arm.pose.bones[s + "ForeArm"].head
                ha = m @ arm.pose.bones[s + "Hand"].head
                po = m @ arm.pose.bones["IK_Elbow." + s[0]].head
                axis = (ha - sh).normalized()
                a = (el - sh) - axis * (el - sh).dot(axis)
                b = (po - sh) - axis * (po - sh).dot(axis)
                err += a.angle(b, math.pi)
            best = min(best, (err, deg))
        c.pole_angle = math.radians(best[1])
        print("pole", s, best[1], "err", round(best[0], 3))


def relink_textures(fbx):
    # The FBX points at the generator's texture names; Unity keeps them as T_FinalBoss_*.
    import os
    tex_dir = os.path.join(os.path.dirname(os.path.dirname(fbx)), "Textures")
    for img in bpy.data.images:
        for prefix, file in (("Color_", "T_FinalBoss_BC.png"), ("NormalGL_", "T_FinalBoss_N.png")):
            if img.name.startswith(prefix):
                img.filepath = os.path.join(tex_dir, file)
                img.reload()


def add_reference(sc, video, n_frames):
    img = bpy.data.images.load(video)
    img.source = 'MOVIE'
    w, h = img.size if img.size[0] else (720, 1148)
    height = 2.6
    bpy.ops.mesh.primitive_plane_add(size=1, location=(-2.4, -0.5, height / 2))
    plane = bpy.context.active_object
    plane.name = "Ref_Video"
    plane.scale = (height * w / h, height, 1)
    plane.rotation_euler = (math.radians(90), 0, math.radians(180))
    mat = bpy.data.materials.new("M_RefVideo")
    mat.use_nodes = True
    nt = mat.node_tree
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.image_user.frame_duration = n_frames
    tex.image_user.frame_start = 1
    tex.image_user.use_auto_refresh = True
    bsdf = nt.nodes.get("Principled BSDF")
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    plane.data.materials.append(mat)
    plane.hide_select = True

    cam_data = bpy.data.cameras.new("Front")
    cam = bpy.data.objects.new("Front_Camera", cam_data)
    sc.collection.objects.link(cam)
    cam.location = (-1.2, 8.5, 1.3)
    cam.rotation_euler = (math.radians(90), 0, math.radians(180))
    cam_data.lens = 35
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720


def style_viewport(arm):
    arm.data.display_type = 'STICK'
    arm.show_in_front = True
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == 'VIEW_3D':
                sp = area.spaces.active
                sp.shading.type = 'SOLID'
                sp.shading.color_type = 'TEXTURE'


EXPORT_SRC = r'''# Text Editor > Run Script (Alt+P): writes the edited dance for Unity, which re-bakes the clip on import.
import bpy, json
from mathutils import Matrix
OUT = bpy.path.abspath("//../../../Assets/Art/Animation/FinalBoss/Mocap/gut_dance_edit.bonepose.json")
MODEL = "Assets/Art/Characters/FinalBoss/Models/SK_FinalBoss.fbx"
CLIP = "Assets/Art/Animation/FinalBoss/A_FinalBoss_IntroGut.anim"
M = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))  # Blender (x, y fwd, z up) <-> Unity (x, y up, z fwd)
rig = bpy.data.objects["FinalBoss_Rig"]
sc = bpy.context.scene
bones = [b.name for b in rig.data.bones if b.use_deform]
rest = {n: rig.data.bones[n].matrix_local.to_3x3().inverted() for n in bones}
values, current = [], sc.frame_current
for fr in range(sc.frame_start, sc.frame_end + 1):
    sc.frame_set(fr)
    for n in bones:
        pm = rig.pose.bones[n].matrix
        q = (M @ (pm.to_3x3() @ rest[n]) @ M).to_quaternion()
        p = M @ pm.translation
        values += [round(v, 5) for v in (p.x, p.y, p.z, q.x, q.y, q.z, q.w)]
sc.frame_set(current)
with open(OUT, "w") as f:
    json.dump({"model": MODEL, "clip": CLIP, "fps": sc.render.fps, "bones": bones,
               "frameCount": sc.frame_end - sc.frame_start + 1, "values": values}, f)
print("exported", OUT)
'''


def add_export_text():
    t = bpy.data.texts.new("Export_To_Unity.py")
    t.write(EXPORT_SRC)
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == 'TEXT_EDITOR':
                area.spaces.active.text = t


main()
