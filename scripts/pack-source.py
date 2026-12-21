"""Create a reproducible, source-only ZIP. Python 3.10+, no Git setup needed."""
from hashlib import sha256
from pathlib import Path
import argparse
import os
import re
import stat
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parents[1]
# Do not glob the working tree. Include only source, public docs and known assets.
INCLUDE = (
    ".gitignore", ".gitattributes", "README.md", "LICENSE", "THIRD_PARTY_NOTICES.md",
    ".agents/plugins/marketplace.json", ".claude-plugin/marketplace.json",
    "plugins/dafeiyu/plugin.json", "plugins/dafeiyu/.claude-plugin/plugin.json",
    "plugins/dafeiyu/README.md", "plugins/dafeiyu/LICENSE", "plugins/dafeiyu/assets/rice.png",
    "plugins/dafeiyu/skills/dafeiyu/SKILL.md", "plugins/dafeiyu/skills/dafeiyu/agents/openai.yaml",
    "plugins/dafeiyu/skills/dafeiyu/scripts/harbor.mjs", "plugins/dafeiyu/skills/dafeiyu/scripts/rules.json",
    "plugins/dafeiyu/package.json", "plugins/dafeiyu/cordis.patch.yml", "plugins/dafeiyu/index.js",
    "plugins/dafeiyu/locale/en.json", "plugins/dafeiyu/locale/zh.json",
    "plugins/dafeiyu/dsh/desktop.mjs", "plugins/dafeiyu/dsh/runtime.mjs",
    "plugins/dafeiyu/dsh/release.json", "plugins/dafeiyu/dsh/README.md", "tests/dsh-desktop.test.mjs",
    "distribution/dsh/index.json", "docs/listing/*.md", "scripts/listing-kit.html", "tests/plugin.test.mjs",
    "docs/*.md", "docs/modes.png", "docs/startup.png", "design/balance/README.md", "design/balance/大肥鱼钓鱼数值表.xlsx",
    "src/*.cs", "src/pulse.ico", "src/whale/LICENSE", "src/whale/ASSET_LICENSE.md",
    "src/agent-libs/*.txt", "src/agent-libs/MeterPackages.csproj", "src/agent-libs/packages.lock.json",
    "src/audio/CREDITS.md", "src/audio/NVorbis-LICENSE.txt", "src/audio/harbor.ogg",
    "src/audio/foley/*.wav", "src/fish/*.md", "src/fish/shoal/sheet-*.png",
    "src/ui/cel/*.png", "src/home/ports/*.png",
    "desktop/*.cs", "desktop/DaFeiYu.csproj", "desktop/packages.lock.json",
    "desktop/HarborRound.ttf", "desktop/OFL-License.txt", "desktop/使用说明.txt",
    "integrations/README.md", "integrations/dafeiyu.py", "integrations/dafeiyu.mjs",
    "scripts/*.ps1", "scripts/*.py", "scripts/*.mjs",
    "tests/*.cs", "tests/*.py", "tests/*.ps1", "tests/ports/*.cs", "tests/ports/*.ps1",
    "tests/celui/*.cs", "tests/celui/*.ps1",
    "reviews/08-perspective/*/geometry.json", "reviews/08-perspective/*/*.md",
    "reviews/08-perspective/*.py", "reviews/08-perspective/*/*.py",
    "reviews/10-celui/*.py", "reviews/10-celui/*.ps1", "reviews/10-celui/ART.md",
    "reviews/11-seascape/*.py", "reviews/11-seascape/*.ps1", "reviews/11-seascape/ART.md",
    "reviews/12-atlas/*.py", "reviews/12-atlas/*.ps1", "reviews/12-atlas/ART.md",
    "reviews/12-atlas/atlas.png", "reviews/12-atlas/whales.png", "reviews/16-return/return.mp4",
    "reviews/17-water/fish-prices.png", "reviews/17-water/water.mp4",
    "reviews/18-fleet/README.md", "reviews/18-fleet/routes.txt", "reviews/18-fleet/listening.m4a",
    "reviews/18-fleet/fleet-buy.png", "reviews/18-fleet/fleet-max.png",
    "reviews/18-fleet/fleet-paused.png", "reviews/18-fleet/shipyard.png",
)
PRIVATE = re.compile(rb"(?i)(?:[a-z]:[\\/]+(?:users|temp|documents and settings)[\\/]+|"
                     rb"/(?:Users|home)/[^/\s]+/(?:Desktop|Documents|\.codex)/|"
                     rb"codex-clipboard-[a-f0-9-]{36}|-----BEGIN (?:RSA |OPENSSH )?PRIVATE KEY-----)")


def sources():
    selected = {}
    for pattern in INCLUDE:
        paths = list(ROOT.glob(pattern))
        if not paths:
            raise ValueError("Missing source or asset: " + pattern)
        for path in paths:
            key = path.relative_to(ROOT).as_posix()
            if (not path.is_file() or path.is_symlink() or path.resolve() != path
                    or path.stat().st_size >= 100 * 1024 * 1024):
                raise ValueError("Unsafe or oversized file: " + key)
            selected[key] = path
    if len(set(k.casefold() for k in selected)) != len(selected):
        raise ValueError("File names differ only in case")
    return selected


def build(dest):
    items = sources()
    dest.parent.mkdir(parents=True, exist_ok=True)
    temp = dest.with_suffix(".zip.new")
    with ZipFile(temp, "w") as archive:
        for key, path in sorted(items.items()):
            data = path.read_bytes()
            if PRIVATE.search(data) or PRIVATE.search(data.replace(b"\x00", b"")):
                raise ValueError("Check personal path or private data in " + key)
            info = ZipInfo("DaFeiYu/" + key)
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | 0o644) << 16
            archive.writestr(info, data, compress_type=ZIP_DEFLATED, compresslevel=6)
    with ZipFile(temp) as archive:
        if archive.testzip() or len(archive.namelist()) != len(items):
            raise ValueError("Integrity check failed")
        for name, source in items.items():
            if archive.read("DaFeiYu/" + name) != source.read_bytes():
                raise ValueError("Source changed during packaging: " + name)
    os.replace(temp, dest)
    checksum = sha256(dest.read_bytes()).hexdigest()
    dest.with_suffix(".sha256").write_text(checksum + "  " + dest.name + "\n", "ascii")
    print(f"PASS {len(items)} files, {dest.stat().st_size} bytes, SHA-256 {checksum}")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--out", type=Path, default=ROOT / "dist")
    build(cli.parse_args().out / "DaFeiYu-source.zip")
