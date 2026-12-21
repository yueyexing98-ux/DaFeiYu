"""Check the five desktop archives and optionally pin them for DSH. Python 3.10+."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import stat
import tarfile
import zipfile


ROOT = Path(__file__).resolve().parents[1]
PACKAGES = {"DaFeiYu-win-x64.zip"} | {
    f"DaFeiYu-{platform}-{arch}.{suffix}"
    for platform, suffix in (("osx", "zip"), ("linux", "tar.gz"))
    for arch in ("arm64", "x64")
}


def check(condition, message):
    if not condition:
        raise ValueError(message)


def digest(stream):
    result = hashlib.sha256()
    while block := stream.read(512 * 1024):
        result.update(block)
    return result.hexdigest()


def file_digest(path):
    with path.open("rb") as stream:
        return digest(stream)


def inspect(path, windows):
    contents = {}
    linux = path.name.endswith(".tar.gz")
    mac = "-osx-" in path.name
    app = "DaFeiYu.app/Contents/"
    licenses = app + "Resources/" if mac else "DaFeiYu/" if linux else ""
    instructions = ("DaFeiYu/" if linux else "") + "使用说明.txt"
    launch = app + "MacOS/DaFeiYu" if mac else "DaFeiYu/DaFeiYu" if linux else "DaFeiYu.exe"
    required = {instructions, launch, licenses + "Licenses/NOTICE.txt", licenses + "Licenses/Audio.md",
                licenses + "Licenses/NVorbis.txt"}
    helpers = {("DaFeiYu/" if linux else "") + "Integrations/" + name: ROOT / "integrations" / name
               for name in ("README.md", "dafeiyu.py", "dafeiyu.mjs")}
    required.update(helpers)
    credits = {
        "DaFeiYu-LICENSE.txt": "LICENSE",
        "THIRD_PARTY_NOTICES.md": "THIRD_PARTY_NOTICES.md",
        "Character-LICENSE.txt": "src/whale/LICENSE",
        "Character-attribution.md": "src/whale/ASSET_LICENSE.md",
        "NOTICE.txt": "src/agent-libs/NOTICE.txt",
        "ZstdSharp.txt": "src/agent-libs/LICENSE-ZstdSharp.txt",
        "Zstandard.txt": "src/agent-libs/LICENSE-Zstandard.txt",
        "Audio.md": "src/audio/CREDITS.md",
        "NVorbis.txt": "src/audio/NVorbis-LICENSE.txt",
    }
    if linux or mac:
        credits["HarborRound-OFL.txt"] = "desktop/OFL-License.txt"
        for library in ("dotnet", "skiasharp", "harfbuzzsharp"):
            for doc in ("LICENSE", "THIRD-PARTY-NOTICES"):
                required.add(licenses + "Licenses/" + library + "-" + doc + (".TXT" if library == "dotnet" else ".txt"))
    else:
        required.add(licenses + "Licenses/system.text.json.txt")
    required.update(licenses + "Licenses/" + name for name in credits)
    if linux:
        required.update({"DaFeiYu/lib/DaFeiYu", "DaFeiYu/lib/DaFeiYu.dll",
                         "DaFeiYu/lib/DaFeiYu.deps.json", "DaFeiYu/lib/DaFeiYu.runtimeconfig.json"})
    if mac:
        required.update(app + name for name in ("Info.plist", "_CodeSignature/CodeResources",
                        "Resources/DaFeiYu.icns", "MacOS/libAvaloniaNative.dylib",
                        "MacOS/libSkiaSharp.dylib", "MacOS/libHarfBuzzSharp.dylib"))

    def record(name, mode, stream):
        license_file = re.fullmatch(re.escape(licenses) + r"Licenses/[\w.-]+\.(?:txt|md)", name, re.I)
        runtime = linux and re.fullmatch(r"DaFeiYu/lib/(?:[\w.-]+\.(?:dll|so)|createdump|OFL-License\.txt)", name)
        check(name in required or license_file or runtime, f"Unexpected file in {path.name}: {name}")
        check(name not in contents, f"Duplicate entry: {name}")
        with stream:
            contents[name] = (stat.S_IMODE(mode), digest(stream))

    if linux:
        with tarfile.open(path, "r:gz") as archive:
            for item in archive:
                check(item.isfile(), f"Not a regular file: {item.name}")
                record(item.name, item.mode, archive.extractfile(item))
    else:
        with zipfile.ZipFile(path) as archive:
            for item in archive.infolist():
                mode = item.external_attr >> 16
                check(stat.S_ISREG(mode), f"Not a regular file: {item.filename}")
                record(item.filename, mode, archive.open(item))

    check(required <= contents.keys(), f"Missing in {path.name}: {required - contents.keys()}")
    for executable in ([launch, "DaFeiYu/lib/DaFeiYu"] if linux else [launch]):
        check(contents[executable][0] & 0o111, f"Missing execute bit: {executable}")
    check(contents[instructions][1] == file_digest(ROOT / "desktop" / "使用说明.txt"), "Outdated instructions")
    for name, source in credits.items():
        check(contents[licenses + "Licenses/" + name][1] == file_digest(ROOT / source), "Mismatched credit " + name)
    for name, source in helpers.items():
        check(contents[name] == (0o644, file_digest(source)), f"Bad integration helper: {name}")
    if launch == "DaFeiYu.exe":
        check(contents[launch][1] == file_digest(windows), f"Windows payload differs from {windows}")
    return contents


def verify(folder, windows):
    # The public plugin release also lists the source and plugin bundles.
    # Keep desktop-only builds valid and verify any extra downloads present.
    version = json.loads((ROOT / "plugins/dafeiyu/package.json").read_text("utf8"))["version"]
    extras = {"DaFeiYu-source.zip", "DaFeiYu-source.sha256", f"dsh-plugin-dafeiyu-{version}.tgz",
              f"DaFeiYu-plugins-{version}.zip", f"DaFeiYu-plugins-{version}.sha256"}
    sums = {}
    for line in (folder / "SHA256SUMS.txt").read_text("ascii").splitlines():
        expected, name = line.split("  ", 1)
        check(name in PACKAGES | extras and name not in sums and re.fullmatch("[0-9a-f]{64}", expected),
              f"Unexpected checksum entry: {name}")
        sums[name] = expected
    check(PACKAGES <= sums.keys(), f"Missing checksums: {PACKAGES - sums.keys()}")
    present = {p.name for p in folder.iterdir() if p.name.startswith(("DaFeiYu-", "dsh-plugin-dafeiyu-"))}
    check(PACKAGES <= present <= sums.keys(), "Unexpected archive set")
    result = {}
    for name, expected in sums.items():
        path = folder / name
        if name not in present:
            continue
        check(path.is_file() and not path.is_symlink(), f"Expected a regular file: {name}")
        check(file_digest(path) == expected, f"SHA-256 mismatch: {name}")
        if name in extras:
            print(f"PASS {name} (SHA-256)")
            continue
        result[name] = inspect(path, windows)
        print(f"PASS {name} ({len(result[name])} files)")
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", nargs="?", type=Path, default=ROOT / "release")
    parser.add_argument("--windows", type=Path, default=ROOT / "artifacts/windows/DaFeiYu.exe")
    parser.add_argument("--compare", type=Path, help="Independently rebuilt release folder")
    parser.add_argument("--write-dsh-manifest", action="store_true", help="Pin the verified desktop files in the DSH plugin")
    args = parser.parse_args()
    primary = verify(args.folder, args.windows)
    if args.compare:
        rebuilt = verify(args.compare, args.windows)
        for name, entries in primary.items():
            other = rebuilt[name]
            changed = [f for f in entries.keys() | other.keys() if entries.get(f) != other.get(f)]
            check(not changed, f"Payload or permission differences in {name}: {changed}")
        print(f"PASS identical contents and permissions for {sum(map(len, primary.values()))} files")
    if args.write_dsh_manifest:
        source = ROOT / "plugins/dafeiyu"
        version = json.loads((source / "package.json").read_text("utf8"))["version"]
        check((ROOT / "desktop/使用说明.txt").read_text("utf-8-sig").splitlines()[0].endswith(" " + version),
              "DSH and desktop versions differ")
        targets = {}
        for name, files in sorted(primary.items()):
            rid = name.removeprefix("DaFeiYu-").split(".")[0]
            tree = "".join(f"{files[key][1]}  {key}\n" for key in sorted(files)).encode()
            path = args.folder / name
            targets[rid] = {"file": name, "size": path.stat().st_size, "sha256": file_digest(path),
                            "count": len(files), "tree": hashlib.sha256(tree).hexdigest()}
        manifest = json.dumps({"version": version, "targets": targets}, indent=2)
        (source / "dsh/release.json").write_text(manifest + "\n", encoding="utf8", newline="\n")
        print(f"Pinned {len(targets)} DSH desktop archives for {version}")
