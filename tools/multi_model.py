"""PH-02: core only. The plugin places stack nodes on the surface."""
from math import cos, sin, tau
from struct import pack

from model import mesh


def lathe(profile, segments, vertical=False):
    def point(r, z, angle):
        x, y = r*cos(angle), r*sin(angle)
        return (x, z, -y) if vertical else (x, y, z)

    faces = []
    for i in range(segments):
        a, b = tau*i/segments, tau*(i+1)/segments
        for (r, z, _), (s, w, color) in zip(profile, profile[1:]):
            vertices = [point(r, z, a)]
            if r:
                vertices.append(point(r, z, b))
            vertices.append(point(s, w, b))
            if s:
                vertices.append(point(s, w, a))
            faces.append((vertices, color))
    return faces


def barrel():
    return lathe([(0,-1,0), (.95,-1,0), (1,-.93,3), (1,-.84,1), (1,-.81,2),
                  (1,.81,0), (1,.84,2), (1,.93,1), (.95,1,3), (0,1,0)], 32, True)


def multi_model():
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

    def transform(name, pos=(0,0,0), rot=(0,0,0,1), scale=(1,1,1)):
        string(name)
        floats(*pos, *rot, *scale)
        ints(24)
        string("Untagged")
        ints(0)

    def surface(buffers):
        positions, normals, uv, indices = buffers
        ints(13, len(positions)//3, 1, 14)
        floats(*positions)
        ints(15)
        floats(*uv)
        ints(17)
        floats(*normals)
        ints(19, len(indices), *indices, 22)

    def render(buffers):
        ints(7)
        surface(buffers)
        ints(8)
        data.extend([1, 1])
        ints(1, 0)

    ints(76543, 5)
    string("Multi")
    transform("PH02Root")
    radius = .75 * 1.25  # Compact, four 1.25 m side ports
    height = .6875
    ints(0)
    transform("PH02Core", scale=(radius, height, radius))
    render(mesh(barrel()))
    # 64 triangles for the convex barrel proxy.
    ints(25)
    data.extend([0, 1])
    surface(mesh(lathe([(0,-1,0), (1,-1,0), (1,1,0), (0,1,0)], 16, True)))
    ints(1)

    ints(10, 1)
    string("PH02Finish")
    string("KSP/Diffuse")
    ints(1)
    string("_MainTex")
    ints(4, 0)
    floats(1, 1, 0, 0)
    ints(12, 1)
    string("PH02Finish.png")
    ints(0)
    return data
