"""Draws the ground of both modes: three surfaces, which way each one leans, and the noise that mixes them.

    python ground.py [--sheet preview.png]

Three seamless pictures, each 8 m across, go to Assets/_Game/ArtSource/Ground, which is all the game needs:

  Ground.png         red paving, green gravel, blue packed earth: how light each surface is, with no sun on it.
                     Alpha is even noise, which the shader reads at several sizes so that nothing repeats in view.
  GroundNormals.png  normal maps: how far paving (red, green) and gravel (blue, alpha) lean east and north.
  GroundRelief.png   the same for packed earth (red, green) and for the ripples on standing water (blue, alpha).

The shader Shadow Strike/Ground lights the surfaces from the normal maps as the game runs. Needs numpy, scipy
and Pillow.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from scipy.spatial import cKDTree

SIZE, METRES = 1024, 8.0
OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/ArtSource/Ground"
SUN = np.array([0.32, 0.77, -0.56])  # toward it: east, up, south. Only for keeping the old brightness.
rng = np.random.default_rng(7)
extra = np.random.default_rng(11)  # for the normal maps' own detail, so that the floor's layout stays as it was
axis = (np.arange(SIZE) + 0.5) / SIZE
U, V = np.meshgrid(axis, axis)  # east and north
SPOTS = np.stack([U, V], -1).reshape(-1, 2)
SOME = rng.random((130_000, 2))


def noise(low, high, slope=1.0, draw=rng):
    """Seamless noise with waves between two counts across the picture, spread evenly from 0 to 1."""
    f = np.fft.fftfreq(SIZE, 1 / SIZE)
    r = np.hypot(*np.meshgrid(f, f))
    keep = np.where((r >= low) & (r <= high), 1 / np.maximum(r, 1) ** slope, 0)
    n = np.fft.ifft2(np.fft.fft2(draw.standard_normal((SIZE, SIZE))) * keep).real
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


def slopes(height, strength=1.0):
    """How a surface of this height, in metres, leans: its change to the east and to the north."""
    step = METRES / SIZE * 2
    smooth = gaussian_filter(height, 0.7, mode="wrap")  # a corner sharper than a texel only shimmers
    dx = (np.roll(smooth, -1, 1) - np.roll(smooth, 1, 1)) / step * strength
    dz = (np.roll(smooth, -1, 0) - np.roll(smooth, 1, 0)) / step * strength
    return dx, dz


def normal(height, strength=1.0):
    """The east and north parts of the surface's normal, stored from 0 to 1 with a half for level."""
    dx, dz = slopes(height, strength)
    length = np.sqrt(dx**2 + dz**2 + 1)
    return np.stack([-dx / length, -dz / length], -1) * 0.5 + 0.5


def brightness(height, strength=1.0):
    """What a sun would average over this surface: the colours are kept as light as when it was painted in."""
    dx, dz = slopes(height, strength)
    return np.clip((-dx * SUN[0] + SUN[1] - dz * SUN[2]) / np.sqrt(dx**2 + dz**2 + 1) / SUN[1], 0.25, 1.7).mean()


def save(name, channels):
    OUT.mkdir(parents=True, exist_ok=True)
    picture = np.clip(channels, 0, 1)[::-1]  # the first row is the north edge
    Image.fromarray((picture * 255 + 0.5).astype(np.uint8)).save(OUT / name, optimize=True)


fine, rough = noise(60, 400, 0.6), noise(6, 60, 1.0)

owner, edge = stones(105, 3)
top = np.clip((edge - 0.016) / 0.055, 0, 1)
tilt = rng.uniform(-0.012, 0.012, (105, 2))
height = 0.05 * (1 - (1 - top) ** 2) + 0.006 * rough * top + 0.0015 * fine
height += top * (tilt[owner, 0] * np.sin(U * 6 * np.pi) + tilt[owner, 1] * np.sin(V * 6 * np.pi)) * 0.4
# Worn stone is never flat: broad hollows, grain and here and there a chip knocked out.
chips = np.clip((noise(20, 70, 0.9, extra) - 0.86) / 0.1, 0, 1)
height += top * (0.006 * noise(30, 140, 0.8, extra) + 0.0022 * fine - 0.009 * chips)
paving = rng.uniform(0.8, 1.12, 105)[owner] * (0.42 + 0.58 * np.clip(edge / 0.04, 0, 1)) * (0.88 + 0.24 * rough) * (1 - 0.14 * chips) * brightness(height)
leans = [normal(height, 1.15)]

owner, edge = stones(5200, 1)
dome = np.sqrt(np.clip(edge / 0.045, 0, 1))
gravel = rng.uniform(0.62, 1.2, 5200)[owner] * (0.4 + 0.6 * dome) * brightness(0.02 * dome, 0.8)
loose = 0.032 * dome * extra.uniform(0.6, 1.3, 5200)[owner]  # no two pebbles lie equally high
leans.append(normal(loose + 0.0015 * fine, 1.5))

tuft = noise(20, 180, 0.9)
pebbles = np.clip((noise(40, 110, 0.5, extra) - 0.88) / 0.1, 0, 1)
ground = 0.02 * rough + 0.008 * tuft + 0.002 * fine + 0.007 * pebbles
earth = (0.72 + 0.4 * tuft) * (1 + 0.18 * pebbles) * brightness(ground)
leans.append(normal(ground, 1.3))

picture = np.stack([paving * 0.6, gravel * 0.6, earth * 0.6, noise(1, 24, 1.6)], -1)
ripples = normal(0.0045 * noise(14, 60, 1.2, extra), 1.0)
save("Ground.png", picture)
save("GroundNormals.png", np.concatenate(leans[:2], -1))
save("GroundRelief.png", np.concatenate([leans[2], ripples], -1))
if "--sheet" in sys.argv:
    normals = [np.dstack([k, np.sqrt(np.clip(1 - ((k * 2 - 1) ** 2).sum(-1), 0, 1)) * 0.5 + 0.5]) for k in (*leans, ripples)]
    rows = [np.concatenate([np.dstack([picture[..., k]] * 3)[::-1] for k in range(4)], 1), np.concatenate([n[::-1] for n in normals], 1)]
    Image.fromarray((np.clip(np.concatenate(rows, 0), 0, 1) * 255).astype(np.uint8)).resize((2048, 1024)).save(sys.argv[sys.argv.index("--sheet") + 1])
print("written", OUT, "means", np.round(np.clip(picture, 0, 1).reshape(-1, 4).mean(0), 3))
