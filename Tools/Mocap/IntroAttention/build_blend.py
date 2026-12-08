"""Builds FinalBoss_IntroAttention.blend: attention pose (차렷) that ends the intro's front-face shot, keyed by hand (DEC-141).

usage: blender -b --factory-startup -P build_blend.py -- <SK_FinalBoss.fbx> <out.blend>
Writes the clip JSON right away (Assets/Art/Animation/FinalBoss/Mocap/intro_attention_edit.bonepose.json); Unity bakes it on import.
The Animator blends from the dance into this still pose, so the clip itself does not move.
"""
import bpy, sys, math, os
from mathutils import Matrix, Quaternion, Vector

FBX, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
FPS = 30
LENGTH = 1.0

# Arms: (out, up, forward) hand direction from the shoulder in the chest frame, reach = hand distance / arm length, elbow = where the elbow points.
BACK_DOWN = (0.3, -0.6, -1)
ATTENTION = ((0.12, -1, 0.02), 0.97, BACK_DOWN)
FEET_HALF_GAP = 0.1  # m from the centre line to each ankle: heels together

# Boss frame: x right, y forward, z up. Feet (dx, dy, yaw) are offsets from rest; dx is filled from the rest stance in main().
# time, hips (dx, dy, dz), yaw, lean, twist, right arm, left arm, left foot, right foot
KEYS = [
    (0.0, (0, 0, 0), 0, 0, 0, ATTENTION, ATTENTION, None, None),
    (LENGTH, (0, 0, 0), 0, 0, 0, ATTENTION, ATTENTION, None, None),
]
HIP_LEAN, SPINES = 0.35, ("Spine02", "Spine01", "Spine")

# Elbow hinge at rest, measured on SK_FinalBoss with Unity's "Forearm Stretch" muscle (same as GutDance): keeps sleeve twist equal in Unity.
ELBOW_HINGE = {"Left": (-0.068, 0.908, -0.414), "Right": (-0.099, -0.953, 0.285)}
M = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))  # Unity (x, y up, z fwd) <-> Blender (x, y fwd, z up)


def rz(deg):
    return Matrix.Rotation(math.radians(deg), 3, 'Z')


def rx(deg):
    return Matrix.Rotation(math.radians(deg), 3, 'X')


