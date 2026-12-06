"""Video -> MediaPipe 3D pose JSON for MocapJsonToHumanoidClip (Unity).

usage: python extract_pose.py <video> <pose_landmarker.task> <out.json> [--overlay out.mp4] [--sigma 2.5]
                               [--flip 0-1.65 --bridge 0.15]
Output points are already in Unity space: metres, character faces +Z, Y up, origin = hip centre.
--flip START-END (s): re-read those frames as the same silhouette seen from behind (depth negated, left/right swapped).
--bridge SEC: frames right after the flip range are replaced by an eased blend to the first frame after it.
"""
import argparse, json
import cv2
import numpy as np
import mediapipe as mp
from mediapipe.tasks.python import vision, BaseOptions

MIRROR = [0, 4, 5, 6, 1, 2, 3, 8, 7, 10, 9, 12, 11, 14, 13, 16, 15, 18, 17, 20, 19, 22, 21,
          24, 23, 26, 25, 28, 27, 30, 29, 32, 31]

EDGES = [(11, 12), (11, 13), (13, 15), (12, 14), (14, 16), (11, 23), (12, 24), (23, 24),
         (23, 25), (25, 27), (27, 31), (24, 26), (26, 28), (28, 32), (0, 11), (0, 12)]


def smooth(a, w, sigma):
    # Visibility-weighted gaussian over time so low-confidence frames lean on their neighbours.
    if sigma <= 0:
        return a
    r = int(sigma * 3)
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2)
    out = np.empty_like(a)
    n = len(a)
    for t in range(n):
        lo, hi = max(0, t - r), min(n, t + r + 1)
        kw = k[lo - t + r:hi - t + r][:, None] * w[lo:hi]
        out[t] = (a[lo:hi] * kw[..., None]).sum(0) / np.maximum(kw.sum(0), 1e-6)[:, None]
    return out


def main():
    p = argparse.ArgumentParser()
    p.add_argument("video"); p.add_argument("model"); p.add_argument("out")
    p.add_argument("--overlay"); p.add_argument("--sigma", type=float, default=2.5)
    p.add_argument("--flip"); p.add_argument("--bridge", type=float, default=0.0)
    a = p.parse_args()

    cap = cv2.VideoCapture(a.video)
    fps = cap.get(cv2.CAP_PROP_FPS) or 30.0
    opts = vision.PoseLandmarkerOptions(base_options=BaseOptions(model_asset_path=a.model),
                                        running_mode=vision.RunningMode.VIDEO, num_poses=1)
    world, img, vis, frames = [], [], [], []
    with vision.PoseLandmarker.create_from_options(opts) as det:
        i = 0
        while True:
            ok, f = cap.read()
            if not ok:
                break
            res = det.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB, data=cv2.cvtColor(f, cv2.COLOR_BGR2RGB)),
                                       int(i * 1000 / fps))
            if res.pose_world_landmarks:
                wl, il = res.pose_world_landmarks[0], res.pose_landmarks[0]
                world.append([[l.x, l.y, l.z] for l in wl])
                img.append([[l.x * f.shape[1], l.y * f.shape[0]] for l in il])
                vis.append([l.visibility for l in wl])
            else:
                world.append(world[-1] if world else [[0, 0, 0]] * 33)
                img.append(img[-1] if img else [[0, 0]] * 33)
                vis.append([0.0] * 33)
            if a.overlay:
                frames.append(f)
            i += 1
    if not world:
        raise SystemExit("no frames read")

    world, img, vis = np.array(world, dtype=float), np.array(img, dtype=float), np.array(vis, dtype=float)
    if a.flip:
        s, e = (int(round(float(v) * fps)) for v in a.flip.split("-"))
        e = min(e, len(world))
        world[s:e] = world[s:e][:, MIRROR] * np.array([1.0, 1.0, -1.0])
        img[s:e], vis[s:e] = img[s:e][:, MIRROR], vis[s:e][:, MIRROR]
        b = min(int(round(a.bridge * fps)), len(world) - e - 1)
        if b > 0 and e > 0:
            for k in range(b):
                t = (k + 1) / (b + 1)
                t = t * t * (3 - 2 * t)
                world[e + k] = (1 - t) * world[e - 1] + t * world[e + b]
                img[e + k] = (1 - t) * img[e - 1] + t * img[e + b]

    w = np.clip(vis, 0.05, 1.0)
    W = smooth(world, w, a.sigma)
    I = smooth(img, w, a.sigma)

    # MediaPipe: x image-right, y down, z away from camera (subject faces camera). Unity: rotate 180 deg about Y, flip Y.
    U = np.stack([-W[..., 0], -W[..., 1], -W[..., 2]], -1)

    # Root offset from the 2D hip track, scaled by metres-per-pixel of the shoulder->ankle span.
    hip2 = (I[:, 23] + I[:, 24]) / 2
    span_px = np.linalg.norm((I[:, 11] + I[:, 12]) / 2 - (I[:, 27] + I[:, 28]) / 2, axis=1)
    span_m = np.linalg.norm((W[:, 11] + W[:, 12]) / 2 - (W[:, 27] + W[:, 28]) / 2, axis=1)
    mpp = float(np.median(span_m / np.maximum(span_px, 1)))
    d = (hip2 - hip2[0]) * mpp
    root = np.stack([-d[:, 0], -d[:, 1], np.zeros(len(d))], -1)  # camera-right -> character-left after the 180 turn

    json.dump({"fps": fps, "frameCount": len(U), "source": a.video,
               "frames": [{"p": [round(v, 4) for v in U[t].ravel().tolist()],
                           "v": [round(float(v), 3) for v in vis[t]],
                           "root": [round(v, 4) for v in root[t].tolist()]} for t in range(len(U))]},
              open(a.out, "w"))
    print(f"{len(U)} frames @ {fps:.1f}fps, mean visibility {np.mean(vis):.2f}, m/px {mpp:.4f}")

    if a.overlay:
        h, wd = frames[0].shape[:2]
        vw = cv2.VideoWriter(a.overlay, cv2.VideoWriter_fourcc(*"mp4v"), fps, (wd, h))
        for t, f in enumerate(frames):
            for s, e in EDGES:
                cv2.line(f, tuple(map(int, I[t, s])), tuple(map(int, I[t, e])), (0, 255, 255), 3)
            vw.write(f)
        vw.release()


if __name__ == "__main__":
    main()
