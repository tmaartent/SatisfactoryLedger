"""Measures the foundations in the probe's output against the Docs file. Research probe for issue #532.
Usage: python analyse.py <Docs/en-US.json> <probe.tsv>..."""
import json, math, re, sys, collections
C = collections.Counter
docs = {}
for g in json.load(open(sys.argv[1], encoding="utf-16")):
    native = g["NativeClass"].split(".")[-1].strip("'")
    if native not in ("FGBuildableFoundationLightweight", "FGBuildableRampLightweight"): continue
    for c in g["Classes"]:
        v = [float(x) for m in re.finditer(r"(?:Min|Max)=\(X=([-\d.]+),Y=([-\d.]+),Z=([-\d.]+)\)", c["mClearanceData"]) for x in m.groups()]
        name, n = c["ClassName"], c["mDisplayName"]
        kind = ("roof" if c.get("mIsRoof") == "True" else "stair" if "Stairs" in n else "quarter pipe" if "Quarter Pipe" in n
                else "extension" if "Extension" in n else "corner ramp" if "Corner" in n
                else "double ramp" if c.get("mIsDoubleRamp") == "True" else "inverted ramp" if c.get("mIsInverted") == "True"
                else "ramp" if "Ramp" in native else "flat")
        docs[name] = (kind, v[3], v[4], v[5], n)       # kind, half depth (X), half width (Y), half height, display name
class P: __slots__ = "cls kind x y z hx hy hz yaw tilt scale top bot".split()
def angle(a): return (a + 180) % 360 - 180
def buckets(vals, edges=(0.001, 0.01, 0.1, 1, 2, 5, 10, 25, 50, 100)):
    c = C()
    for v in vals: c[next((f"<={e}" for e in edges if abs(v) <= e), ">100")] += 1
    order = [f"<={e}" for e in edges] + [">100"]
    return ", ".join(f"{k}: {c[k]}" for k in order if c[k])
