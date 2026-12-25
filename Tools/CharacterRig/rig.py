"""
Gives the four statue models in "Possible Assets" a skeleton, and writes them where the Unity builder reads them.
Needs numpy, scipy and Pillow. Run from anywhere:

    python rig.py                 all of them, into Assets/_Game/ArtSource/Characters
    python rig.py cyber-ninja     only one
    python rig.py --sheet out.png also draws each in a T-pose, running and striking

The joints were placed by eye. x is the model's own left (+) and right (-), y up, z forward.
"""
import io, json, os, struct, sys
import numpy as np, scipy.sparse as sp, scipy.sparse.linalg as sl
from scipy.sparse.csgraph import connected_components, dijkstra
from PIL import Image, ImageDraw

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Game", "ArtSource", "Characters")

# joints: middle line, then [right side, left side].
# side: the line between arm and body as seen from the front, (x, y) from the armpit down; [right, left].
# cut: things held in a hand and removed: from, to, thickness, and how much of the way along is inside the fist.
# gone: also removed, everything beyond these x and below these y: (side, x, y).
# low: no arm reaches below this.
# spare: red and silver are armour, never part of what is held, so a cut passing close to them leaves them.
# stay: pieces that belong to one bone whatever they touch: from, to, thickness, bone.
MODELS = {
    "cyber-ninja": dict(file="cyber-ninja-character.glb",
        hips=(.055, .0, -.23), spine=(.055, .15, -.22), chest=(.055, .33, -.23), neck=(.055, .62, -.27), head=(.055, .70, -.24), top=(.055, .94, -.23),
        arm=[[(-.17, .55, -.28), (-.26, .30, -.30), (-.345, .09, -.25), (-.36, -.05, -.22)], [(.28, .55, -.28), (.38, .30, -.30), (.46, .09, -.25), (.46, -.08, -.22)]],
        leg=[[(-.07, .02, -.24), (-.14, -.42, -.25), (-.195, -.84, -.31), (-.205, -.92, -.17)], [(.18, .02, -.24), (.25, -.42, -.25), (.31, -.84, -.31), (.315, -.92, -.17)]],
        side=[[(-.125, .45), (-.27, .0)], [(.235, .45), (.38, .0)]],
        cut=[((-.33, .04, -.51), (-.52, -.46, .51), .075, (.18, .34))],
        stay=[((.30, .85, -.44), (.0, .0, -.46), .07, "Chest")]),
    "cyber-samurai": dict(file="cyber-samurai-character.glb",
        hips=(.135, .04, -.05), spine=(.135, .17, -.04), chest=(.135, .33, -.04), neck=(.135, .60, -.06), head=(.135, .66, -.04), top=(.135, .86, -.04),
        arm=[[(-.07, .52, -.09), (-.17, .27, -.11), (-.24, .03, -.02), (-.25, -.10, .01)], [(.34, .52, -.09), (.46, .27, -.11), (.54, .03, -.02), (.56, -.10, .0)]],
        leg=[[(.04, .0, -.06), (-.06, -.47, -.03), (-.10, -.84, -.11), (-.12, -.92, .05)], [(.24, .0, -.06), (.34, -.47, -.03), (.39, -.84, -.11), (.41, -.92, .05)]],
        side=[[(-.055, .42), (-.185, .0)], [(.33, .42), (.465, .0)]],
        cut=[((-.12, .13, -.30), (-.63, -.53, .30), .06, (.24, .42))],
        gone=[(-1, -.275, -.105), (1, .575, -.125)], spare=True),
    "samurai-mech": dict(file="armored-samurai-mech.glb",
        hips=(.0, .12, -.12), spine=(.0, .24, -.12), chest=(.0, .38, -.12), neck=(.0, .64, -.12), head=(.0, .68, -.10), top=(.0, .84, -.08),
        arm=[[(-.32, .58, -.15), (-.40, .27, -.14), (-.455, .05, -.10), (-.46, -.08, -.04)], [(.32, .58, -.15), (.40, .27, -.14), (.455, .05, -.10), (.46, -.08, -.04)]],
        leg=[[(-.12, .08, -.11), (-.235, -.36, -.12), (-.30, -.76, -.15), (-.33, -.90, .02)], [(.12, .08, -.11), (.235, -.36, -.12), (.30, -.76, -.15), (.33, -.90, .02)]],
        side=[[(-.225, .46), (-.35, .0)], [(.225, .46), (.35, .0)]]),
    "stylized-ninja": dict(file="stylized-ninja-character.glb",
        hips=(-.05, .0, .15), spine=(-.06, .14, .17), chest=(-.08, .30, .19), neck=(-.09, .62, .24), head=(-.09, .68, .32), top=(-.09, .94, .34),
        arm=[[(-.33, .53, .20), (-.50, .29, .24), (-.62, .06, .45), (-.66, -.10, .52)], [(.17, .53, .20), (.42, .34, .24), (.41, .05, .45), (.40, -.10, .51)]],
        leg=[[(-.17, -.05, .12), (-.54, -.40, .06), (-.51, -.82, -.20), (-.64, -.91, -.13)], [(.08, -.05, .15), (.40, -.40, .44), (.565, -.82, .38), (.61, -.92, .55)]],
        side=[[(-.29, .40), (-.44, .05)], [(.20, .40), (.31, .05)]], low=-.165,
        stay=[((-.55, .92, .08), (.75, -.14, -.17), .075, "Chest"), ((-.03, .23, .30), (.30, .03, -.10), .05, "Hips"), ((.0, .22, -.12), (.2, .08, -.68), .06, "Hips")]),
}


