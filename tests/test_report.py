import unittest

from tools.report import summarize

START = "[PHPerf] start scene=EDITOR parts=5"
ROW = ("[PHPerf] result scene=EDITOR run={} parts=5 seconds=60.012 "
       "wall=3600/16.7/17.0/25.000 cpu=NA gpu=NA before=1/2/3/NA after=2/3/4/NA gc0=0")


class ReportTests(unittest.TestCase):
    def test_complete(self):
        data = summarize([START] + [ROW.format(i) for i in [1, 2, 3]])
        self.assertEqual(data["errors"], [])
        self.assertEqual(data["sessions"][0]["status"], "complete")
        self.assertEqual(data["sessions"][0]["runs"][0]["gpu"], "NA")

    def test_invalid(self):
        for row in [ROW.format(2), ROW.format(1).replace("60.012", "2"),
                    ROW.format(1).replace("EDITOR", "FLIGHT"), "[PHPerf] result"]:
            self.assertTrue(summarize([START, row])["errors"])

    def test_interruption(self):
        data = summarize([START, "[PHPerf] cancelled reason=focus", START, ROW.format(1)])
        self.assertEqual([s["status"] for s in data["sessions"]], ["cancelled", "incomplete"])

    def test_lifetime(self):
        rows = ["[PH] Start PHFixed live=1 started=1", "[PH] Destroy live=0 released=1"]
        self.assertEqual(summarize(rows)["returns_to_zero"], 1)
        self.assertTrue(summarize(rows[1:])["errors"])
