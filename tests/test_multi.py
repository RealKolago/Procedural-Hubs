"""Check the packed PH-02 asset using its own triangle indices and transform records."""
from collections import Counter
import math
from pathlib import Path
from struct import unpack_from
import unittest
import zipfile

ARCHIVE = Path(__file__).resolve().parents[1] / "out/PH-02.zip"
ROOT = "GameData/ProceduralHubs/"


class MultiPackage(unittest.TestCase):
    def setUp(self):
        z = zipfile.ZipFile(ARCHIVE)
        self.addCleanup(z.close)
        self.assertIsNone(z.testzip())
        self.assertCountEqual(z.namelist(), [ROOT + n for n in (
            "Parts/Multi.cfg", "Parts/Multi.mu", "Parts/PH02Finish.png",
            "Plugins/ProceduralHubsMulti.dll", "LICENSE")])
        self.cfg = z.read(ROOT + "Parts/Multi.cfg").decode()
        self.assertIn("model = ProceduralHubs/Parts/Multi", self.cfg)
        self.assertIn("schema = 8", self.cfg)
        self.assertIn("fit = 1", self.cfg)
        self.assertIn("linkEnds = true", self.cfg)
        self.assertIn("relativeRadii = true", self.cfg)
        self.assertIn("edgeRate = 250000", self.cfg)
        self.data = z.read(ROOT + "Parts/Multi.mu")

    def read(self, fmt):
        from struct import calcsize
        result = unpack_from("<"+fmt, self.data, self.cursor)
        self.cursor += calcsize("<"+fmt)
        return result

    def transform(self, name):
        key = bytes([len(name)]) + name.encode()
        self.assertEqual(self.data.count(key), 1)
        self.cursor = self.data.index(key) + len(key)
        transform = self.read("10f")
        self.assertEqual(self.read("i9si"), (24, b"\x08Untagged", 0))
        self.assertEqual(self.read("i"), (7,))
        return transform

    def surface(self, closed):
        start, n, groups, tag = self.read("4i")
        self.assertEqual((start, groups, tag), (13, 1, 14))
        vertices = [tuple(round(x, 6) for x in self.read("3f")) for _ in range(n)]
        self.assertEqual(self.read("i"), (15,))
        self.cursor += n*8
        self.assertEqual(self.read("i"), (17,))
        normals = [self.read("3f") for _ in range(n)]
        tag, count = self.read("2i")
        self.assertEqual((tag, count % 3), (19, 0))
        edges = Counter()
        for _ in range(count//3):
            i, j, k = self.read("3i")
            self.assertTrue(all(0 <= q < n for q in (i,j,k)))
            a, b, c = vertices[i], vertices[j], vertices[k]
            x,y,z = [v-u for u,v in zip(a,b)]
            r,s,t = [v-u for u,v in zip(a,c)]
            cross = (y*t-z*s, z*r-x*t, x*s-y*r)
            self.assertGreater(sum(u*v for u,v in zip(cross, normals[i])), 0)
            for pair in ((a,b), (b,c), (c,a)):
                edges[pair] += 1
        self.assertEqual(self.read("i"), (22,))
        for (a,b), uses in edges.items():
            self.assertEqual(uses, 1)
            if not closed and a[2] == b[2] == -.30:
                continue  # embedded neck
            self.assertEqual(edges[b,a], 1)
        return vertices, count//3

    def test_core(self):
        self.assertIn("name = PHMultiHub", self.cfg)
        self.assertIn("name = PHMulti", self.cfg.split("MODULE")[1])
        self.assertEqual(self.cfg.count("node_stack_"), 2)
        self.assertEqual(self.read_header(), (76543, 5))
        self.assertIn(b"PH02Finish.png", self.data)
        values = self.transform("PH02Core")
        self.assertAlmostEqual(values[7], .9375, places=6)
        self.assertEqual(values[8], .6875)
        body, triangles = self.surface(True)
        self.assertEqual(triangles, 512)
        self.assertEqual(self.read("iBBiiiBB"), (8,1,1,1,0,25,0,1))
        proxy, count = self.surface(True)
        self.assertEqual(count, 64)
        for points in (body, proxy):
            self.assertEqual([(min(v),max(v)) for v in zip(*points)], [(-1,1)]*3)

    def read_header(self):
        return unpack_from("<ii", self.data)

    def test_collars(self):
        for slot in range(18):
            transform = self.transform("PH02Port" + str(slot))
            points, count = self.surface(False)
            self.assertEqual(count, 272)
            self.assertAlmostEqual(math.hypot(*transform[3:7]), 1, places=5)
            self.assertEqual(transform[7:], (1.25,)*3)
            self.assertEqual(self.read("iBBiiiB"), (8,1,1,1,0,28,0))
            size = self.read("6f")
            self.assertAlmostEqual(size[2]/2 + size[5], max(p[2] for p in points))
            if slot < 2:
                self.assertAlmostEqual(abs(transform[1]) + transform[9]*.2, .9375)
            elif slot < 6:
                self.assertAlmostEqual(math.hypot(*transform[:3]), .9375, places=6)
            else:
                self.assertEqual(transform[:3], (0,0,0))


if __name__ == "__main__":
    unittest.main()
