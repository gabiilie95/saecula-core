#!/usr/bin/env python3
"""plan.py <dump.json> <out.png> [px_per_m]: a top-down plan of a map cut (SAECULA_MAP_DUMP=<dir> Tools~/purelogic/run.sh plotfill writes
the dumps). Streets tan, generated houses blue, authored plots orange, landmarks purple, hub pieces grey, region edge red. North (+z) up."""
import json, math, struct, sys, zlib

def png(path, w, h, px):
    raw = b"".join(b"\x00" + bytes(px[y * w * 3:(y + 1) * w * 3]) for y in range(h))
    def chunk(t, d): c = struct.pack(">I", len(d)) + t + d; return c + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b""))

d = json.load(open(sys.argv[1])); scale = float(sys.argv[3]) if len(sys.argv) > 3 else 2.0
x0, x1, z0, z1 = d["bounds"]; x0 -= 10; x1 += 10; z0 -= 10; z1 += 10
W, H = int((x1 - x0) * scale), int((z1 - z0) * scale)
px = bytearray([236, 232, 220] * (W * H))
def put(x, z, col):
    i, j = int((x - x0) * scale), int((z1 - z) * scale)
    if 0 <= i < W and 0 <= j < H:
        k = (j * W + i) * 3; px[k:k + 3] = bytes(col)
def rect(cx, cz, w, dd, yaw, col, edge=(0, 0, 0)):
    a = math.radians(yaw); ux, uz, vx, vz = math.cos(a), -math.sin(a), math.sin(a), math.cos(a)
    hw, hd = w / 2, dd / 2; ext = math.hypot(hw, hd)
    for i in range(int((cx - ext - x0) * scale), int((cx + ext - x0) * scale) + 1):
        for j in range(int((z1 - cz - ext) * scale), int((z1 - cz + ext) * scale) + 1):
            x, z = x0 + i / scale, z1 - j / scale; dx, dz = x - cx, z - cz
            lx, lz = dx * ux + dz * uz, dx * vx + dz * vz
            if abs(lx) <= hw and abs(lz) <= hd:
                e = edge is not None and (abs(lx) > hw - 0.6 or abs(lz) > hd - 0.6)
                put(x, z, edge if e else col)
for s in d["streets"]:
    v = s["xz"]
    for i in range(0, len(v) - 3, 2):
        ax, az, bx, bz = v[i:i + 4]; L = math.hypot(bx - ax, bz - az)
        rect((ax + bx) / 2, (az + bz) / 2, s["width"], L + s["width"], math.degrees(math.atan2(bx - ax, bz - az)), (205, 180, 130), None)
for t in d["things"]:
    w, dd = (t["w"], t["d"]) if t["w"] > 0 and t["d"] > 0 else (3, 3)
    col = (240, 150, 40) if t["layer"] == "plot" else (150, 90, 180) if t["layer"] == "landmark" else (150, 150, 150)
    rect(t["x"], t["z"], w, dd, t["yaw"], col)
for t in d["plots"]:
    rect(t["x"], t["z"], t["w"], t["d"], t["yaw"], (90, 130, 200))
b = d["bounds"]
for x in range(int(b[0]), int(b[1])): put(x, b[2], (220, 40, 40)); put(x, b[3], (220, 40, 40))
for z in range(int(b[2]), int(b[3])): put(b[0], z, (220, 40, 40)); put(b[1], z, (220, 40, 40))
png(sys.argv[2], W, H, px)
print("wrote", sys.argv[2], W, "x", H)
