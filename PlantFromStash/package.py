"""Builds the release zip. Run after building both projects in Release."""
import os, sys, zipfile
here = os.path.dirname(os.path.abspath(__file__))
out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(here, "PlantFromStash-1.0.0.zip")
files = {
    "BepInEx/plugins/PlantFromStash/PlantFromStash.dll": "Client/bin/Release/net10.0/PlantFromStash.dll",
    "SPT_Runtime/user/mods/PlantFromStash/PlantFromStash.Server.dll": "Server/bin/Release/net10.0/PlantFromStash.Server.dll",
    "SPT_Runtime/user/mods/PlantFromStash/LICENSE.txt": "LICENSE.txt",
}
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    for name, src in files.items(): z.write(os.path.join(here, src), name)
print(out)
