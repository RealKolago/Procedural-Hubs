"""Check the staged binary model and both PART records without loading a game."""
from pathlib import Path
from struct import unpack_from
import unittest
import zipfile
import math

ARCHIVE = Path(__file__).resolve().parents[1] / "out/ProceduralHubs-prototype.zip"
ROOT = "GameData/ProceduralHubs/"


class PackageTests(unittest.TestCase):
    def setUp(self):
        archive = zipfile.ZipFile(ARCHIVE)
        self.addCleanup(archive.close)
        self.assertIsNone(archive.testzip())
        self.archive = archive

    def test_inventory(self):
        self.assertCountEqual(self.archive.namelist(), [ROOT + name for name in (
            "Parts/Hub.cfg", "Parts/Hub.mu", "Parts/PHFinish.png", "Plugins/ProceduralHubs.dll", "LICENSE")])
        self.assertTrue(self.archive.read(ROOT + "Parts/PHFinish.png").startswith(b"\x89PNG"))
        self.assertTrue(self.archive.read(ROOT + "Plugins/ProceduralHubs.dll").startswith(b"MZ"))

    def test_controls(self):
        text = self.archive.read(ROOT + "Parts/Hub.cfg").decode()
        self.assertNotIn("@", text)
        _, fixed, generated = text.split("PART\n")
        for record in (fixed, generated):
            self.assertIn("node_stack_top = 0, 0.875, 0, 0, 1, 0, 1", record)
            self.assertIn("node_stack_bottom = 0, -0.875, 0, 0, -1, 0, 1", record)
            self.assertIn("model = ProceduralHubs/Parts/Hub", record)
            self.assertIn("name = PHPrototype", record)
        self.assertIn("generateSide = false", fixed)
        self.assertIn("node_stack_phSide0 = 0, 0, 0.875, 0, 0, 1, 1", fixed)
        self.assertIn("generateSide = true", generated)
        self.assertEqual(generated.count("node_stack_"), 2)

    def test_geometry(self):
        data = self.archive.read(ROOT + "Parts/Hub.mu")
        self.assertEqual(unpack_from("<ii", data), (76543, 5))
        self.assertIn(b"PHBody", data)
        self.assertIn(b"PHFinish.png", data)
        start = data.index(bytes.fromhex("070000000d000000"))
        count, groups, tag = unpack_from("<3i", data, start + 8)
        self.assertEqual((groups, tag), (1, 14))
        self.assertLessEqual(count, 3000)
        positions = [unpack_from("<3f", data, start + 20 + i*12) for i in range(count)]
        self.assertEqual([(min(v), max(v)) for v in zip(*positions)],
                         [(-.625, .625), (-.875, .875), (-.625, .875)])
        cursor = start + 20 + 12*count
        self.assertEqual(unpack_from("<i", data, cursor)[0], 15)
        cursor += 4 + 8*count
        self.assertEqual(unpack_from("<i", data, cursor)[0], 17)
        normals = [unpack_from("<3f", data, cursor + 4 + i*12) for i in range(count)]
        for normal in normals:
            self.assertAlmostEqual(math.hypot(*normal), 1, places=5)
        cursor += 4 + 12*count
        tag, size = unpack_from("<ii", data, cursor)
        self.assertEqual(tag, 19)
        self.assertEqual(size % 3, 0)
        self.assertLessEqual(size // 3, 1500)
        indices = unpack_from("<%di" % size, data, cursor + 8)
        self.assertTrue(all(0 <= i < count for i in indices))
        self.assertEqual(unpack_from("<i", data, cursor + 8 + size*4)[0], 22)
        self.check_core_faces(positions, normals, indices)
        boxes = []
        for name in (b"Core", b"Axial", b"Side"):
            offset = data.index(name) + len(name) + 40 + 4 + 9 + 4
            kind, trigger, *box = unpack_from("<iB6f", data, offset)
            self.assertEqual((kind, trigger), (28, 0))
            boxes.append(box)
        for axis, sign in ((1, 1), (1, -1), (2, 1)):
            for scale in (.5, 1, 2):
                extent = max(sign*b[axis+3] + b[axis]/2 for b in boxes)
                self.assertEqual(extent * scale, .875 * scale)
                self.assertEqual(max(sign*p[axis] for p in positions) * scale, extent * scale)

    def check_core_faces(self, positions, normals, indices):
        # The collar extrema mask gaps in the body bounding box. Inspect the
        # actual indexed triangles at the eight corners of the shared cube.
        half = .625
        for axis in range(3):
            u, v = (axis + 1) % 3, (axis + 2) % 3
            for sign in (-1, 1):
                with self.subTest(axis="XYZ"[axis], sign=sign):
                    triangles = []
                    for offset in range(0, len(indices), 3):
                        group = indices[offset:offset+3]
                        points = [positions[i] for i in group]
                        if not all(p[axis] == sign * half and abs(p[u]) == abs(p[v]) == half
                                   for p in points):
                            continue
                        a, b, c = points
                        cross = ((b[u]-a[u]) * (c[v]-a[v]) - (c[u]-a[u]) * (b[v]-a[v]))
                        self.assertEqual(sign * cross, (2 * half)**2)
                        self.assertTrue(all(normals[i][axis] == sign for i in group))
                        triangles.append(set(points))
                    self.assertEqual(len(triangles), 2)
                    # The shared edge must be a diagonal, not an outer edge.
                    p, q = triangles[0] & triangles[1]
                    self.assertEqual((p[u], p[v]), (-q[u], -q[v]))


if __name__ == "__main__":
    unittest.main()
