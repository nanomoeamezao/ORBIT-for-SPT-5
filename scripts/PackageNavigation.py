from hashlib import sha256
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile


orbit = Path(__file__).resolve().parents[1]
pathing = orbit.parent / "pathing-fixes-spt5"
source = {
    orbit: ("ORBIT-FORK.md", "NAVIGATION-RESULTS.md", "NAVIGATION-COMPARISON.md", "TEST-RESULTS.md", "SPT5-TEST.md", "scripts/PackageNavigation.py",
            "testing/observer/BotTrial.cs", "testing/observer/BotTrial.md", "testing/observer/OrbitObserver.cs",
            "testing/observer/OrbitObserver.csproj", "LICENSE"),
    pathing: ("LICENSE", "TEST-BUILD.md", "testing/.gitignore", "testing/README.md", "testing/catalog.py",
              "testing/prepare.ps1", "testing/report.py", "testing/run.ps1", "testing/test_report.py",
              "testing/stage.ps1", "testing/test_stage.ps1", "testing/navigation_report.py", "testing/test_navigation_report.py",
              "testing/driver/Driver.cs", "testing/driver/Entry.cs", "testing/driver/Exit.cs",
              "testing/driver/NavigationProbe.cs", "testing/driver/NavigationStack.cs",
              "testing/driver/StackChecks/Program.cs", "testing/driver/StackChecks/StackChecks.csproj",
              "testing/driver/NavRaidDriver.csproj", "testing/driver/launch.py",
              "testing/Scanner/Scanner.csproj", "testing/Scanner/DoorWalk.cs", "testing/Scanner/Hazards.cs", "testing/Scanner/Paths.cs",
              "testing/Scanner/Rebuild.cs", "testing/Scanner/RebuildWindow.cs",
              "testing/Scanner/Scan.cs", "testing/Scanner/Targets.cs", "testing/Scanner/Walk.cs")
}
files = {}
for root, names in source.items():
    for name in names:
        path = root / name
        if not path.resolve(strict=True).is_relative_to(root) or not path.is_file():
            raise ValueError(f"Unexpected source path {path}")
        data = path.read_bytes()
        data.decode("utf-8-sig")
        files[f"{root.name}/{name}"] = data

target = orbit / "dist/ORBIT-navigation-SPT5-48982-source.zip"
target.parent.mkdir(exist_ok=True)
with ZipFile(target, "w", compression=ZIP_DEFLATED) as archive:
    for name, data in files.items():
        archive.writestr(name, data)
with ZipFile(target) as archive:
    if list(files) != archive.namelist() or any(archive.read(k) != v for k, v in files.items()):
        raise ValueError("Source archive differs from the allowlist")
digest = sha256(target.read_bytes()).hexdigest().upper()
target.with_suffix(".zip.sha256").write_text(f"{digest}  {target.name}\n", encoding="ascii")
print(target.name, len(files), digest)
