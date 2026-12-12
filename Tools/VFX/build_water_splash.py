"""물 튀김 텍스처를 만든다: 물방울 수백 개를 포물선으로 날리고 메타볼로 이어 붙여 물 시트·손가락·방울이 되게 한 4x4 플립북.
사용: python Tools/VFX/build_water_splash.py <출력 폴더>   (numpy, Pillow)
채널: R = 물 두께(디졸브 기준), G = 밝기(굴곡 음영 + 반짝임)"""
import sys
import numpy as np
from PIL import Image

Out = sys.argv[1]
Rng = np.random.default_rng(11)


def Splat(Field, X, Y, R, Stretch, Angle, Weight):
    Size = Field.shape[0]
    Ext = int(R * Stretch * 2.6) + 2
    X0, X1, Y0, Y1 = int(X) - Ext, int(X) + Ext, int(Y) - Ext, int(Y) + Ext
    if X1 < 0 or Y1 < 0 or X0 >= Size or Y0 >= Size:
        return
    X0, Y0, X1, Y1 = max(X0, 0), max(Y0, 0), min(X1, Size - 1), min(Y1, Size - 1)
    Ys, Xs = np.mgrid[Y0:Y1 + 1, X0:X1 + 1]
    Dx, Dy = Xs - X, Ys - Y
    C, Sn = np.cos(Angle), np.sin(Angle)
    U, V = (Dx * C + Dy * Sn) / (R * Stretch), (-Dx * Sn + Dy * C) / R
    Field[Y0:Y1 + 1, X0:X1 + 1] += Weight * np.exp(-(U * U + V * V))


def Shade(Field, Cut):
    Height = np.log1p(Field * 2.5) * 0.8
    Gy, Gx = np.gradient(Height)
    Nz = 1 / np.sqrt(1 + (Gx * 9) ** 2 + (Gy * 9) ** 2)
    Nx, Ny = -Gx * 9 * Nz, -Gy * 9 * Nz
    Diffuse = np.clip(Nx * -0.35 + Ny * -0.75 + Nz * 0.55, 0, 1)
    Spec = np.clip(Nx * -0.3 + Ny * -0.6 + Nz * 0.74, 0, 1) ** 24
    Rim = (1 - Nz) * 0.45
    Light = np.clip(0.02 + Diffuse ** 2 * 0.45 + Rim * 0.5 + Spec * 0.9, 0, 1)
    Thick = np.clip(Field / (Cut * 4), 0, 1)
    return Thick, Light


