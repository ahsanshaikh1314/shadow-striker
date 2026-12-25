"""Draws what endless mode's walls and crates are made of, in one seamless picture of 4 by 4 metres.

    python walls.py [--sheet preview.png]

Red is masonry: courses of uneven blocks with mortar, chips and cracks, lit from above. Green is weathered boards.
Blue is where dirt and moss gather, alpha is even noise. The shader Shadow Strike/Room reads it.
Needs numpy, scipy and Pillow. Writes Assets/_Game/ArtSource/Ground/Walls.png, which is all the game needs.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from scipy.spatial import cKDTree

SIZE, METRES = 1024, 4.0
OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/ArtSource/Ground/Walls.png"
SUN = np.array([0.3, 0.72, 0.62])  # toward the light: to the right, out of the wall, up
rng = np.random.default_rng(11)
axis = (np.arange(SIZE) + 0.5) / SIZE
U, V = np.meshgrid(axis, axis)  # along the wall and up it


def noise(low, high, slope=1.0, stretch=1.0):
    """Seamless noise spread evenly from 0 to 1; stretch draws it out along the wall."""
    f = np.fft.fftfreq(SIZE, 1 / SIZE)
    fx, fy = np.meshgrid(f * stretch, f)
    r = np.hypot(fx, fy)
    keep = np.where((r >= low) & (r <= high), 1 / np.maximum(r, 1) ** slope, 0)
    n = np.fft.ifft2(np.fft.fft2(rng.standard_normal((SIZE, SIZE))) * keep).real
    ranks = np.empty(SIZE * SIZE)
    ranks[n.ravel().argsort()] = np.linspace(0, 1, SIZE * SIZE)
    return ranks.reshape(SIZE, SIZE)


def lit(height, strength=1.0):
    step = METRES / SIZE * 2
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / step * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / step * strength
    return np.clip((-dx * SUN[0] + SUN[1] - dy * SUN[2]) / np.sqrt(dx**2 + dy**2 + 1) / SUN[1], 0.2, 1.9)


fine, rough = noise(50, 380, 0.6), noise(5, 60, 1.0)
u = (U + (noise(3, 30, 1.2) - 0.5) * 0.02) % 1
v = (V + (noise(3, 30, 1.2) - 0.5) * 0.016) % 1

# Courses of different heights, each cut into blocks of different lengths.
cuts = np.sort(np.concatenate([[0], np.cumsum(rng.uniform(0.7, 1.35, 9))]))
cuts /= cuts[-1]
edge, tone, lean, cracked = (np.zeros((SIZE, SIZE)) for _ in range(4))
for low, high in zip(cuts[:-1], cuts[1:]):
    row = (v >= low) & (v < high)
    count = rng.integers(4, 7)
    ends = np.cumsum(rng.uniform(0.6, 1.4, count))
    ends = ends / ends[-1]
    along = (u + rng.random()) % 1
    for left, right in zip(np.concatenate([[0], ends[:-1]]), ends):
        block = row & (along >= left) & (along < right)
        sides = np.minimum(np.minimum(along - left, right - along), np.minimum(v - low, high - v)) * METRES
        edge[block] = sides[block]
        tone[block] = rng.uniform(0.74, 1.14)
        lean[block] = rng.uniform(-1, 1)
        cracked[block] = rng.random() < 0.3

chipped = np.clip(edge - 0.045 * np.clip(noise(8, 70, 0.9) - 0.62, 0, 1) / 0.38, 0, 1)  # corners and edges broken away
face = np.clip((chipped - 0.012) / 0.05, 0, 1)
points = rng.random((90, 2))
near, _ = cKDTree(points, boxsize=1).query(np.stack([u, v], -1).reshape(-1, 2), k=2)
seam = (near[:, 1] - near[:, 0]).reshape(SIZE, SIZE) * METRES
crack = np.exp(-((seam / 0.012) ** 2)) * cracked * (noise(3, 20) > 0.35)
pits = np.clip(noise(40, 160, 0.4) - 0.93, 0, 1) / 0.07
height = 0.06 * (1 - (1 - face) ** 2) + 0.011 * rough * face + 0.002 * fine + 0.006 * lean * V * face - 0.03 * crack - 0.012 * pits
stone = gaussian_filter(lit(height), 0.6, mode="wrap") * tone * (0.36 + 0.64 * np.clip(chipped / 0.035, 0, 1)) * (0.84 + 0.3 * rough) * (1 - 0.55 * crack)

# Boards a quarter of a metre wide, their grain drawn out along them.
boards = 16
board = (V * boards).astype(int) % boards
within = V * boards % 1
grain = noise(20, 300, 0.7, stretch=9.0)
broad = noise(4, 40, 1.0, stretch=6.0)
gap = np.clip(np.minimum(within, 1 - within) / 0.06, 0, 1)
wood = lit(0.012 * np.sqrt(gap) + 0.0035 * grain, 1.0) * rng.uniform(0.78, 1.12, boards)[board] * (0.35 + 0.65 * gap) * (0.72 + 0.34 * grain + 0.2 * broad)

picture = np.stack([np.clip(k * 0.6, 0, 1) for k in (stone, wood)] + [0.55 * noise(2, 30, 1.4) + 0.45 * noise(20, 160, 0.8), noise(1, 20, 1.5)], -1)
OUT.parent.mkdir(parents=True, exist_ok=True)
Image.fromarray((picture[::-1] * 255).astype(np.uint8)).save(OUT, optimize=True)  # the first row is the top
if "--sheet" in sys.argv:
    sheet = np.concatenate([picture[::-1][..., k] for k in range(4)], 1)
    Image.fromarray((sheet * 255).astype(np.uint8)).resize((2048, 512)).save(sys.argv[sys.argv.index("--sheet") + 1])
print("written", OUT)
