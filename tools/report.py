"""Read one complete KSP.log without changing the game, its saves or the log."""
import argparse
import json
import re
from pathlib import Path


def summarize(lines):
    started = released = live = zeroes = 0
    sessions, errors = [], []
    active = None
    for line_no, line in enumerate(lines, 1):
        if "[PH] Start " in line or "[PH] Destroy " in line:
            start = "[PH] Start " in line
            started += int(start)
            released += int(not start)
            live = started - released
            zeroes += int(live == 0)
            fields = dict(re.findall(r"(live|started|released)=(-?\d+)", line))
            if (live < 0 or fields.get("live") != str(live) or
                    fields.get("started" if start else "released") != str(started if start else released)):
                errors.append(f"Counter mismatch at line {line_no}")
        if "[PHPerf] " not in line:
            continue
        event, *pairs = line.split("[PHPerf] ", 1)[1].split()
        fields = dict(p.split("=", 1) for p in pairs if "=" in p)
        if event == "start":
            active = {"setup": fields, "runs": [], "status": "incomplete"}
            sessions.append(active)
        elif active is None:
            errors.append(f"Missing start at line {line_no}")
        elif event == "cancelled":
            active["status"] = "cancelled"
            active = None
        elif event == "result":
            runs = active["runs"]
            try:
                if (int(fields["run"]) != len(runs)+1 or not 60 <= float(fields["seconds"]) < 61
                        or any(fields[k] != active["setup"][k] for k in ("scene", "parts"))
                        or int(fields["gc0"]) < 0):
                    raise ValueError
                for metric in ("wall", "cpu", "gpu"):
                    if metric != "wall" and fields[metric] == "NA":
                        continue
                    count, median, p95, peak = fields[metric].split("/")
                    if int(count) < 1 or not float(peak) > 0:
                        raise ValueError
                    for value in (median, p95):
                        if value != ">200" and not 0 < float(value) <= 200:
                            raise ValueError
                for key in ("before", "after"):
                    managed, unity, reserved, graphics = fields[key].split("/")
                    for value in (managed, unity, reserved, graphics):
                        if value != "NA" and int(value) < 0:
                            raise ValueError
            except (KeyError, ValueError):
                errors.append(f"Invalid measurement at line {line_no}")
                active["status"] = "invalid"
                active = None
                continue
            runs.append(fields)
            if len(runs) == 3:
                active["status"] = "complete"
                active = None
    return {"started": started, "released": released, "live": live,
            "returns_to_zero": zeroes, "sessions": sessions, "errors": errors}


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("log", type=Path)
    args = parser.parse_args()
    with args.log.open(encoding="utf-8-sig", errors="replace") as source:
        report = summarize(source)
    print(json.dumps(report, indent=2))
    if report["errors"] or any(s["status"] != "complete" for s in report["sessions"]):
        raise SystemExit(1)
    if not report["sessions"]:
        raise SystemExit("No performance sessions. Lifecycle counters only.")
