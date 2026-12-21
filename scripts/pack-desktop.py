"""Package the tested builds. Python 3.10+, standard library only."""
import argparse
import hashlib
from pathlib import Path
import os
import plistlib
import shutil
import stat
import struct
import subprocess
import tarfile
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
RIDS = ("win-x64", "osx-arm64", "osx-x64", "linux-x64", "linux-arm64")
parser = argparse.ArgumentParser()
parser.add_argument("--build", type=Path, required=True, help="directory containing publish/ and single/")
parser.add_argument("--nuget", type=Path, default=Path(os.getenv('NUGET_PACKAGES', Path.home()/'.nuget/packages')))
parser.add_argument("--windows", type=Path, default=ROOT/"artifacts/windows/DaFeiYu.exe")
parser.add_argument("--sign-tool", default="rcodesign", help="apple-codesign 0.29+")
parser.add_argument("--out", type=Path, default=ROOT/"release")
parser.add_argument("--rid", choices=RIDS, action="append")
args = parser.parse_args()
args.out.mkdir(parents=True, exist_ok=True)


def check(ok, what):
    if not ok:
        raise ValueError(what)


def integrations(dest):
    dest.mkdir(exist_ok=True)
    for name in ("README.md", "dafeiyu.py", "dafeiyu.mjs"):
        shutil.copyfile(ROOT/"integrations"/name, dest/name)


def licenses(dest, rid):
    dest.mkdir(parents=True, exist_ok=True)
    for source, name in [
        ("LICENSE", "DaFeiYu-LICENSE.txt"),
        ("THIRD_PARTY_NOTICES.md", "THIRD_PARTY_NOTICES.md"),
        ("src/whale/LICENSE", "Character-LICENSE.txt"),
        ("src/whale/ASSET_LICENSE.md", "Character-attribution.md"),
        ("src/agent-libs/LICENSE-ZstdSharp.txt", "ZstdSharp.txt"),
        ("src/agent-libs/LICENSE-Zstandard.txt", "Zstandard.txt"),
        ("src/agent-libs/NOTICE.txt", "NOTICE.txt"),
        ("src/audio/CREDITS.md", "Audio.md"),
        ("src/audio/NVorbis-LICENSE.txt", "NVorbis.txt"),
    ]:
        shutil.copyfile(ROOT/source, dest/name)
    if rid.startswith("win"):
        seen = set()
        for name in ("system.text.json", "system.text.encodings.web", "system.io.pipelines", "microsoft.bcl.asyncinterfaces"):
            notice = args.nuget/name/"10.0.16"/"THIRD-PARTY-NOTICES.TXT"
            content = notice.read_bytes()
            if content not in seen:
                (dest/(name+".txt")).write_bytes(content)
                seen.add(content)
        return
    shutil.copyfile(ROOT/"desktop/OFL-License.txt", dest/"HarborRound-OFL.txt")
    runtime = args.nuget/("microsoft.netcore.app.runtime."+rid)
    version = max(runtime.iterdir(), key=lambda p: tuple(map(int, p.name.split("."))))
    for f in ("LICENSE.TXT", "THIRD-PARTY-NOTICES.TXT"):
        shutil.copyfile(version/f, dest/("dotnet-"+f))
    platform = "macos" if rid.startswith("osx") else "linux"
    for name, ver in [("skiasharp", "2.88.9"), ("harfbuzzsharp", "8.3.1.1")]:
        target = args.nuget/(name+".nativeassets."+platform)/ver
        for f in ("LICENSE.txt", "THIRD-PARTY-NOTICES.txt"):
            shutil.copyfile(target/f, dest/(name+"-"+f))


def icon():
    """Wrap existing lossless ICO frames, without resampling."""
    source = (ROOT/"src/pulse.ico").read_bytes()
    chunks = []
    for i in range(struct.unpack_from("<H", source, 4)[0]):
        w, h, _, _, _, _, length, offset = struct.unpack_from("<4B2H2I", source, 6 + i*16)
        tag = {16:b'icp4', 32:b'icp5', 64:b'icp6', 128:b'ic07'}.get(w)
        if not tag:
            continue
        png = source[offset:offset+length]
        check(png[:4] == b"\x89PNG" and w == h, "ICO frame")
        chunks.append(struct.pack(">4sI", tag, 8+len(png)) + png)
    frames = b"".join(chunks)
    return struct.pack(">4sI", b"icns", 8+len(frames)) + frames


