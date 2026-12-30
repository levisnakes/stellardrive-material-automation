"""Puts the built mod and its documents in out/, ready to install. Publishes nothing."""
import hashlib, pathlib, re, zipfile
ROOT = pathlib.Path(__file__).resolve().parent.parent; OUT = ROOT/"out"
version = re.search(r"<Version>(.+?)</Version>", (ROOT/"MaterialAutomation.csproj").read_text(encoding="utf-8")).group(1)
name = OUT/f"MaterialAutomation-{version}-rc1.zip"
with zipfile.ZipFile(name, "w", zipfile.ZIP_DEFLATED) as z:
    z.write(OUT/"MaterialAutomation.dll", "Mods/MaterialAutomation.dll")
    for f in ["README.md", "CHANGELOG.md", "LICENSE", *(f"docs/{n}.md" for n in ("RECIPES","RESEARCH","BALANCE","BENCHMARKS","PLAYTEST","KNOWN_ISSUES","TEST-RESULTS")), *(f"media/{n}.png" for n in ("assembly","fluids","engines","control"))]: z.write(ROOT/f, "Material Automation/"+f)
with zipfile.ZipFile(name) as z: assert z.testzip() is None; print(name, name.stat().st_size, len(z.namelist()), "files"); print("DLL", hashlib.sha256(z.read("Mods/MaterialAutomation.dll")).hexdigest())
