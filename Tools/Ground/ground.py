"""Draws the ground of endless mode: three surfaces and the noise that mixes them, in one seamless picture.

    python ground.py [--sheet preview.png]

Red is paving, green gravel, blue packed earth; each is how light the surface is, lit from the side the game's sun
is on. Alpha is even noise. The shader Shadow Strike/Ground reads it at several sizes, so nothing repeats in view.
Needs numpy, scipy and Pillow. Writes Assets/_Game/ArtSource/Ground/Ground.png, which is all the game needs.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from scipy.spatial import cKDTree

SIZE, METRES = 1024, 8.0
OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/ArtSource/Ground/Ground.png"
SUN = np.array([0.32, 0.77, -0.56])  # toward it: east, up, south
rng = np.random.default_rng(7)
axis = (np.arange(SIZE) + 0.5) / SIZE
U, V = np.meshgrid(axis, axis)  # east and north
SPOTS = np.stack([U, V], -1).reshape(-1, 2)
SOME = rng.random((130_000, 2))


def noise(low, high, slope=1.0):
    """Seamless noise with waves between two counts across the picture, spread evenly from 0 to 1."""
    f = np.fft.fftfreq(SIZE, 1 / SIZE)
    r = np.hypot(*np.meshgrid(f, f))
    keep = np.where((r >= low) & (r <= high), 1 / np.maximum(r, 1) ** slope, 0)
    n = np.fft.ifft2(np.fft.fft2(rng.standard_normal((SIZE, SIZE))) * keep).real
    ranks = np.empty(SIZE * SIZE)
    ranks[n.ravel().argsort()] = np.linspace(0, 1, SIZE * SIZE)
    return ranks.reshape(SIZE, SIZE)


def stones(count, even):
    """Which stone each spot belongs to, and how far it is from that stone's edge, in metres."""
    points = rng.random((count, 2))
    warp = np.stack([noise(2, 14, 1.3), noise(2, 14, 1.3)], -1).reshape(-1, 2) * (0.35 / np.sqrt(count))
    for _ in range(even):  # pull each point to the middle of its stone
        _, owner = cKDTree(points, boxsize=1).query(SOME)
        away = (SOME - points[owner] + 0.5) % 1 - 0.5
        n = np.maximum(np.bincount(owner, minlength=count), 1)
        points = (points + np.stack([np.bincount(owner, away[:, k], count) / n for k in (0, 1)], -1)) % 1
    near, owner = cKDTree(points, boxsize=1).query((SPOTS + warp) % 1, k=2)
    apart = (points[owner[:, 1]] - points[owner[:, 0]] + 0.5) % 1 - 0.5
    edge = (near[:, 1] ** 2 - near[:, 0] ** 2) / (2 * np.linalg.norm(apart, axis=1))
    return owner[:, 0].reshape(SIZE, SIZE), edge.reshape(SIZE, SIZE) * METRES


def lit(height, strength=1.0):
    """How bright a surface of this height, in metres, is under the sun: 1 where it is flat."""
    step = METRES / SIZE * 2
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / step * strength
    dz = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / step * strength
    return np.clip((-dx * SUN[0] + SUN[1] - dz * SUN[2]) / np.sqrt(dx**2 + dz**2 + 1) / SUN[1], 0.25, 1.7)


fine, rough = noise(60, 400, 0.6), noise(6, 60, 1.0)

owner, edge = stones(105, 3)
top = np.clip((edge - 0.016) / 0.055, 0, 1)
tilt = rng.uniform(-0.012, 0.012, (105, 2))
height = 0.05 * (1 - (1 - top) ** 2) + 0.006 * rough * top + 0.0015 * fine
height += top * (tilt[owner, 0] * np.sin(U * 6 * np.pi) + tilt[owner, 1] * np.sin(V * 6 * np.pi)) * 0.4
paving = gaussian_filter(lit(height), 0.6, mode="wrap") * rng.uniform(0.8, 1.12, 105)[owner] * (0.42 + 0.58 * np.clip(edge / 0.04, 0, 1)) * (0.88 + 0.24 * rough)

owner, edge = stones(5200, 1)
dome = np.sqrt(np.clip(edge / 0.045, 0, 1))
gravel = lit(0.02 * dome, 0.8) * rng.uniform(0.62, 1.2, 5200)[owner] * (0.4 + 0.6 * dome)

tuft = noise(20, 180, 0.9)
earth = lit(0.02 * rough + 0.008 * tuft + 0.002 * fine) * (0.72 + 0.4 * tuft)

picture = np.stack([np.clip(k * 0.6, 0, 1) for k in (paving, gravel, earth)] + [noise(1, 24, 1.6)], -1)
OUT.parent.mkdir(parents=True, exist_ok=True)
Image.fromarray((picture[::-1] * 255).astype(np.uint8)).save(OUT, optimize=True)  # the first row is the north edge
if "--sheet" in sys.argv:
    sheet = np.concatenate([picture[::-1][..., k] for k in range(4)], 1)
    Image.fromarray((sheet * 255).astype(np.uint8)).resize((2048, 512)).save(sys.argv[sys.argv.index("--sheet") + 1])
print("written", OUT)