def macho_architectures(blob):
    if blob[:4] == bytes.fromhex("cafebabe"):
        for i in range(struct.unpack_from(">I", blob, 4)[0]):
            cpu, _, offset, size, _ = struct.unpack_from(">5I", blob, 8+i*20)
            yield cpu, memoryview(blob)[offset:offset+size]
    else:
        yield struct.unpack_from("<I", blob, 4)[0], memoryview(blob)


def check_macho(data, app_info=None):
    """Check the page and resource digests of an already signed Mach-O slice."""
    check(data[:4] == bytes.fromhex("cffaedfe"), "not a 64-bit Mach-O")
    pos = 32
    for _ in range(struct.unpack_from("<I", data, 16)[0]):
        kind, size = struct.unpack_from("<II", data, pos)
        if kind == 0x1d:
            start, length = struct.unpack_from("<II", data, pos+8)
            break
        pos += size
    else:
        raise ValueError("Missing code signature")
    check(start+length <= len(data), "signature bounds")
    magic, total, count = struct.unpack_from(">3I", data, start)
    check(magic == 0xfade0cc0 and total <= length, "signature table")
    page_count = 0
    ids = []
    for i in range(count):
        kind, offset = struct.unpack_from(">II", data, start+12+i*8)
        if kind != 0 and not 0x1000 <= kind < 0x1006:
            continue
        at = start+offset
        magic, size, _, flags, hashes, _, special, pages, limit, width, method, _, bits = struct.unpack_from(">9I4B", data, at)
        check(magic == 0xfade0c02 and flags & 2, "ad-hoc directory")
        digest = {1:hashlib.sha1, 2:hashlib.sha256, 3:hashlib.sha256, 4:hashlib.sha384}[method]
        ids.append(digest(data[at:at+size]).digest()[:20])
        def match(index, content):
            left = at+hashes+index*width
            check(digest(content).digest()[:width] == data[left:left+width], "signature page or resource mismatch")
        page_size = 1 << bits
        check(limit == start and pages == (limit+page_size-1)//page_size, "coverage")
        for index in range(pages):
            match(index, data[index*page_size:min(limit, (index+1)*page_size)])
        if app_info:
            check(special >= 3, "bundle signature")
            match(-1, (app_info/"Info.plist").read_bytes())
            match(-3, (app_info/"_CodeSignature/CodeResources").read_bytes())
        page_count += pages
    check(page_count > 0, "empty signed code")
    return page_count, ids


def mac(folder, rid):
    contents = folder / "DaFeiYu.app/Contents"
    binary = contents/"MacOS"
    resource = contents/"Resources"
    binary.mkdir(parents=True)
    resource.mkdir()
    src = args.build/"single"/rid
    for file in src.iterdir():
        if file.name == "DaFeiYu" or file.suffix == ".dylib":
            shutil.copyfile(file, binary/file.name)
    licenses(resource/"Licenses", rid)
    (resource/"DaFeiYu.icns").write_bytes(icon())
    info = {
        "CFBundleName":"DaFeiYu", "CFBundleDisplayName":"大肥鱼干饭记",
        "CFBundleIdentifier":"local.dafeiyu.desktop", "CFBundleExecutable":"DaFeiYu",
        "CFBundlePackageType":"APPL", "CFBundleSignature":"????",
        "CFBundleVersion":"221", "CFBundleShortVersionString":"0.22.1",
        "CFBundleIconFile":"DaFeiYu.icns", "CFBundleDevelopmentRegion":"zh_CN",
        "LSMinimumSystemVersion":"15.0", "LSUIElement":True,
        "NSHighResolutionCapable":True, "NSPrincipalClass":"NSApplication",
    }
    (contents/"Info.plist").write_bytes(plistlib.dumps(info))
    log = args.build/(rid+"-sign.log")
    with log.open("w", encoding="utf-8") as output:
        subprocess.run([args.sign_tool, "sign", "--timestamp-url", "none", str(contents.parent)],
                       stdout=output, stderr=subprocess.STDOUT, check=True)
    manifest = plistlib.loads((contents/"_CodeSignature/CodeResources").read_bytes())["files2"]
    pages = 0
    cpu = 0x0100000c if rid.endswith("arm64") else 0x01000007
    for f in binary.iterdir():
        architectures = set()
        for arch, data in macho_architectures(f.read_bytes()):
            n, ids = check_macho(data, contents if f.name == "DaFeiYu" else None)
            pages += n
            architectures.add(arch)
            if f.suffix == ".dylib":
                requirement = manifest["MacOS/"+f.name]["requirement"]
                check(any(cd.hex() in requirement for cd in ids), f"native seal for {f.name}")
        check(cpu in architectures, "wrong CPU for "+str(f))
    for f in resource.rglob("*"):
        if f.is_file():
            key = f.relative_to(contents).as_posix()
            check(manifest[key]["hash2"] == hashlib.sha256(f.read_bytes()).digest(), "resources "+key)
    print(rid, "signed pages", pages, "resources", len(manifest), flush=True)


def executable(f):
    return f.name in ("DaFeiYu", "createdump", "DaFeiYu.exe") or f.suffix in (".dylib", ".so")


def zip_bundle(folder, dest):
    with zipfile.ZipFile(dest, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for f in sorted(folder.rglob("*")):
            if not f.is_file():
                continue
            entry = zipfile.ZipInfo.from_file(f, f.relative_to(folder).as_posix())
            entry.create_system = 3
            entry.external_attr = (stat.S_IFREG | (0o755 if executable(f) else 0o644)) << 16
            entry.compress_type = zipfile.ZIP_DEFLATED
            with archive.open(entry, "w") as out, f.open("rb") as src:
                shutil.copyfileobj(src, out, 1024*1024)
    with zipfile.ZipFile(dest) as z:
        check(z.testzip() is None, "zip integrity")
        main = "DaFeiYu.exe" if (folder/"DaFeiYu.exe").exists() else "DaFeiYu.app/Contents/MacOS/DaFeiYu"
        check(z.getinfo(main).external_attr >> 16 & 0o111, "executable bit")


def linux(folder, rid, dest):
    root = folder/"DaFeiYu"
    shutil.copytree(args.build/"publish"/rid, root/"lib")
    licenses(root/"Licenses", rid)
    integrations(root/"Integrations")
    shutil.copyfile(ROOT/"desktop/使用说明.txt", root/"使用说明.txt")
    (root/"DaFeiYu").write_bytes(b'#!/bin/sh\nset -eu\nhere=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)\nexec "$here/lib/DaFeiYu" "$@"\n')
    with tarfile.open(dest,"w:gz",compresslevel=6) as t:
        for f in sorted(root.rglob("*")):
            if not f.is_file():
                continue
            info=tarfile.TarInfo(f.relative_to(folder).as_posix())
            info.mode=0o755 if executable(f) else 0o644
            info.size=f.stat().st_size
            with f.open("rb") as src:
                t.addfile(info,src)
    with tarfile.open(dest) as archive:
        for file in archive:
            check(hashlib.sha256(archive.extractfile(file).read()).digest() ==
                  hashlib.sha256((folder/file.name).read_bytes()).digest(), file.name)
        for main in ["DaFeiYu/DaFeiYu", "DaFeiYu/lib/DaFeiYu"]:
            check(archive.getmember(main).mode & 0o111, main)
        header = archive.extractfile("DaFeiYu/lib/DaFeiYu").read(20)
        check(header[:4] == b"\x7fELF" and int.from_bytes(header[18:20],"little") ==
              (183 if rid.endswith("arm64") else 62), "ELF architecture")


def package(rid):
    name = "DaFeiYu-"+rid+(".tar.gz" if rid.startswith("linux") else ".zip")
    final = args.out/name
    with tempfile.TemporaryDirectory(prefix="DaFeiYu-",dir=args.build) as stage:
        folder=Path(stage)
        if rid.startswith("linux"):
            linux(folder,rid,final)
        else:
            integrations(folder/"Integrations")
            shutil.copyfile(ROOT/"desktop/使用说明.txt",folder/"使用说明.txt")
            if rid.startswith("osx"):
                mac(folder,rid)
            else:
                shutil.copyfile(args.windows,folder/"DaFeiYu.exe")
                licenses(folder/"Licenses",rid)
            zip_bundle(folder,final)
    print(name, final.stat().st_size, flush=True)


for rid in args.rid or RIDS:
    package(rid)
archives = sorted(f for f in args.out.glob("DaFeiYu-*") if f.name.endswith((".zip",".tar.gz")))
(args.out/"SHA256SUMS.txt").write_text("".join(hashlib.sha256(f.read_bytes()).hexdigest()+"  "+f.name+"\n"
                                             for f in archives), encoding="ascii")
