"""PROTOTYPE (#535), throwaway: the probe's pieces as slabs (BR-W15), for the prototype on the 3D page.
Usage: python to_slabs.py <Docs/en-US.json> <probe.tsv> <web/public/prototype-foundations/<snapshot id>.json>"""
import collections, json, math, re, sys, time
start = time.time()
Tol = 5
# How a piece is drawn; which way each faces was read from what stands against it in the owner's world.
Shapes = [("MiddleOutCorner", 1), ("InvertedRamp_DCorner", 4), ("InvertedRamp_UCorner", 5), ("Inverted", 3),
          ("DownQuarterPipeOutCorner", 7), ("DownQuarterPipe", 6), ("QuarterPipeOutCorner", 8), ("QuarterPipeMiddle", 0), ("Ramp|Stair", 2)]
docs = {}
for g in json.load(open(sys.argv[1], encoding="utf-16")):
    native = g["NativeClass"].split(".")[-1].strip("'")
    if native not in ("FGBuildableFoundationLightweight", "FGBuildableRampLightweight"): continue
    for c in g["Classes"]:
        n, name = c["mDisplayName"], c["ClassName"]
        if c.get("mIsRoof") == "True": continue
        v = [float(x) for m in re.finditer(r"(?:Min|Max)=\(X=([-\d.]+),Y=([-\d.]+),Z=([-\d.]+)\)", c["mClearanceData"]) for x in m.groups()]
        slope = "Inverted" not in n and ("Ramp" in n or "Stairs" in n)
        shape = next((s for pattern, s in Shapes if re.search(pattern, name)), 0)
        docs[name] = (2 if "Quarter Pipe" in n else 1 if slope else 0, v[3], v[4], v[5], shape)   # a quarter pipe is only drawn
P = collections.namedtuple("P", "x y z yaw hx hy hz kind q c s shape")
pieces = []
for line in open(sys.argv[2]):
    f = line.rstrip("\n").split("\t")
    if f[0] != "L" or f[1] not in docs or not f[12]: continue
    kind, hx, hy, hz, shape = docs[f[1]]
    x, y, z, qx, qy, qz, qw = map(float, f[2:9])
    tilt = math.degrees(math.acos(max(-1, min(1, 1 - 2 * (qx * qx + qy * qy)))))
    yaw = math.atan2(2 * (qw * qz + qx * qy), 1 - 2 * (qy * qy + qz * qz))
    pieces.append(P(x, y, z, yaw, hx, hy, hz, 2 if tilt > .01 else kind, (qx, qy, qz, qw), math.cos(yaw), math.sin(yaw), shape))
def local(p, x, y):
    dx, dy = x - p.x, y - p.y
    return dx * p.c + dy * p.s, dy * p.c - dx * p.s
def reach(p, q):
    """Per axis of p: how far apart p and q are (negative: overlap)."""
    lx, ly = local(p, q.x, q.y)
    c, s = abs(p.c * q.c + p.s * q.s), abs(p.s * q.c - p.c * q.s)
    return abs(lx) - p.hx - q.hx * c - q.hy * s, abs(ly) - p.hy - q.hx * s - q.hy * c
def apart(p, q): return sorted(reach(p, q) + reach(q, p))
flats = [i for i, p in enumerate(pieces) if p.kind == 0]
grid = collections.defaultdict(list)          # by place and top
for i in flats: grid[int(pieces[i].x // 1200), int(pieces[i].y // 1200), int((pieces[i].z + pieces[i].hz) // 50)].append(i)
def near(x, y, top):
    gx, gy, gz = int(x // 1200), int(y // 1200), int(top // 50)
    return (i for a in (-1, 0, 1) for b in (-1, 0, 1) for c in (-1, 0, 1) for i in grid.get((gx + a, gy + b, gz + c), ()))
root = {i: i for i in flats}
def find(i):
    while root[i] != i: root[i] = root[root[i]]; i = root[i]
    return i
for i in flats:
    p = pieces[i]; top = p.z + p.hz
    for j in near(p.x, p.y, top):
        if j <= i or find(i) == find(j): continue
        q = pieces[j]
        if abs(q.z + q.hz - top) > Tol: continue
        gaps = apart(p, q)
        if gaps[-1] <= Tol and gaps[0] < -30: root[find(i)] = find(j)      # together along an edge, not at a corner
number = {}
slab = [number.setdefault(find(i), len(number)) if p.kind == 0 else -1 for i, p in enumerate(pieces)]
lies_on = collections.defaultdict(collections.Counter)                     # lower slab -> slabs lying directly on it
for i in flats:
    p = pieces[i]
    for j in near(p.x, p.y, p.z - p.hz):
        q = pieces[j]
        if abs(q.z + q.hz - (p.z - p.hz)) <= Tol and slab[j] != slab[i] and apart(p, q)[-1] < -30: lies_on[slab[j]][slab[i]] += 1
ramps = collections.Counter()
slopes = [i for i, p in enumerate(pieces) if p.kind == 1]
by_place = collections.defaultdict(list)
for i in slopes: by_place[int(pieces[i].x // 1200), int(pieces[i].y // 1200)].append(i)
def meets(i, sign):
    """What a ramp's foot (sign 1, towards its own +X) or its top (-1) meets: a slab's number, or the next ramps."""
    p = pieces[i]; z = p.z - sign * p.hz; nexts = []
    for out in (20, -20):
        x, y = p.x + sign * (p.hx + out) * p.c, p.y + sign * (p.hx + out) * p.s
        for j in near(x, y, z):
            q = pieces[j]
            if abs(q.z + q.hz - z) <= Tol and all(abs(d) <= h for d, h in zip(local(q, x, y), (q.hx, q.hy))): return slab[j], []
        for a in (-1, 0, 1):
            for b in (-1, 0, 1):
                for j in by_place.get((int(x // 1200) + a, int(y // 1200) + b), ()):
                    q = pieces[j]
                    if j != i and abs(q.z + sign * q.hz - z) <= Tol and all(abs(d) <= h for d, h in zip(local(q, x, y), (q.hx, q.hy))): nexts.append(j)
    return None, nexts
for end, sign in (("foot", 1), ("top", -1)):
    met = {i: meets(i, sign) for i in slopes if slab[i] == -1}
    found = {i: s for i, (s, _) in met.items() if s is not None}
    while True:                                                            # a flight of ramps goes with its first or last
        more = {i: next(found[j] for j in js if j in found) for i, (_, js) in met.items() if i not in found and any(j in found for j in js)}
        if not more: break
        found.update(more)
    for i, s in found.items(): slab[i] = s
    ramps[end] = len(found)
ramps["neither"] = sum(slab[i] == -1 for i in slopes)
r = lambda v: round(v, 1)
json.dump({
    "pieces": [[r(p.x), r(p.y), r(p.z), round(p.yaw, 5), p.hx, p.hy, p.hz, p.kind, slab[i], p.shape] + ([round(v, 5) for v in p.q] if p.kind == 2 else [])
               for i, p in enumerate(pieces)],
    "liesOn": {k: v.most_common(1)[0][0] for k, v in lies_on.items()},
}, open(sys.argv[3], "w"), separators=(",", ":"))
sizes = collections.Counter(slab[i] for i in flats)
print(f"{len(pieces)} pieces, {len(sizes)} slabs, largest {[n for _, n in sizes.most_common(5)]}, ramps {dict(ramps)}, tilted {sum(p.kind == 2 for p in pieces)}, {time.time() - start:.0f} s")
