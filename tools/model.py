"""Original PH-01 model. Write Unity coordinates directly into KSP's binary model format."""
from math import cos, sin, tau, dist
from struct import pack
from zlib import compress, crc32

SEGMENTS = 24
REACH = 0.875
PALETTE = [(211, 216, 217), (64, 76, 84), (230, 114, 30), (139, 151, 156)]


def texture():
    def chunk(tag, data):
        return pack(">I", len(data)) + tag + data + pack(">I", crc32(tag + data))

    header = pack(">IIBBBBB", 64, 16, 8, 2, 0, 0, 0)
    row = bytes([0]) + b"".join(bytes(color) * 16 for color in PALETTE)
    return (bytes.fromhex("89504e470d0a1a0a") + chunk(b"IHDR", header)
            + chunk(b"IDAT", compress(row * 16)) + chunk(b"IEND", b""))


def geometry():
    faces = []

    # Each axis needs two opposite walls, independent of the active ports.
    wall_frames = [lambda x, y, z: (z, x, y), lambda x, y, z: (y, z, x),
                   lambda x, y, z: (x, y, z)]
    for frame in wall_frames:
        for sign in (-1, 1):
            corners = [frame(x, y, sign * .625) for x, y in
                       [(-.625, -.625), (.625, -.625), (.625, .625), (-.625, .625)]]
            faces.append((corners[::sign], 0))

    # Collars occupy +Z, +Y and -Y only.
    frames = [lambda x,y,z: (x, y, z), lambda x,y,z: (x, z, -y),
              lambda x,y,z: (x, -z, y)]
    for frame in frames:
        # Trace from the neck across the orange band to the recessed centre cap.
        profile = [(.53, .625), (.53, .70), (.60, .73), (.60, .76),
                   (.625, .76), (.625, .83), (.59, REACH), (.49, REACH),
                   (.46, .84), (0, .84)]
        for i in range(SEGMENTS):
            a, b = tau * i / SEGMENTS, tau * (i + 1) / SEGMENTS
            for (r, z), (s, w), color in zip(profile, profile[1:], [1, 3, 2, 1, 1, 3, 3, 1, 0]):
                points = [frame(r*cos(a), r*sin(a), z), frame(r*cos(b), r*sin(b), z),
                          frame(s*cos(b), s*sin(b), w)]
                if s:
                    points.append(frame(s*cos(a), s*sin(a), w))
                faces.append((points, color))
    return faces


def mesh(faces=None):
    positions, normals, uv, indices = [], [], [], []
    for points, color in geometry() if faces is None else faces:
        start = len(positions) // 3
        a, b, c = points[:3]
        x, y, z = (v-u for u,v in zip(a,b))
        i, j, k = (v-u for u,v in zip(a,c))
        normal = (y*k-z*j, z*i-x*k, x*j-y*i)
        length = dist(normal, (0, 0, 0))
        for point in points:
            positions.extend(point)
            normals.extend(v / length for v in normal)
            uv.extend(((color + .5) / len(PALETTE), .5))
        for n in range(2, len(points)):
            indices.extend((start, start+n-1, start+n))
    return positions, normals, uv, indices


def model():
    data = bytearray()

    def ints(*values):
        data.extend(pack("<%di" % len(values), *values))

    def floats(*values):
        data.extend(pack("<%df" % len(values), *values))

    def string(value):
        raw = value.encode("ascii")
        assert len(raw) < 128
        data.append(len(raw))
        data.extend(raw)

    def transform(name):
        string(name)
        floats(0, 0, 0, 0, 0, 0, 1, 1, 1, 1)
        ints(24)
        string("Untagged")
        ints(0)

    ints(76543, 5)
    string("Hub")
    transform("PHRoot")
    ints(0)
    transform("PHBody")
    positions, normals, uv, indices = mesh()
    ints(7, 13, len(positions)//3, 1, 14)
    floats(*positions)
    ints(15)
    floats(*uv)
    ints(17)
    floats(*normals)
    ints(19, len(indices), *indices, 22)
    ints(8)
    data.extend([1, 1])
    ints(1, 0)

    # Three box proxies cover the block and the end fittings without crossing a mating plane.
    for name, size, center in [
        ("Core", (1.25, 1.25, 1.25), (0, 0, 0)),
        ("Axial", (1, 2*REACH, 1), (0, 0, 0)),
        ("Side", (1, 1, .25), (0, 0, .75)),
    ]:
        ints(0)
        transform(name)
        ints(28)
        data.append(0)
        floats(*size, *center)
        ints(1)
    ints(1)
    ints(10, 1)
    string("PHFinish")
    string("KSP/Diffuse")
    ints(1)
    string("_MainTex")
    ints(4, 0)
    floats(1, 1, 0, 0)
    ints(12, 1)
    string("PHFinish.png")
    ints(0)
    return data