def main():
    bpy.ops.wm.read_homefile()
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=FBX)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    arm.name = "FinalBoss_Rig"
    sc = bpy.context.scene
    sc.render.fps = FPS
    n_frames = int(round(LENGTH * FPS)) + 1
    sc.frame_start, sc.frame_end = 1, n_frames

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

        foot, leg, up = eb[s + "Foot"], eb[s + "Leg"], eb[s + "UpLeg"]
        # IK_Foot is world-aligned so its location keys are world offsets: height stays exactly 0 between keys.
        # IK_FootRot carries the foot's rest axes for Copy Rotation and turns with IK_Foot.
        fk = eb.new("IK_Foot." + side)
        fk.head, fk.tail, fk.roll = foot.head.copy(), foot.head + Vector((0, 0.15, 0)), 0
        fr = eb.new("IK_FootRot." + side)
        fr.head, fr.tail, fr.roll = foot.head.copy(), foot.tail.copy(), foot.roll
        knee = eb.new("IK_Knee." + side)
        knee.head = leg.head + Vector((0, 0.6, 0))
        knee.tail = knee.head + Vector((0, 0, 0.08))
        for b in (fk, fr, knee):
            b.parent, b.use_deform = None, False
        fr.parent = fk
        leg.align_roll((leg.head - up.head).cross(foot.head - leg.head).normalized())
    bpy.ops.object.mode_set(mode='POSE')
    coll = arm.data.collections.new("IK_Controls")
    for side in "LR":
        for n in ("IK_Hand.", "IK_Elbow.", "IK_Foot.", "IK_Knee."):
            b = arm.data.bones[n + side]
            coll.assign(b)
            b.color.palette = 'THEME01' if side == "L" else 'THEME04'

    relink_textures(FBX)
    pb, bones = arm.pose.bones, arm.data.bones
    for p in pb:
        p.rotation_mode = 'QUATERNION'
    rest3 = {b.name: b.matrix_local.to_3x3() for b in bones}
    head = {b.name: b.head_local.copy() for b in bones}

    def local_q(name, E):
        R = rest3[name]
        return (R.inverted() @ E @ R).to_quaternion()

    prev_q = {}

    def key_rot(name, E, frame):
        q = local_q(name, E)
        if name in prev_q and prev_q[name].dot(q) < 0:
            q.negate()
        prev_q[name] = q
        pb[name].rotation_quaternion = q
        pb[name].keyframe_insert("rotation_quaternion", frame=frame, group=name)

    def key_loc(name, world_offset, frame):
        pb[name].location = rest3[name].inverted() @ world_offset
        pb[name].keyframe_insert("location", frame=frame, group=name)

    upper = {s: (head[s + "ForeArm"] - head[s + "Arm"]).length for s in ("Left", "Right")}
    lower = {s: (head[s + "Hand"] - head[s + "ForeArm"]).length for s in ("Left", "Right")}

    feet = {s: (sign * FEET_HALF_GAP - head[s + "Foot"].x, 0, 0) for s, sign in (("Left", -1), ("Right", 1))}
    for t, hips, yaw, lean, twist, right, left, lfoot, rfoot in KEYS:
        lfoot, rfoot = lfoot or feet["Left"], rfoot or feet["Right"]
        f = int(round(t * FPS)) + 1
        # Body: delta rotations in the boss frame, child delta = parent delta @ own (see 13_Stage13 doc).
        D = {"Hips": rz(yaw) @ rx(-lean * HIP_LEAN)}
        P = {"Hips": head["Hips"] + Vector(hips)}
        key_rot("Hips", D["Hips"], f)
        key_loc("Hips", Vector(hips), f)
        parent = "Hips"
        for name in SPINES:
            E = rz(twist / 3) @ rx(-lean * (1 - HIP_LEAN) / 3)
            P[name] = P[parent] + D[parent] @ (head[name] - head[parent])
            D[name] = D[parent] @ E
            key_rot(name, E, f)
            parent = name
        key_rot("neck", rx(lean * 0.3), f)
        key_rot("Head", rz(-twist * 0.4), f)
        chest = D["Spine"]
        P_spine = Matrix.Translation(P["Spine"]) @ (chest @ rest3["Spine"]).to_4x4()

        for s, sign, (d, reach, elbow) in (("Left", -1, left), ("Right", 1, right)):
            shoulder = P["Spine"] + chest @ (head[s + "Arm"] - head["Spine"])
            hand = shoulder + (chest @ Vector((sign * d[0], d[2], d[1]))).normalized() * reach * (upper[s] + lower[s])
            pole = (shoulder + hand) / 2 + (chest @ Vector((sign * elbow[0], elbow[2], elbow[1]))).normalized() * 0.45
            for ik, target in (("IK_Hand." + s[0], hand), ("IK_Elbow." + s[0], pole)):
                b = bones[ik]
                A = P_spine @ b.parent.matrix_local.inverted() @ b.matrix_local
                pb[ik].location = A.to_3x3().inverted() @ (target - A.translation)
                pb[ik].keyframe_insert("location", frame=f, group=ik)

        hip_turn = rz(yaw)
        for s, (dx, dy, fyaw) in (("Left", lfoot), ("Right", rfoot)):
            ik = "IK_Foot." + s[0]
            foot = hip_turn @ (head[ik] + Vector((dx, dy, 0)))
            key_loc(ik, foot - head[ik], f)
            key_rot(ik, rz(yaw + fyaw), f)
            hip_joint = P["Hips"] + D["Hips"] @ (head[s + "UpLeg"] - head["Hips"])
            knee = (hip_joint + foot) / 2 + rz(yaw + fyaw) @ Vector((0, 0.6, 0))
            key_loc("IK_Knee." + s[0], knee - head["IK_Knee." + s[0]], f)

    for s in ("Left", "Right"):
        for chain, target, pole_bone in ((s + "ForeArm", "IK_Hand.", "IK_Elbow."), (s + "Leg", "IK_Foot.", "IK_Knee.")):
            c = pb[chain].constraints.new('IK')
            c.target, c.subtarget = arm, target + s[0]
            c.pole_target, c.pole_subtarget = arm, pole_bone + s[0]
            c.chain_count = 2
            pb[chain].lock_ik_x = pb[chain].lock_ik_y = True
        cr = pb[s + "Foot"].constraints.new('COPY_ROTATION')
        cr.target, cr.subtarget = arm, "IK_FootRot." + s[0]
        arm.data.bones["IK_FootRot." + s[0]].hide = True

    calibrate_pole_angles(arm)
    report_reach(arm)

    add_camera(sc)
    style_viewport(arm)
    add_export_text()
    sc.frame_set(1)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_as_mainfile(filepath=OUT, relative_remap=True)
    print("saved", OUT)
    exec(EXPORT_SRC, {})


