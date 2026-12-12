"""Builds Hero_EndingReach.blend: stands still, leans in and reaches one hand to the king's chest, then holds (DEC-141, DEC-205).

usage: blender -b --factory-startup -P build_blend.py -- <SK_Hero_Musa.fbx> <out.blend>
Shares the rig, IK and export code of ../PhaseAwaken/build_blend.py. The hero is renamed to the boss bone names while editing
and exported under its own names. Right hand only; the Animator mirrors it for the elder's left hand.
"""
import os
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = open(os.path.join(HERE, "..", "PhaseAwaken", "build_blend.py"), encoding="utf-8").read()

NAMES = {"Spine": "Spine02", "Chest": "Spine01", "UpperChest": "Spine", "Neck": "neck"}
for s in ("Left", "Right"):
    NAMES.update({s + "UpperArm": s + "Arm", s + "LowerArm": s + "ForeArm", s + "UpperLeg": s + "UpLeg", s + "LowerLeg": s + "Leg"})


def patch(old, new):
    global SRC
    assert old in SRC, old
    SRC = SRC.replace(old, new)


patch("Assets/Art/Animation/FinalBoss/Mocap/phase_awaken_edit", "Assets/Art/Animation/Hero/Clips/Ending/ending_reach_edit")
patch("Assets/Art/Animation/FinalBoss/A_FinalBoss_PhaseAwaken", "Assets/Art/Animation/Hero/Clips/Ending/A_Hero_EndingReach")
patch("Assets/Art/Characters/FinalBoss/Models/SK_FinalBoss.fbx", "Assets/Art/Characters/Hero/Models/SK_Hero_Musa.fbx")
patch('if b.use_deform]', 'if b.use_deform and not b.name.startswith("Sec_")]')
patch('"bones": bones,', '"bones": [%r.get(b, b) for b in bones],' % {v: k for k, v in NAMES.items()})
patch("    relink_textures(FBX)\n", "")
# The hero faces -Y in Blender; the shared rig code expects +Y.
patch('    sc = bpy.context.scene\n    sc.render.fps = FPS\n', '''    arm.data.pose_position = 'REST'
    for o in bpy.data.objects:
        if o.parent is None:
            o.matrix_world = Matrix.Rotation(math.pi, 4, 'Z') @ o.matrix_world
    bpy.ops.object.select_all(action='SELECT')
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    arm.data.pose_position = 'POSE'
    for old, new in NAMES.items():
        arm.data.bones[old].name = new
    sc = bpy.context.scene
    sc.render.fps = FPS
''')
# The IK leaves the palm toward the camera; roll the wrist so the palm faces the chest.
patch("    calibrate_pole_angles(arm)\n    report_reach(arm)\n", """    hand = pb["RightHand"]
    hand.rotation_mode = 'QUATERNION'
    for t, share in ((0, 0), (0.3, 0), (0.85, 0.6), (1.35, 1), (1.5, 1)):
        hand.rotation_quaternion = Matrix.Rotation(math.radians(WRIST_ROLL * share), 3, 'Y').to_quaternion()
        hand.keyframe_insert("rotation_quaternion", frame=int(round(t * FPS)) + 1, group="RightHand")
    calibrate_pole_angles(arm)
    report_reach(arm)
""")
G = {"__name__": "reach", "__file__": __file__}
exec(compile(SRC[:SRC.rindex("main()")], "PhaseAwaken/build_blend.py", "exec"), G)

REST = ((0.16, -1, 0.1), 0.97, (0.3, -0.6, -1))
LIFT = ((0.02, -0.55, 0.75), 0.8, (0.8, -1, -0.3))
REACH = ((-0.1, -0.62, 1), 0.97, (0.7, -1, 0))

# time, hips (dx, dy, dz), yaw, lean, twist, right arm, left arm, left foot, right foot, head nod (+ = down)
KEYS = [
    (0.0, (0, 0, 0), 0, 0, 0, REST, REST, None, None, 0),
    (0.3, (0, 0, 0), 0, 2, 0, REST, REST, None, None, 4),
    (0.85, (0, 0.02, -0.01), 0, 9, 5, LIFT, REST, None, None, 8),
    (1.35, (0, 0.03, -0.02), 0, 15, 9, REACH, REST, None, None, 8),
    (1.5, (0, 0.03, -0.02), 0, 15, 9, REACH, REST, None, None, 8),
]
G.update(KEYS=KEYS, LENGTH=1.5, WRIST_ROLL=-120, NAMES=NAMES, FEET_HALF_GAP=0.12,
         ELBOW_HINGE={"Left": (0, 1, 0), "Right": (0, -1, 0)})
G["main"]()
