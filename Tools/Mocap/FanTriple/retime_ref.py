"""Retimes the reference video so its three fan thrusts land on the clip's launch times (0.9, 1.5, 2.1 s of 2.8 s).

usage: python retime_ref.py <original.mp4> <out.mp4>
"""
import sys
import cv2
import numpy as np

# (clip time, video time): start, hit 1, hit 2, hit 3, end of the spin — read off the original by eye.
TIME_MAP = [(0.0, 0.2), (0.9, 1.13), (1.5, 1.6), (2.1, 3.2), (2.8, 4.0)]
FPS = 30

src, out = sys.argv[1], sys.argv[2]
cap = cv2.VideoCapture(src)
frames = []
while True:
    ok, img = cap.read()
    if not ok:
        break
    frames.append(img)
src_fps = cap.get(cv2.CAP_PROP_FPS) or 30
h, w = frames[0].shape[:2]
n = int(round(TIME_MAP[-1][0] * FPS)) + 1
writer = cv2.VideoWriter(out, cv2.VideoWriter_fourcc(*"mp4v"), FPS, (w, h))
for f in range(n):
    t = np.interp(f / FPS, [a for a, _ in TIME_MAP], [b for _, b in TIME_MAP])
    img = frames[min(int(round(t * src_fps)), len(frames) - 1)].copy()
    cv2.putText(img, f"clip {f / FPS:.2f}s", (20, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.4, (0, 255, 255), 3)
    writer.write(img)
writer.release()
print("wrote", out, n, "frames")
