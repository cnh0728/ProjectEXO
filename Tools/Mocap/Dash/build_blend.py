"""Builds FinalBoss_Dash.blend: low draw stance, still beat, flash dash with a passing slash, held finish (DEC-141, DEC-208).

usage: blender -b --factory-startup -P build_blend.py -- <SK_FinalBoss.fbx> <out.blend>
Shares the rig, IK and export code of ../PhaseAwaken/build_blend.py; only the key table differs.
Times follow FB_P08a in DA_Enemy_FinalBoss: 0.95 s launch, 1.33 s stop.
"""
import os
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = open(os.path.join(HERE, "..", "PhaseAwaken", "build_blend.py"), encoding="utf-8").read()
SRC = SRC.replace("phase_awaken_edit", "dash_edit").replace("A_FinalBoss_PhaseAwaken", "A_FinalBoss_FlashDash").replace('"rootXZInPose": False', '"rootXZInPose": True')
G = {"__name__": "dash", "__file__": __file__}
exec(compile(SRC[:SRC.rindex("main()")], "PhaseAwaken/build_blend.py", "exec"), G)

READY, BACK, OUT_DOWN = G["READY"], G["BACK_DOWN"], G["OUT_DOWN"]
GAP = G["FEET_HALF_GAP"]
DRAW_R = ((-0.55, -0.75, 0.45), 0.62, (0.6, -0.5, 0.6))     # fan hand at the left hip
DRAW_L = ((0.05, -1, 0.1), 0.62, (0.5, -0.3, -1))
SLASH_R = ((1, -0.05, 0.55), 0.95, (0.3, -1, -0.2))
END_R = ((1, 0.1, -0.35), 0.97, (0.2, -1, 0.2))
TRAIL_L = ((0.7, -0.5, -0.8), 0.85, BACK)


def foot(side, forward, yaw=0, wide=0.0):
    sign = -1 if side == "L" else 1
    return (sign * wide, forward, yaw)


# time, hips (dx, dy, dz), yaw, lean, twist, right arm, left arm, left foot, right foot, head nod (- = up)
KEYS = [
    (0.0, (0, 0, 0), 0, 2, 0, READY, READY, foot("L", 0), foot("R", 0), 0),
    (0.3, (0, -0.1, -0.22), 0, 28, 22, DRAW_R, DRAW_L, foot("L", -0.35, 20), foot("R", 0.15), -14),
    (0.6, (0, -0.16, -0.46), 0, 46, 36, DRAW_R, DRAW_L, foot("L", -0.6, 30), foot("R", 0.3), -32),
    (0.9, (0, -0.2, -0.5), 0, 50, 40, DRAW_R, DRAW_L, foot("L", -0.6, 30), foot("R", 0.3), -36),
    (1.0, (0, 0.12, -0.42), 0, 60, 26, DRAW_R, DRAW_L, foot("L", -0.75, 10), foot("R", 0.55), -44),
    (1.13, (0, 0.12, -0.42), 0, 52, -12, SLASH_R, TRAIL_L, foot("L", -0.7, 10), foot("R", 0.6), -38),
    (1.27, (0, 0.1, -0.46), 0, 42, -38, END_R, TRAIL_L, foot("L", -0.65, 10), foot("R", 0.6), -28),
    (1.75, (0, 0.08, -0.44), 0, 36, -40, END_R, TRAIL_L, foot("L", -0.6, 10), foot("R", 0.5), -24),
    (2.15, (0, 0.02, -0.15), 0, 14, -12, READY, READY, foot("L", -0.2), foot("R", 0.15), -6),
    (2.4, (0, 0, 0), 0, 2, 0, READY, READY, foot("L", 0), foot("R", 0), 0),
]
G.update(KEYS=KEYS, LENGTH=2.4)
G["main"]()
