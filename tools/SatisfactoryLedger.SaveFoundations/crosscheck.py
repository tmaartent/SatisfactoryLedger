"""Reads the lightweight block of a save without SatisfactorySaveNet and compares it with the probe's output.
Usage: python crosscheck.py <save> <probe.tsv>. Research probe for issue #532."""
import struct, sys, zlib, re, collections
raw = open(sys.argv[1], "rb").read()
MAGIC = struct.pack("<I", 0x9E2A83C1)
pos, out = raw.find(MAGIC), []
while pos < len(raw):
    assert raw[pos:pos + 4] == MAGIC
    size = struct.unpack_from("<q", raw, pos + 17)[0]      # compressed size, after magic, version, chunk size, method
    out.append(zlib.decompress(raw[pos + 49:pos + 49 + size]))
    pos += 49 + size
b = b"".join(out)
i32 = lambda p: struct.unpack_from("<i", b, p)[0]
def string(p):
    n = i32(p); p += 4
    return (b[p:p + n - 1].decode(), p + n) if n >= 0 else (b[p:p - 2 * n - 2].decode("utf-16-le"), p - 2 * n)
def ref(p):
    _, p = string(p)
    return string(p)
# The block starts where a class path is followed by a count and a unit quaternion of doubles.
start = None
for m in re.finditer(rb"/Game/[\w/\-]+\.Build_\w+_C\x00", b):
    p = m.end()
    n = i32(p)
    if 0 < n < 10**6:
        q = struct.unpack_from("<4d", b, p + 4)
        if abs(sum(v * v for v in q) - 1) < 1e-6 and struct.unpack_from("<3d", b, p + 60) == (1.0, 1.0, 1.0):
            start = m.start() - 4; break
if start is None: print("no lightweight block"); sys.exit()
save_version = struct.unpack_from("<i", raw, 4)[0]
groups, version = i32(start - 8), i32(start - 12)
p, mine, typed, nulls = start - 4, {}, collections.Counter(), collections.Counter()
for _ in range(groups):
    p += 4
    name, p = string(p); n = i32(p); p += 4
    name = name.rsplit(".", 1)[1]; rows = []
    for _ in range(n):
        t = struct.unpack_from("<10d", b, p); p += 80
        for _ in range(4): _, p = ref(p)
        p += 32
        _, p = ref(p); p += 1
        recipe, p = ref(p)
        _, p = ref(p)
        if not recipe: nulls[name] += 1
        if version >= 2:
            flag = i32(p); p += 4
            assert flag in (0, 1), flag
            if flag: _, p = ref(p); p += 4 + i32(p); typed[name] += 1
        if version >= 3: p += 5 if save_version >= 57 else 2
        rows.append(t)
    mine.setdefault(name, []).extend(rows)
sizes = [q for q in range(max(0, start - 4000), start) if q + 4 + i32(q) == p]
theirs = collections.defaultdict(list)
for line in open(sys.argv[2]):
    f = line.rstrip("\n").split("\t")
    if f[0] == "L": x = [float(v) for v in f[2:12]]; theirs[f[1]].append((*x[3:7], *x[:3], *x[7:]))
total = sum(map(len, mine.values()))
print(f"save version {save_version}, lightweight version {version}, {groups} classes ({sum(not v for v in mine.values())} empty), {total} pieces, block {p - start} bytes, "
      f"object-size fields ending exactly here: {len(sizes)}, without recipe {sum(nulls.values())}, with own data {sum(typed.values())}, "
      f"identical to the library: {({k: v for k, v in mine.items() if v} == dict(theirs)) or {k: len(v) for k, v in mine.items() if theirs[k] != v}}")
print("without recipe:", dict(nulls)) if nulls else None