# ------------------------------------------------------------------------------------------- reading

def read_glb(path):
    d = open(path, "rb").read()
    n = struct.unpack("<I", d[12:16])[0]
    j, b = json.loads(d[20:20 + n]), d[28 + n:]

    def view(i):
        v = j["bufferViews"][i]
        return b[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]

    def acc(i):
        a = j["accessors"][i]
        k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        t = {5126: "<f4", 5125: "<u4", 5123: "<u2"}[a["componentType"]]
        return np.frombuffer(view(a["bufferView"]), t, a["count"] * k, a.get("byteOffset", 0)).reshape(a["count"], k)

    p = j["meshes"][0]["primitives"][0]
    at = p["attributes"]
    base = j["textures"][j["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]
    picture = Image.open(io.BytesIO(view(j["images"][base]["bufferView"]))).convert("RGB")
    return (acc(at["POSITION"]).astype(float), acc(at["NORMAL"]).astype(float), acc(at["TEXCOORD_0"]).astype(float),
            acc(p["indices"]).reshape(-1, 3).astype(int), picture)


def menu_pictures(name):
    """The model's own pictures, at full size and untouched, for the close look the main menu gives the player's skins."""
    d = open(os.path.join(ROOT, "Possible Assets", MODELS[name]["file"]), "rb").read()
    n = struct.unpack("<I", d[12:16])[0]
    j, b = json.loads(d[20:20 + n]), d[28 + n:]
    material = j["materials"][0]
    for what, texture in (("color", material["pbrMetallicRoughness"]["baseColorTexture"]), ("normal", material["normalTexture"]),
                          ("orm", material["pbrMetallicRoughness"]["metallicRoughnessTexture"])):
        image = j["images"][j["textures"][texture["index"]]["source"]]
        view = j["bufferViews"][image["bufferView"]]
        start = view.get("byteOffset", 0)
        kind = "png" if image["mimeType"] == "image/png" else "jpg"
        open(os.path.join(OUT, f"{name}_menu_{what}.{kind}"), "wb").write(b[start:start + view["byteLength"]])


# ------------------------------------------------------------------------------------------- the skeleton

def bones(m):
    """name, joint, where it points, parent"""
    b = [("Hips", m["hips"], m["spine"], -1), ("Spine", m["spine"], m["chest"], 0), ("Chest", m["chest"], m["neck"], 1),
         ("Neck", m["neck"], m["head"], 2), ("Head", m["head"], m["top"], 3)]
    for s, side in enumerate(("Right", "Left")):
        for names, joints, parent in ((("UpperArm", "LowerArm", "Hand"), m["arm"][s], 2), (("UpperLeg", "LowerLeg", "Foot"), m["leg"][s], 0)):
            for k, name in enumerate(names):
                b.append((side + name, joints[k], joints[k + 1], parent if k == 0 else len(b) - 1))
    return b


def along(P, a, e):
    a, e = np.array(a, float), np.array(e, float)
    d = e - a
    t = ((P - a) @ d) / (d @ d)
    return t, np.linalg.norm(P - (a + np.clip(t, 0, 1)[:, None] * d), axis=1)


def weigh(P, F, B, m):
    # Work on the closed surface: vertices split along texture seams are one point here.
    key, inv = np.unique(np.round(P, 4), axis=0, return_inverse=True)
    inv = inv.reshape(-1)
    G = inv[F]
    G = G[(G[:, 0] != G[:, 1]) & (G[:, 1] != G[:, 2]) & (G[:, 0] != G[:, 2])]
    n, names = len(key), [b[0] for b in B]
    D = np.stack([along(key, b[1], b[2])[1] for b in B], 1)

    # Which bones a point may belong to. The arm hangs beside the body and touches it in places.
    allowed = np.ones((n, len(B)), bool)
    arms = {s: [i for i, x in enumerate(names) if x.startswith(s) and ("Arm" in x or "Hand" in x)] for s in ("Right", "Left")}
    body = [i for i in range(len(B)) if i not in arms["Right"] + arms["Left"]]
    cx = m["hips"][0]
    for s, side in enumerate(("Right", "Left")):
        (xa, ya), (xh, yh) = m["side"][s]
        t = np.clip((ya - key[:, 1]) / (ya - yh), 0, 1)
        line = xa + (xh - xa) * t
        out = (key[:, 0] < line) if s == 0 else (key[:, 0] > line)
        low = key[:, 1] < ya
        legs_only = low & out & (key[:, 1] < yh - .16)   # below the hands only a leg or something held is out here
        allowed[np.ix_(low & out & ~legs_only, body)] = False
        allowed[np.ix_(low & ~out, arms[side])] = False
        other = arms["Left" if s == 0 else "Right"]
        allowed[np.ix_((key[:, 0] < cx) if s == 0 else (key[:, 0] > cx), other)] = False
        leg = [i for i, x in enumerate(names) if x.startswith(side) and ("Leg" in x or "Foot" in x)]
        wrong = (key[:, 0] > cx + .02) if s == 0 else (key[:, 0] < cx - .02)
        allowed[np.ix_(wrong, leg)] = False
    if "low" in m: allowed[np.ix_(key[:, 1] < m["low"], arms["Right"] + arms["Left"])] = False
    held = np.full(n, -1)
    for k, c in enumerate(m.get("cut", [])):
        t, d = along(key, c[0], c[1])
        held[(d < c[2]) & ((t < c[3][0]) | (t > c[3][1])) & (t > -.1) & (t < 1.1)] = k

    for s, x, y in m.get("gone", []): held[(key[:, 0] * s > x * s) & (key[:, 1] < y)] = 9

    ed = np.unique(np.sort(np.concatenate([G[:, [0, 1]], G[:, [1, 2]], G[:, [2, 0]]]), 1), axis=0)
    L = np.linalg.norm(key[ed[:, 0]] - key[ed[:, 1]], axis=1)
    graph = sp.coo_matrix((L, (ed[:, 0], ed[:, 1])), (n, n)).tocsr()
    first = np.where(allowed, D, 9).argmin(1)
    reach = np.full((n, len(B)), 9.)
    for b in range(len(B)):
        mine = np.where(first == b)[0]
        near = mine[D[mine, b] <= np.percentile(D[mine, b], 60)] if len(mine) > 40 else np.argsort(np.where(allowed[:, b], D[:, b], 9))[:40]
        reach[:, b] = np.minimum(dijkstra(graph, False, near, min_only=True), 9)
    own = np.where(allowed, reach + .7 * D, 99).argmin(1)
    for a, e, r, bone in m.get("stay", []):
        t, d = along(key, a, e)
        inside = (d < r) & (t > -.05) & (t < 1.05)
        if bone != "Hips": inside &= ~np.isin(own, arms["Right"] + arms["Left"]) | (d < r * .6)
        own[inside] = names.index(bone)

    # Spread each bone's points softly over the surface, less so close to the bone.
    i, k = ed.T
    w = 1 / np.maximum(L, 1e-3)
    W = sp.coo_matrix((np.r_[w, w], (np.r_[i, k], np.r_[k, i])), (n, n)).tocsr()
    # An arm does not pull on a hip it only rests against.
    group = np.array([1 if x in arms["Right"] else 2 if x in arms["Left"] else 0 for x in range(len(B))])[own]
    shoulder = key[:, 1] > min(m["side"][0][0][1], m["side"][1][0][1])
    cutoff = (group[ed[:, 0]] != group[ed[:, 1]]) & ~(shoulder[ed[:, 0]] | shoulder[ed[:, 1]])
    w = np.where(cutoff, w * 1e-4, w)
    W = sp.coo_matrix((np.r_[w, w], (np.r_[i, k], np.r_[k, i])), (n, n)).tocsr()
    total = np.asarray(W.sum(1)).ravel()
    H = sp.diags(np.median(total) * .035 / np.maximum(D[np.arange(n), own], .02))
    Q = np.zeros((n, len(B)))
    Q[np.arange(n), own] = 1
    X = np.clip(sl.splu((sp.diags(total) - W + H).tocsc()).solve(H @ Q), 0, None)
    np.put_along_axis(X, np.argsort(-X, 1)[:, 4:], 0, 1)
    X /= X.sum(1, keepdims=True)
    # Triangles joining an arm to a hip would stretch into a web, so they go.
    web = np.zeros(len(F), bool)
    g = group[inv[F]]
    sh = shoulder[inv[F]].all(1)
    web = ~((g[:, 0] == g[:, 1]) & (g[:, 1] == g[:, 2])) & ~sh & (key[inv[F]][:, :, 1].max(1) < min(m["side"][0][0][1], m["side"][1][0][1]) - .05)
    return X[inv], own[inv], held[inv], web


# ------------------------------------------------------------------------------------------- posing, to look at

def turn(axis, degrees):
    a = np.array(axis, float) / np.linalg.norm(axis)
    r, K = np.radians(degrees), np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(r) * K + (1 - np.cos(r)) * K @ K


def swing(u, v):
    u, v = u / np.linalg.norm(u), np.array(v, float) / np.linalg.norm(v)
    c = np.cross(u, v)
    s = np.linalg.norm(c)
    return np.eye(3) if s < 1e-6 else turn(c, np.degrees(np.arctan2(s, u @ v)))


TPOSE = {"RightUpperArm": (-1, 0, 0), "RightLowerArm": (-1, 0, 0), "RightHand": (-1, 0, 0), "LeftUpperArm": (1, 0, 0), "LeftLowerArm": (1, 0, 0), "LeftHand": (1, 0, 0),
         "RightUpperLeg": (0, -1, 0), "RightLowerLeg": (0, -1, 0), "LeftUpperLeg": (0, -1, 0), "LeftLowerLeg": (0, -1, 0), "RightFoot": (0, -.55, 1), "LeftFoot": (0, -.55, 1),
         "Hips": (0, 1, 0), "Spine": (0, 1, 0), "Chest": (0, 1, 0), "Neck": (0, 1, .1), "Head": (0, 1, 0)}
RUN = dict(TPOSE, RightUpperArm=(-.35, -.5, .8), RightLowerArm=(-.1, .1, 1), RightHand=(0, .1, 1), LeftUpperArm=(.35, -.5, -.8), LeftLowerArm=(.2, -.6, .5), LeftHand=(.2, -.6, .5),
           RightUpperLeg=(-.08, -.8, -.6), RightLowerLeg=(-.05, -.7, -.9), LeftUpperLeg=(.08, -.8, .75), LeftLowerLeg=(.05, -1, .05), Spine=(0, 1, .2), Chest=(0, 1, .25))
STRIKE = dict(TPOSE, RightUpperArm=(-.3, .7, .6), RightLowerArm=(0, .9, .3), RightHand=(0, .8, .6), LeftUpperArm=(.3, -.2, .9), LeftLowerArm=(-.4, .3, .8), LeftHand=(-.4, .3, .8),
              RightUpperLeg=(-.25, -.8, -.4), RightLowerLeg=(-.05, -1, -.3), LeftUpperLeg=(.2, -.75, .6))


def rotations(B, way):
    R, T = [], []
    for name, a, e, p in B:
        a = np.array(a, float)
        r = swing(np.array(e) - a, way[name])
        # keep limbs from twisting: a bone turns the shortest way from how it stood
        P_, t_ = (R[p], T[p]) if p >= 0 else (np.eye(3), np.zeros(3))
        R.append(r)
        T.append(P_ @ a + t_ - r @ a)
    return R, T


def posed(P, X, B, way):
    R, T = rotations(B, way)
    return sum(X[:, [i]] * (P @ R[i].T + T[i]) for i in range(len(B)))


def draw(P, U, F, tex, yaw, pitch, S=380, N=420000):
    A = P[F]
    nrm = np.cross(A[:, 1] - A[:, 0], A[:, 2] - A[:, 0])
    ar = np.linalg.norm(nrm, axis=1)
    nrm = nrm / (ar[:, None] + 1e-12)
    rng = np.random.default_rng(0)
    k, r = rng.choice(len(F), N, p=ar / ar.sum()), rng.random((N, 2))
    s = r.sum(1) > 1
    r[s] = 1 - r[s]
    w = np.stack([1 - r.sum(1), r[:, 0], r[:, 1]], 1)
    X, uv = (A[k] * w[:, :, None]).sum(1), (U[F][k] * w[:, :, None]).sum(1) % 1
    c = tex[(uv[:, 1] * (tex.shape[0] - 1)).astype(int), (uv[:, 0] * (tex.shape[1] - 1)).astype(int)].astype(float)
    R = turn((1, 0, 0), pitch) @ turn((0, 1, 0), -yaw)
    lo, hi = P.min(0), P.max(0)
    X, q, sc = (X - (lo + hi) / 2) @ R.T, nrm[k] @ R.T, S * .94 / max(max(hi - lo), 1.9)
    px, py = (S / 2 + X[:, 0] * sc).astype(int).clip(0, S - 1), (S / 2 - X[:, 1] * sc).astype(int).clip(0, S - 1)
    c, o = np.minimum(c * 1.5 + 14, 255) * (.5 + .6 * np.abs(q[:, 2:3])), np.argsort(X[:, 2])
    img = np.full((S, S, 3), 205.)
    img[py[o], px[o]] = c[o]
    return Image.fromarray(img.clip(0, 255).astype("uint8"))


# ------------------------------------------------------------------------------------------- writing

def write(name, P, N, U, F, X, B, picture, blade=None):
    """Everything in Unity's left-handed space: x is flipped, so triangles are turned round."""
    os.makedirs(OUT, exist_ok=True)
    flip = np.array([-1., 1, 1])
    with open(os.path.join(OUT, name + ".bytes"), "wb") as f:
        def text(s): f.write(struct.pack("<H", len(s)) + s.encode())
        f.write(b"SSC1")
        f.write(struct.pack("<iii", len(P), len(F), len(B)))
        R, T = rotations(B, TPOSE)
        for i, (bone, a, e, p) in enumerate(B):
            text(bone)
            f.write(struct.pack("<i", p))
            f.write((np.array(a, float) * flip).astype("<f4").tobytes())       # where the joint is as the statue stands
            M = np.diag(flip) @ R[i] @ np.diag(flip)                            # and how far it turns to reach a T-pose
            f.write(M.astype("<f4").tobytes())
        f.write((P * flip).astype("<f4").tobytes())
        f.write((N * flip).astype("<f4").tobytes())
        f.write(np.stack([U[:, 0], 1 - U[:, 1]], 1).astype("<f4").tobytes())
        order = np.argsort(-X, 1)[:, :4]
        f.write(order.astype("<i4").tobytes())
        f.write(np.take_along_axis(X, order, 1).astype("<f4").tobytes())
        f.write(F[:, ::-1].astype("<i4").tobytes())
    small = picture.resize((1024, 1024), Image.LANCZOS)
    small.save(os.path.join(OUT, name + "_color.png"))
    # What glows: strongly coloured and bright. Kept as a mask so that each look can choose its own light.
    a = np.asarray(small).astype(float) / 255
    top, bottom = a.max(2), a.min(2)
    glow = np.clip((top - .55) / .3, 0, 1) * np.clip(((top - bottom) / np.maximum(top, .01) - .35) / .3, 0, 1)
    if name == "cyber-samurai" or name == "cyber-ninja": glow *= (a[..., 2] > a[..., 0]) | ((a[..., 0] > .8) & (a[..., 1] < .35) & (name == "cyber-samurai"))
    if name == "samurai-mech": glow = np.clip((a[..., 0] - .85) / .1, 0, 1) * np.clip((a[..., 1] - .35) / .3, 0, 1)
    if name == "stylized-ninja": glow = np.clip((a[..., 0] - .8) / .1, 0, 1) * (a[..., 1] < .55) * (a[..., 1] > .12)
    Image.fromarray((glow * 255).astype("uint8")).save(os.path.join(OUT, name + "_glow.png"))


def armour(U, picture):
    tex = np.asarray(picture).astype(float)
    uv = U % 1
    c = tex[(uv[:, 1] * (tex.shape[0] - 1)).astype(int), (uv[:, 0] * (tex.shape[1] - 1)).astype(int)]
    r, g, b = c[:, 0], c[:, 1], c[:, 2]
    return ((r > 70) & (r > 1.5 * g) & (r > 1.25 * b)) | ((r > 140) & (g > 140) & (b > 140))


def without_crumbs(P, F, keep):
    """Cutting leaves scraps hanging in the air. A small piece the cut never touched is part of the model and stays."""
    key, inv = np.unique(np.round(P, 4), axis=0, return_inverse=True)

    def pieces(F):
        g = inv.reshape(-1)[F]
        m = sp.coo_matrix((np.ones(len(g) * 2), (np.r_[g[:, 0], g[:, 1]], np.r_[g[:, 1], g[:, 2]])), (len(key), len(key)))
        part = connected_components(m, False)[1][g[:, 0]]
        return np.bincount(part)[part]

    left = pieces(F[keep])
    return F[keep][(left > 400) | (left == pieces(F)[keep])]


def main():
    args = sys.argv[1:]
    if "--menu" in args:
        for name in ("cyber-ninja", "stylized-ninja", "cyber-samurai"):
            menu_pictures(name)
        return
    sheet = args[args.index("--sheet") + 1] if "--sheet" in args else None
    chosen = [a for a in args if a in MODELS] or list(MODELS)
    S = 380
    page = Image.new("RGB", (S * 6, S * len(chosen)))
    colours = np.random.default_rng(3).integers(60, 255, (20, 3)).astype("uint8")
    for row, name in enumerate(chosen):
        m = MODELS[name]
        P, N, U, F, picture = read_glb(os.path.join(ROOT, "Possible Assets", m["file"]))
        B = bones(m)
        X, own, held, web = weigh(P, F, B, m)
        if m.get("spare"): held[armour(U, picture)] = -1
        keep = ~((held[F] >= 0).sum(1) >= 2) & ~web
        G = without_crumbs(P, F, keep)
        used = np.unique(G)
        back = np.full(len(P), -1)
        back[used] = np.arange(len(used))
        G = back[G]
        P, N, U, X, own = P[used], N[used], U[used], X[used], own[used]
        write(name, P, N, U, G, X, B, picture)
        print(f"{name}: {len(P)} vertices, {len(G)} triangles ({(~keep).sum()} cut away)", flush=True)
        if not sheet: continue
        tex, lab = np.asarray(picture.resize((1024, 1024))), np.stack([(own + .5) / 20, np.zeros(len(P))], 1)
        pics = [draw(P, U, G, tex, 0, 0), draw(P, lab, G, np.repeat(colours[None], 2, 0), 0, 0), draw(posed(P, X, B, TPOSE), U, G, tex, 0, 0),
                draw(posed(P, X, B, RUN), U, G, tex, 50, 30), draw(posed(P, X, B, STRIKE), U, G, tex, -35, 35), draw(posed(P, X, B, RUN), U, G, tex, 200, 40)]
        for c, pic in enumerate(pics): page.paste(pic, (c * S, row * S))
    if sheet: page.save(sheet)


if __name__ == "__main__":
    main()
