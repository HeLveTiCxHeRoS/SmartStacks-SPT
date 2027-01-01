import hashlib
import json
import shutil
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
VERSION = "1.1.0"
DEST = ROOT / "release"
DEST.mkdir(parents=True, exist_ok=True)
CONFIG = ROOT / "server/config.json"
config = json.loads(CONFIG.read_text(encoding="utf-8-sig"))
lines = ["# Supported items", "", "Explicit SPT 5.0.1 IDs; defaults only. Custom items are not auto-enabled.", ""]
for category in config["Categories"]:
    lines.extend(["## " + category["Name"], "", "| Name | Stack limit | Template ID |", "|---|---:|---|"])
    for item in category["Items"]:
        lines.append(f"| {item['Name']} | {item['StackSize']} | {item['TemplateId']} |")
    lines.append("")
(ROOT / "SUPPORTED-ITEMS.md").write_text("\n".join(lines)+"\n", encoding="utf-8")
archive = DEST / f"SmartStacks-{VERSION}-SPT5-TEST.zip"
runtime = "SPT_Runtime/user/mods/SmartStacks/"
payload = {
    runtime + "SmartStacks.dll": ROOT / "server/bin/Release/net10.0/SmartStacks.dll",
    runtime + "config.json": CONFIG,
    runtime + "README.md": ROOT / "README.md",
    runtime + "CHANGELOG.md": ROOT / "CHANGELOG.md",
    runtime + "SUPPORTED-ITEMS.md": ROOT / "SUPPORTED-ITEMS.md",
    "LICENSE": ROOT / "LICENSE",
}
with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as output:
    for name, source in sorted(payload.items()):
        info = zipfile.ZipInfo(name, date_time=(2027, 1, 1, 0, 0, 0))
        info.compress_type = zipfile.ZIP_DEFLATED
        output.writestr(info, source.read_bytes(), compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)
with zipfile.ZipFile(archive, "r") as output:
    assert output.testzip() is None
    assert output.namelist() == sorted(payload)
    for name, source in payload.items():
        assert output.read(name) == source.read_bytes()
digest = hashlib.sha256(archive.read_bytes()).hexdigest()
(DEST / (archive.name + ".sha256.txt")).write_text(f"{digest}  {archive.name}\n", encoding="ascii")
for name in ("README.md", "LICENSE", "CHANGELOG.md", "BUILD.md", "SUPPORTED-ITEMS.md"):
    shutil.copy2(ROOT / name, DEST / name)
for name in ("FORGE-LISTING-EN.md", "candidates.md", "TEST-STATUS.md", "PLAN.md"):
    source=ROOT / "docs" / name
    if source.exists():
        shutil.copy2(source, DEST / name)
source_dir = DEST / "Source"
source_files = [
    "README.md", "CHANGELOG.md", "LICENSE", "BUILD.md", "SUPPORTED-ITEMS.md", ".editorconfig",
    "NuGet.Config", "server/SmartStacks.csproj", "server/Configuration.cs",
    "server/Registration.cs", "server/StackPolicy.cs", "server/GenerationPatches.cs",
    "server/InventoryPatches.cs", "server/config.json", "tests/generate_config.py",
    "tests/test_whitelist.py", "tests/Native/NativeChecks.cs", "tests/Native/SmartStacksTests.csproj",
    "tools/check_profile_stacks.py", "tools/package_release.py",
    "docs/PLAN.md", "docs/candidates.md", "docs/FORGE-LISTING-EN.md", "docs/TEST-STATUS.md"
]
for name in source_files:
    source = ROOT / name
    if not source.is_file():
        continue
    target = source_dir / name
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, target)
print(f"ZIP: {archive} ({archive.stat().st_size} bytes)")
print(f"SHA256: {digest}")
print(f"Verified {len(payload)} archive entries. Source files staged: {len(source_files)} requested.")