def chain_frames(arm, chain):
    # Keys where the joint is clearly bent; the pole angle is fitted there.
    pb = arm.pose.bones
    frames = []
    for t, *_ in KEYS:
        f = int(round(t * FPS)) + 1
        bpy.context.scene.frame_set(f)
        a, b = pb[chain].parent.head, pb[chain].head
        c = pb[chain].tail
        if (c - a).length < 0.85 * ((b - a).length + (c - b).length):
            frames.append(f)
    return frames or [1]


def calibrate_pole_angles(arm):
    # Pole angle depends on bone roll; pick the angle that puts each joint nearest its pole.
    sc = bpy.context.scene
    pb = arm.pose.bones
    for s in ("Left", "Right"):
        for chain, pole in ((s + "ForeArm", "IK_Elbow." + s[0]), (s + "Leg", "IK_Knee." + s[0])):
            c = pb[chain].constraints[0]
            root = pb[chain].parent.name
            test = chain_frames(arm, chain)
            best = (1e9, 0)
            for deg in range(-180, 180, 5):
                c.pole_angle = math.radians(deg)
                err = 0.0
                for fr in test:
                    sc.frame_set(fr)
                    sh, el, ha, po = pb[root].head, pb[chain].head, pb[chain].tail, pb[pole].head
                    axis = (ha - sh).normalized()
                    a = (el - sh) - axis * (el - sh).dot(axis)
                    b = (po - sh) - axis * (po - sh).dot(axis)
                    err += a.angle(b, math.pi)
                best = min(best, (err, deg))
            c.pole_angle = math.radians(best[1])
            print("pole", chain, best[1], "err", round(best[0] / len(test), 3))


def report_reach(arm):
    sc = bpy.context.scene
    pb = arm.pose.bones
    worst = 0.0
    for t, *_ in KEYS:
        sc.frame_set(int(round(t * FPS)) + 1)
        for s in "LR":
            n = "Left" if s == "L" else "Right"
            worst = max(worst, (pb[n + "Hand"].head - pb["IK_Hand." + s].head).length,
                        (pb[n + "Foot"].head - pb["IK_Foot." + s].head).length)
    print("max IK miss (m)", round(worst, 4))


def relink_textures(fbx):
    tex_dir = os.path.join(os.path.dirname(os.path.dirname(fbx)), "Textures")
    for img in bpy.data.images:
        for prefix, file in (("Color_", "T_FinalBoss_BC.png"), ("NormalGL_", "T_FinalBoss_N.png")):
            if img.name.startswith(prefix):
                img.filepath = os.path.join(tex_dir, file)
                img.reload()


def add_camera(sc):
    cam = bpy.data.objects.new("Front_Camera", bpy.data.cameras.new("Front"))
    sc.collection.objects.link(cam)
    cam.location = (0, 6.5, 1.2)
    cam.rotation_euler = (math.radians(90), 0, math.radians(180))
    cam.data.lens = 35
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


EXPORT_SRC = r'''# Text Editor > Run Script (Alt+P): writes the edited clip for Unity, which re-bakes it on import.
import bpy, json
from mathutils import Matrix
OUT = bpy.path.abspath("//../../../Assets/Art/Animation/FinalBoss/Mocap/intro_attention_edit.bonepose.json")
MODEL = "Assets/Art/Characters/FinalBoss/Models/SK_FinalBoss.fbx"
CLIP = "Assets/Art/Animation/FinalBoss/A_FinalBoss_IntroAttention.anim"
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
               "frameCount": sc.frame_end - sc.frame_start + 1, "values": values, "rootXZInPose": False}, f)
print("exported", OUT)
'''


def add_export_text():
    t = bpy.data.texts.new("Export_To_Unity.py")
    t.write(EXPORT_SRC)


main()