def Down(A, F):
    H, W = A.shape
    return A.reshape(H // F, F, W // F, F).mean((1, 3))


def Save(Name, R, G, Alpha=None):
    Img = np.dstack([R, G, np.zeros_like(R)] + ([Alpha] if Alpha is not None else []))
    Image.fromarray((np.clip(Img, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{Out}/{Name}.png")


def Splash(Grid=4, Cell=256, Sup=2):
    Size = Cell * Sup
    N = 3600
    Angle = np.where(Rng.random(N) < 0.75, Rng.choice(Rng.uniform(-1, 1, 34), N) + Rng.normal(0, 0.022, N), Rng.uniform(-1, 1, N))
    # 각도가 비슷한 물끼리 비슷한 속도로 날아야 시트와 손가락 모양이 이어진다
    K = np.arange(1, 12)
    Amp, Phase = Rng.uniform(0.3, 1, 11) / K ** 0.1, Rng.uniform(0, 6.28, 11)
    Finger = sum(A * np.sin(Angle * (2.2 * k) + P) for A, k, P in zip(Amp, K, Phase))
    Finger = (Finger - Finger.min()) / np.ptp(Finger)
    Lead = Rng.beta(2.4, 1.5, N)
    Speed = (0.45 + 0.55 * Finger) * (0.22 + 0.78 * Lead)
    Tilt = Angle * 0.95 + Rng.normal(0, 0.05, N)
    Vx, Vy = np.sin(Tilt) * Speed * 1.75, np.cos(Tilt) * Speed * 3.1
    Rad = np.where(Lead > 0.8, Rng.uniform(0.003, 0.009, N), Rng.uniform(0.005, 0.0125, N))
    Sheet = np.zeros((2, Grid * Cell, Grid * Cell))
    for F in range(Grid * Grid):
        T = 0.06 + F / (Grid * Grid - 1) * 0.72
        Field = np.zeros((Size, Size))
        X = Angle * 0.045 + Vx * T * 0.62
        Y = Vy * T - 2.6 * T * T
        Wvx, Wvy = Vx * 0.62, Vy - 5.2 * T
        for I in range(N):
            if Y[I] < -0.02:
                continue
            # 시간이 갈수록 시트가 얇아져 방울로 갈라진다
            R = Rad[I] * (1.15 - 0.62 * T) * Size
            V = np.hypot(Wvx[I], Wvy[I])
            Splat(Field, (0.5 + X[I]) * Size, (0.9 - Y[I]) * Size, max(R, 1.1), 1 + min(V, 2.2) * 1.1, np.arctan2(-Wvy[I], Wvx[I]), 0.55)
        Edge = np.clip(np.minimum.reduce([np.arange(Size), np.arange(Size)[::-1]]) / (Size * 0.04), 0, 1)
        Field *= Edge[None, :] * np.clip(np.minimum(np.arange(Size) / (Size * 0.04), (Size * 0.95 - np.arange(Size)) / (Size * 0.09)), 0, 1)[:, None]
        Th, Li = Shade(Field, 0.3)
        Row, Col = divmod(F, Grid)
        Sheet[0, Row * Cell:(Row + 1) * Cell, Col * Cell:(Col + 1) * Cell] = Down(Th, Sup)
        Sheet[1, Row * Cell:(Row + 1) * Cell, Col * Cell:(Col + 1) * Cell] = Down(Li, Sup)
    Save("T_FX_WaterSplash", *Sheet)


def Drops(Grid=2, Cell=128, Sup=2):
    Sheet = np.zeros((2, Grid * Cell, Grid * Cell))
    for F in range(Grid * Grid):
        Size = Cell * Sup
        Field = np.zeros((Size, Size))
        for _ in range(3 + F * 2):
            Splat(Field, Size * Rng.normal(0.5, 0.09), Size * Rng.normal(0.5, 0.13), Size * Rng.uniform(0.05, 0.12), Rng.uniform(1, 1.5), Rng.uniform(0, 3.1), 0.8)
        Th, Li = Shade(Field, 0.3)
        Row, Col = divmod(F, Grid)
        Sheet[0, Row * Cell:(Row + 1) * Cell, Col * Cell:(Col + 1) * Cell] = Down(Th, Sup)
        Sheet[1, Row * Cell:(Row + 1) * Cell, Col * Cell:(Col + 1) * Cell] = Down(Li, Sup)
    Save("T_FX_WaterDrops", *Sheet)


def Noise(Size, Base, Octaves=5):
    Total, Scale = np.zeros((Size, Size)), 0
    for O in range(Octaves):
        N = Base * 2 ** O
        Small = Image.fromarray(Rng.random((N + 1, N + 1)).astype(np.float32))
        Total += np.asarray(Small.resize((Size, Size), Image.BICUBIC)) * 0.55 ** O
        Scale += 0.55 ** O
    return Total / Scale


def MistAndRing(Size=256):
    Ys, Xs = (np.mgrid[0:Size, 0:Size] + 0.5) / Size * 2 - 1
    Dist = np.hypot(Xs, Ys)
    N = Noise(Size, 4)
    Puff = np.clip(1 - Dist, 0, 1) ** 1.3 * np.clip((N - 0.3) * 2.2, 0, 1)
    Save("T_FX_WaterMist", Puff, np.full_like(Puff, 0.75))
    Wobble = Dist + (Noise(Size, 5) - 0.5) * 0.16
    Ring = np.exp(-((Wobble - 0.74) / 0.07) ** 2) + 0.45 * np.exp(-((Wobble - 0.5) / 0.05) ** 2)
    Ring *= np.clip((Noise(Size, 10) - 0.28) * 2.6, 0, 1) * np.clip((1 - Dist) * 12, 0, 1)
    Save("T_FX_WaterRing", Ring, np.clip(0.55 + Ring * 0.4, 0, 1))


Splash()
Drops()
MistAndRing()
