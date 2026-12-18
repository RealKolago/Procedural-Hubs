"""Build from local KSP references only. Never write into the game installation."""
from pathlib import Path
import argparse
import subprocess
import tempfile
import zipfile

from model import model, texture

ROOT = Path(__file__).resolve().parents[1]
REFERENCES = ("mscorlib", "System", "System.Core", "Assembly-CSharp", "UnityEngine",
              "UnityEngine.CoreModule", "UnityEngine.PhysicsModule", "UnityEngine.UI",
              "UnityEngine.UIModule", "UnityEngine.AnimationModule")


def compile_cs(managed, output, sources, target, extra=(), references=REFERENCES):
    sdk = subprocess.check_output(["dotnet", "--list-sdks"], text=True).strip().splitlines()
    version, base = sdk[-1].split(" [", 1)
    compiler = Path(base.rstrip("]")) / version / "Roslyn/bincore/csc.dll"
    refs = [managed / (name + ".dll") for name in references + extra]
    for path in [compiler, *refs]:
        if not path.is_file():
            raise SystemExit("Missing build input: " + str(path))
    subprocess.run(["dotnet", str(compiler), "/nologo", "/nostdlib+", "/deterministic+",
                    "/optimize+", "/warnaserror+", "/target:" + target, "/out:" + str(output),
                    *("/reference:" + str(p) for p in refs), *sources], check=True)


def config():
    template = (ROOT / "parts/Hub.cfg").read_text(encoding="utf-8")
    fixed = "node_stack_phSide0 = 0, 0, 0.875, 0, 0, 1, 1"
    return "\n".join(template.replace("@MODE@", mode).replace("@GENERATE@", flag)
                     .replace("@SIDE@", side) for mode, flag, side in
                     [("Fixed", "false", fixed), ("Generated", "true", "// Side supplied by PHPrototype")])


def build(ksp, diagnostics=False, multi=False):
    managed = ksp.resolve() / "KSP_x64_Data/Managed"
    out = ROOT / "out"
    out.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=out) as folder:
        folder = Path(folder)
        if multi:
            from multi_model import multi_model
            dll = folder / "ProceduralHubsMulti.dll"
            compile_cs(managed, dll, sorted((ROOT / "multi").glob("*.cs")), "library",
                       ("UnityEngine.IMGUIModule", "UnityEngine.InputLegacyModule", "UnityEngine.TextRenderingModule"))
            checks = folder / "MultiTests.exe"
            compile_cs(managed, checks, [ROOT / "multi/PlannerRules.cs", ROOT / "multi/DraftHistory.cs",
                                         ROOT / "multi/StationTree.cs", ROOT / "multi/StationChart.cs", ROOT / "multi/StationPlan.cs", ROOT / "multi/Layout.cs", ROOT / "multi/TubeMesh.cs", ROOT / "multi/NodeRemoval.cs",
                                         ROOT / "multi/Outline.cs", ROOT / "multi/BodyMeshes.cs", ROOT / "multi/RoundedProfile.cs",
                                         ROOT / "tests/BodyTests.cs", ROOT / "tests/MultiTests.cs", ROOT / "tests/NodeRemovalTests.cs"],
                       "exe", references=("mscorlib", "System", "System.Core"))
            subprocess.run([str(checks)], check=True)
            archive = folder / "PH-02.zip"
            prefix = "GameData/ProceduralHubs/"
            with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as package:
                package.write(dll, prefix + "Plugins/ProceduralHubsMulti.dll")
                package.write(ROOT / "parts/Multi.cfg", prefix + "Parts/Multi.cfg")
                package.writestr(prefix + "Parts/Multi.mu", multi_model())
                package.writestr(prefix + "Parts/PH02Finish.png", texture())
                package.write(ROOT / "LICENSE", prefix + "LICENSE")
            archive.replace(out / archive.name)
            print(out / archive.name)
            return
        if diagnostics:
            dll = folder / "PHDiagnostics.dll"
            compile_cs(managed, dll, sorted((ROOT / "diagnostics").glob("*.cs")), "library",
                       ("UnityEngine.InputLegacyModule", "UnityEngine.ProfilerModule"))
            checks = folder / "SamplingTests.exe"
            compile_cs(managed, checks, [ROOT / "diagnostics/Sampling.cs",
                                         ROOT / "tests/SamplingTests.cs"], "exe")
            subprocess.run([str(checks)], check=True)
            archive = folder / "PHDiagnostics.zip"
            with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as package:
                package.write(dll, "GameData/PHDiagnostics/Plugins/PHDiagnostics.dll")
                package.write(ROOT / "LICENSE", "GameData/PHDiagnostics/LICENSE")
            archive.replace(out / archive.name)
            print(out / archive.name)
            return
        dll = folder / "ProceduralHubs.dll"
        compile_cs(managed, dll, sorted((ROOT / "src").glob("*.cs")), "library")
        checks = folder / "LayoutTests.exe"
        compile_cs(managed, checks, [ROOT / "src/HubLayout.cs", ROOT / "tests/LayoutTests.cs"], "exe")
        subprocess.run([str(checks)], check=True)
        archive = folder / "ProceduralHubs-prototype.zip"
        prefix = "GameData/ProceduralHubs/"
        with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as package:
            package.write(dll, prefix + "Plugins/ProceduralHubs.dll")
            package.writestr(prefix + "Parts/Hub.cfg", config())
            package.writestr(prefix + "Parts/Hub.mu", model())
            package.writestr(prefix + "Parts/PHFinish.png", texture())
            package.write(ROOT / "LICENSE", prefix + "LICENSE")
        archive.replace(out / archive.name)
        print(out / archive.name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("ksp", type=Path, help="Windows KSP 1.12.5 installation directory")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--multi", action="store_true", help="Build only the PH-02 experimental part")
    mode.add_argument("--diagnostics", action="store_true", help="Build only the optional scene probe")
    args = parser.parse_args()
    build(args.ksp, args.diagnostics, args.multi)