MACHINES = {f"Build_{m}_C" for m in "ConstructorMk1 SmelterMk1 AssemblerMk1 FoundryMk1 ManufacturerMk1 OilRefinery Packager Blender".split()}
for path in sys.argv[2:]:
    pieces, machines, other, actorhits = [], [], C(), C()
    for line in open(path):
        f = line.rstrip("\n").split("\t")
        if f[0] not in "LA": print("\n=====", path.replace("\\", "/").split("/")[-1], f) if f[0] == "#" else None; continue
        n = [float(v) for v in f[2:12]]
        if f[1] in docs:
            if f[0] == "A": actorhits[f[1]] += 1; continue
            if not f[12]: other["(no recipe) " + f[1]] += 1; continue
            p = P(); p.cls = f[1]; p.kind, p.hx, p.hy, p.hz, _ = docs[f[1]]
            p.x, p.y, p.z = n[:3]; qx, qy, qz, qw = n[3:7]
            p.yaw = math.degrees(math.atan2(2 * (qw * qz + qx * qy), 1 - 2 * (qy * qy + qz * qz)))
            p.tilt = math.degrees(math.acos(max(-1, min(1, 1 - 2 * (qx * qx + qy * qy)))))
            p.scale = n[7:]; p.top, p.bot = p.z + p.hz, p.z - p.hz
            pieces.append(p)
        elif f[0] == "L": other[f[1]] += 1
        elif f[1] in MACHINES: machines.append((f[1], *n[:3]))
    print("foundation/ramp pieces:", len(pieces), "| as actors:", dict(actorhits), "| other lightweights:", sum(other.values()), other.most_common(4))
    if not pieces: continue
    kinds = C(p.kind for p in pieces)
    print("kinds:", dict(kinds.most_common()))
    print("classes:", ", ".join(f"{k} {v}" for k, v in C(p.cls for p in pieces).most_common()))
    print("half height of flats (cm):", dict(C(p.hz for p in pieces if p.kind == "flat")))
    print("tilted >0.01 deg:", sum(p.tilt > .01 for p in pieces), buckets([p.tilt for p in pieces]), "| scaled:", sum(p.scale != [1, 1, 1] for p in pieces))
    print("tilted by kind:", dict(C(p.kind for p in pieces if p.tilt > .01)), "| upside down:", sum(p.tilt > 179 for p in pieces),
          "| tilts:", C(round(p.tilt) for p in pieces if p.tilt > .01).most_common(10))
    pieces = [p for p in pieces if p.tilt <= .01]             # everything below is about level pieces
    off = [abs((p.yaw + 45) % 90 - 45) for p in pieces if p.tilt <= .01]
    print("level pieces only from here; yaw off a quarter turn (deg):", buckets(off), "|", C(round(o) for o in off).most_common(8))
    print("top z off a whole metre (cm):", buckets([(p.top + 50) % 100 - 50 for p in pieces]))
    print("off the 8 m world grid, x (cm):", buckets([(p.x + 400) % 800 - 400 for p in pieces]))
    tops = C(round(p.top) for p in pieces if p.kind == "flat")
    print("flats: distinct tops at 1 cm:", len(tops), "at 1 m:", len(C(round(p.top / 100) for p in pieces if p.kind == "flat")),
          "| tops holding 90%:", next(i + 1 for i in range(len(tops)) if sum(v for _, v in tops.most_common(i + 1)) >= .9 * sum(tops.values())),
          "| most:", ", ".join(f"{z / 100:g} m: {v}" for z, v in tops.most_common(8)))
    print("extent x/y/top (m):", *[f"{min(getattr(p, a) for p in pieces) / 100:.0f}..{max(getattr(p, a) for p in pieces) / 100:.0f}" for a in ("x", "y", "top")])
    grid = collections.defaultdict(list)
    for i, p in enumerate(pieces): grid[int(p.x // 1200), int(p.y // 1200)].append(i)
    def near(x, y):
        gx, gy = int(x // 1200), int(y // 1200)
        return [i for a in (-1, 0, 1) for b in (-1, 0, 1) for i in grid.get((gx + a, gy + b), ())]
    def local(p, x, y):
        c, s = math.cos(math.radians(p.yaw)), math.sin(math.radians(p.yaw)); dx, dy = x - p.x, y - p.y
        return dx * c + dy * s, -dx * s + dy * c
    # 1. The piece next door: 8x8 flats of the same facing whose middle is within 1 m of one whole piece away, top within 1 m.
    along, lateral, height, mixedtop, mixedmid = [], [], [], [], []
    stack = C(); stackdev = []; same = 0; ramp = C(); rampdev = []
    inverted = C()
    for i, p in enumerate(pieces):
        if p.kind not in ("flat", "ramp", "inverted ramp"): continue
        for j in near(p.x, p.y):
            q = pieces[j]
            if q.kind != "flat" or i == j: continue
            lx, ly = local(p, q.x, q.y)
            turned = abs((q.yaw - p.yaw + 45) % 90 - 45)
            if turned > 1: continue
            if p.kind == "inverted ramp":
                if q.hx == q.hy == 400 and abs(abs(lx) - 800) < 5 and abs(ly) < 5 or abs(lx) < 5 and abs(abs(ly) - 800) < 5:
                    side = ("+X" if lx > 0 else "-X") if abs(lx) > 5 else "side"
                    for name, d in (("top", q.top - p.top), ("bottom at top", q.top - p.bot)):
                        if abs(d) < 1: inverted[side, name] += 1
                continue
            if p.kind == "ramp":                              # which end meets a flat's top
                if q.hx == q.hy == 400 and abs(abs(lx) - 800) < 5 and abs(ly) < 5:
                    for name, z in (("high", p.top), ("low", p.bot)):
                        if abs(q.top - z) < 5: ramp[("+X" if lx > 0 else "-X", name)] += 1; rampdev.append(q.top - z)
                continue
            if i > j: continue
            if abs(lx) < 5 and abs(ly) < 5 and p.hx == q.hx and p.hy == q.hy:
                d = abs(q.z - p.z); lo, hi = (p, q) if p.z < q.z else (q, p)
                if d < 1: same += 1
                elif lo.hz != hi.hz:
                    for name, e in (("middle", lo.hz + hi.hz), ("bottom", 2 * lo.hz), ("top", 2 * hi.hz)):
                        if abs(d - e) < 1: stack[name] += 1
                elif abs(d - 2 * lo.hz) < 50: stackdev.append(d - 2 * lo.hz)
                continue
            if not (p.hx == p.hy == q.hx == q.hy == 400): continue
            a, l = (abs(lx) - 800, ly) if abs(lx) > abs(ly) else (abs(ly) - 800, lx)
            if abs(a) < 100 and abs(l) < 100 and abs(p.top - q.top) < 100:
                along.append(a); lateral.append(l); height.append(p.top - q.top)
                if p.hz != q.hz: mixedtop.append(p.top - q.top); mixedmid.append(p.z - q.z)
    print("next door, along (cm):", buckets(along)); print("next door, sideways:", buckets(lateral)); print("next door, tops:", buckets(height))
    print("next door, unlike thickness: tops", buckets(mixedtop), "| middles", buckets(mixedmid))
    print("stacked, unlike thickness, dz fits origin at:", dict(stack), "| same thickness dz error:", buckets(stackdev), "| same place twice:", same)
    print("ramp ends meeting a flat's top:", {" ".join(k): v for k, v in ramp.items()}, "error:", buckets(rampdev))
    print("inverted ramp, its top/bottom level with a flat's top next door:", {" ".join(k): v for k, v in inverted.items()})
    # 2. Machines stand at z = their feet: the closest top below or above them.
    feet, mids, none = [], [], 0
    for m, x, y, z in machines:
        under = [pieces[i] for i in near(x, y) if pieces[i].kind == "flat" and max(abs(local(pieces[i], x, y)[0]) - pieces[i].hx, abs(local(pieces[i], x, y)[1]) - pieces[i].hy) <= 0]
        if under: feet.append(min((z - p.top for p in under), key=abs)); mids.append(min((z - p.z for p in under), key=abs))
        else: none += 1
    print("machines:", len(machines), "no flat under or over:", none, "| feet minus nearest top (cm):", buckets(feet), "| minus nearest middle:", buckets(mids))
    # 3. Groups of flats that share an edge at the same top, for several tolerances.
    flats = [i for i, p in enumerate(pieces) if p.kind == "flat"]
    def gap(p, q):                                            # gap on the best separating axis, and overlap on the other
        rel = math.radians(q.yaw - p.yaw); c, s = abs(math.cos(rel)), abs(math.sin(rel))
        lx, ly = local(p, q.x, q.y); mx, my = local(q, p.x, p.y)
        ga = [abs(lx) - p.hx - q.hx * c - q.hy * s, abs(ly) - p.hy - q.hx * s - q.hy * c,
              abs(mx) - q.hx - p.hx * c - p.hy * s, abs(my) - q.hy - p.hx * s - p.hy * c]
        return max(ga), min(max(ga[0], ga[1]), 1e9), sorted(ga[:2])[0]
    pairs = []
    for i in flats:
        for j in near(pieces[i].x, pieces[i].y):
            if j > i and pieces[j].kind == "flat" and abs(pieces[i].top - pieces[j].top) <= 25:
                g, _, o = gap(pieces[i], pieces[j])
                if g <= 25 and o < -30: pairs.append((max(g, 0), abs(pieces[i].top - pieces[j].top), i, j))
    print("touching flats within 25 cm: edge gap", buckets([p[0] for p in pairs]), "| top difference", buckets([p[1] for p in pairs]))
    odd = C((round(h, 2), round(g, 2)) for g, h, i, j in pairs if 0.1 < max(g, h) <= 5)
    print("  pairs 0.1 to 5 cm out, as (top difference, gap):", odd.most_common(12))
    room = C()                                                # from a flat's top to the underside of the next flat over its middle
    for i in flats:
        p = pieces[i]
        over = [pieces[j].bot - p.top for j in near(p.x, p.y) if j != i and pieces[j].kind == "flat" and pieces[j].z > p.z + 1
                and abs(local(pieces[j], p.x, p.y)[0]) < pieces[j].hx - 1 and abs(local(pieces[j], p.x, p.y)[1]) < pieces[j].hy - 1]
        r = min(over, default=None)
        room["nothing above" if r is None else "overlap" if r < -1 else "0 (stacked)" if r <= 1 else "under 2 m" if r < 200 else "2-4 m" if r < 400
             else "4-8 m" if r < 800 else "8-16 m" if r < 1600 else "16 m and more"] += 1
    print("room above each flat:", dict(room.most_common()))
    for tol in (0.01, 0.1, 1, 2, 5, 10, 25):
        root = {i: i for i in flats}
        def find(i):
            while root[i] != i: root[i] = root[root[i]]; i = root[i]
            return i
        for g, h, i, j in pairs:
            if g <= tol and h <= tol: root[find(i)] = find(j)
        sizes = sorted(C(find(i) for i in flats).values(), reverse=True)
        spread = collections.defaultdict(list)
        for i in flats: spread[find(i)].append(pieces[i].top)
        print(f"  tolerance {tol:g} cm: {len(sizes)} groups, single {sizes.count(1)}, >=10 pieces {sum(s >= 10 for s in sizes)}, largest {sizes[:6]}, widest height spread {max(max(t) - min(t) for t in spread.values()):.2f} cm")
