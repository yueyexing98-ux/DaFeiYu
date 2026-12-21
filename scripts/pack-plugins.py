"""Assemble the review kit and the user download. Never publish or modify Git."""
import argparse
import base64
import gzip
import hashlib
import html
import io
import json
from pathlib import Path
import re
import stat
import struct
import subprocess
import tarfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
FOLDER = "plugins/dafeiyu"
HOME = ROOT / FOLDER
COMMON = ("LICENSE", "README.md", "assets/rice.png", "skills/dafeiyu/SKILL.md",
          "skills/dafeiyu/scripts/harbor.mjs", "skills/dafeiyu/scripts/rules.json")
CODEX = COMMON + ("plugin.json", "skills/dafeiyu/agents/openai.yaml")
CLAUDE = COMMON + (".claude-plugin/plugin.json",)
DSH = COMMON + ("package.json", "index.js", "cordis.patch.yml", "locale/en.json", "locale/zh.json",
                "dsh/runtime.mjs", "dsh/desktop.mjs", "dsh/release.json", "dsh/README.md")
FILES = sorted(set(CODEX + CLAUDE + DSH))
PROJECT = "https://github.com/yueyexing98-ux/DaFeiYu"


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(path):
    require(path.is_file() and path.resolve() == path, f"Expected regular source file {path.name}")
    data = path.read_bytes()
    if path.suffix != ".png":
        data = data.decode("utf-8").replace("\r\n", "\n").encode("utf-8")
    return data


def git(*args):
    return subprocess.check_output(["git", "-C", str(ROOT), *args])


def revision(ref):
    commit = git("rev-parse", "--verify", "--end-of-options", ref + "^{commit}").decode().strip()
    require(re.fullmatch("[a-f0-9]{40}", commit), "DSH requires a full Git SHA")
    # The index is only useful if the specified commit actually ships this plugin.
    tree = git("ls-tree", "--full-tree", "-r", "-z", commit, "--", FOLDER).split(b"\0")
    expected = {f"{FOLDER}/{name}" for name in FILES}
    for item in filter(None, tree):
        attrs, path = item.decode().split("\t")
        require(attrs.startswith("100644 blob ") and path in expected, "Unreviewed plugin entry " + path)
        require(git("show", commit + ":" + path) == read(ROOT / path), "Commit differs from " + path)
        expected.remove(path)
    require(not expected, "Commit is missing " + ", ".join(sorted(expected)))
    return commit, int(git("show", "-s", "--format=%ct", commit))


def archive(files):
    out = io.BytesIO()
    with zipfile.ZipFile(out, "w") as z:
        for name, body in sorted(files.items()):
            info = zipfile.ZipInfo(name)
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | 0o644) << 16
            z.writestr(info, body, compress_type=zipfile.ZIP_DEFLATED, compresslevel=7)
    with zipfile.ZipFile(out) as z:
        require(z.testzip() is None and sorted(files) == sorted(z.namelist()), "ZIP verification")
        require(all(z.read(name) == body for name, body in files.items()), "ZIP content mismatch")
    return out.getvalue()


def player_package(files, dsh_package, version, folder):
    """Include both marketplace roots so the extracted folder works without Git."""
    package = {f"{FOLDER}/{name}": files[name] for name in FILES}
    for path in (".agents/plugins/marketplace.json", ".claude-plugin/marketplace.json"):
        body = read(ROOT / path)
        market = json.loads(body)
        source = market["plugins"][0]["source"]
        location = source["path"] if isinstance(source, dict) else source
        require(market["name"] == "shy-plugins" and location == "./" + FOLDER, "Marketplace path")
        package[path] = body
    package["README.md"] = read(ROOT / "docs/PLUGINS.md")
    package["LICENSE"] = files["LICENSE"]
    package[f"dsh-plugin-dafeiyu-{version}.tgz"] = dsh_package
    dest = folder / f"DaFeiYu-plugins-{version}.zip"
    checksum = dest.with_suffix(".sha256")
    require(dest.resolve() == dest and checksum.resolve() == checksum, "Unexpected plugin output link")
    blob = archive(package)
    dest.write_bytes(blob)
    checksum.write_text(hashlib.sha256(blob).hexdigest() + "  " + dest.name + "\n", "ascii")
    print(f"PASS {len(package)} files for players. {dest.name} ({len(blob)} bytes)")


def tarball(files, desktop_dir):
    entries = {name: files[name] for name in DSH}
    entries["README.md"] = files["dsh/README.md"]
    # Only offline DSH distributions embed an archive. Never add executables
    # to the source tree or the directory uploads for other clients.
    if desktop_dir:
        release = json.loads(files["dsh/release.json"])
        spec = release["targets"]["win-x64"]
        require(spec["file"] == "DaFeiYu-win-x64.zip", "Desktop filename")
        path = desktop_dir / spec["file"]
        require(path.is_file() and not path.is_symlink(), "Missing Windows release")
        payload = path.read_bytes()
        require(len(payload) == spec["size"] and hashlib.sha256(payload).hexdigest() == spec["sha256"],
                "Wrong Windows build for DSH")
        entries["dsh/" + path.name] = payload
    out = io.BytesIO()
    with gzip.GzipFile(fileobj=out, mode="wb", mtime=0) as gz:
        with tarfile.open(fileobj=gz, mode="w", format=tarfile.USTAR_FORMAT) as tar:
            for name in sorted(entries):
                info = tarfile.TarInfo("package/" + name)
                info.size = len(entries[name])
                tar.addfile(info, io.BytesIO(entries[name]))
    out.seek(0)
    with tarfile.open(fileobj=out, mode="r:gz") as tar:
        require(sorted(tar.getnames()) == ["package/" + f for f in sorted(entries)], "TGZ inventory")
        for name in entries:
            require(tar.extractfile("package/" + name).read() == entries[name], "TGZ content")
    return out.getvalue()


def index(files, commit, timestamp, use_npm=False):
    pkg = json.loads(files["package.json"])
    locale = {k: json.loads(files[f"locale/{k}.json"])["meta"] for k in ("en", "zh")}
    entry = {"name": pkg["name"], "author": pkg["author"]["name"], "homepage": pkg["homepage"],
             "repository": {"url": PROJECT, "directory": FOLDER},
             "icon": "data:image/png;base64," + base64.b64encode(files["assets/rice.png"]).decode(),
             "metadata": {"keywords": pkg["keywords"]},
             "versions": [{"version": pkg["version"], "publishTimestamp": timestamp,
                           "engines": pkg["engines"],
                           "source": {"type": "git", "url": PROJECT, "commit": commit, "path": FOLDER}}]}
    for field in ("title", "description"):
        entry[field] = {key: value[field] for key, value in locale.items()}
    if use_npm:
        entry["versions"][0]["source"] = {"type": "npm", "registry": "https://registry.npmjs.org/"}
    obj = {"format": 1, "title": {"en": "DaFeiYu by Shy", "zh": "星月夜Shy · 大肥鱼干饭记"},
           "plugins": [entry]}
    return (json.dumps(obj, ensure_ascii=False, indent=2) + "\n").encode()


def validate(files):
    a, b, c = [json.loads(files[key]) for key in ("plugin.json", ".claude-plugin/plugin.json", "package.json")]
    require(a["version"] == b["version"] and all(re.fullmatch(r"\d+\.\d+\.\d+", manifest["version"])
                                                  for manifest in (a, b, c)), "Version mismatch")
    require(a["name"] == b["name"] == "dafeiyu" and c["name"] == "dsh-plugin-dafeiyu", "Plugin names")
    require(files["LICENSE"] == read(ROOT / "LICENSE"), "Plugin license differs from project")
    require(all(v["homepage"] == PROJECT for v in (a, b, c)), "Wrong project URL")
    image = files["assets/rice.png"]
    w, h = struct.unpack(">II", image[16:24])
    require(image.startswith(b"\x89PNG\r\n\x1a\n") and 48 <= w == h <= 4096 and len(image) < 32768, "Icon")
    ext = a["extensions"]["com.openai"]
    ui = ext["interface"]
    require(ext["requires_local_executor"] is True and ext["onboardingSkill"][2:] in CODEX, "Desktop setup")
    require(ui["logo"] == ui["composerIcon"] == b["icon"] == c["icon"] == "./assets/rice.png", "Icons")
    for key, limit in (("displayName", 30), ("shortDescription", 30), ("developerName", 80), ("longDescription", 4000)):
        require(0 < len(ui[key]) <= limit, "OpenAI " + key)
    translation = ext["publication"]["translations"]["zh-CN"]
    require(len(translation["subtitle"]) <= 30 and len(translation["description"]) <= 4000, "Translation")
    require(0 < len(ui["defaultPrompt"]) <= 3 and all(len(p) <= 128 for p in ui["defaultPrompt"]), "Prompts")
    require(ui["privacyPolicyURL"] == b["privacyPolicyUrl"] and ui["termsOfServiceURL"] == b["termsOfServiceUrl"], "Legal links")
    require(len(re.findall(rb"[a-zA-Z]{2,}", files["README.md"])) >= 40, "Claude README length")
    require(not any(k in c for k in ("dependencies", "scripts")) and c["dsh"]["bundle"]["patch"] == "./cordis.patch.yml", "DSH bundle")
    require(all(len(data) < 256 * 1024 for data in files.values()), "Large plugin entry")
    return a["version"], c["version"]


def render_guides(data, page):
    """Keep Markdown originals and provide readable offline pages if available."""
    try:
        from markdown_it import MarkdownIt
    except ImportError:
        print("Optional markdown-it-py missing. Keeping plain Markdown guides.")
        return page
    md = MarkdownIt("commonmark", {"html": False}).enable("table")
    css = page.split("<style>", 1)[1].split("</style>", 1)[0]
    css += """
main{max-width:940px}h1{margin:26px 0 16px}h2{margin-top:24px}
p{margin:10px 0}ol{font-size:inherit}blockquote{border-left:4px solid #75a39b;
padding:8px 18px;margin:14px 0;background:#fffcf4;border-radius:0 12px 12px 0}
table{width:100%;border-collapse:collapse;background:#fffdfa;font-size:14px}
th,td{border:1px solid var(--border);text-align:left;padding:10px;vertical-align:top}
th{background:#d7e7e6}main{overflow-wrap:anywhere}pre{white-space:pre-wrap;
background:#263956;color:white;padding:16px;border-radius:12px}
code{font:14px/1.6 Consolas,monospace;word-break:break-word}
@media(max-width:650px){th,td{padding:6px}table{font-size:13px}}
"""
    guides = {name: body for name, body in data.items() if name.endswith(".md")}
    for name, body in guides.items():
        source = body.decode()
        title = html.escape(source.splitlines()[0].strip("# "))
        base = "../" * name.count("/")
        content = re.sub(r'href="((?:\.\./)*[A-Z]+)\.md"', r'href="\1.html"', md.render(source))
        doc = f"""<!doctype html><html lang="zh-CN"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta name="referrer" content="no-referrer"><title>{title}</title>
<link rel="icon" href="{base}assets/rice.png"><style>{css}</style></head>
<body><main><a href="{base}index.html">← 送审资料</a>{content}
<footer><a href="{base}index.html">返回总览</a>
<a href="{Path(name).name}" download>保存 Markdown 原文</a></footer></main></body></html>"""
        dest = name[:-3] + ".html"
        data[dest] = doc.encode()
        page = page.replace('href="' + name + '"', 'href="' + dest + '"')
    return page


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--commit", help="Local commit to verify and use as the DSH index target")
    parser.add_argument("--published-at", type=int, help="Unix seconds, defaults to Git commit time")
    parser.add_argument("--out", type=Path, default=ROOT / "dist")
    parser.add_argument("--desktop-dir", type=Path, help="Embed the verified Windows ZIP in the DSH package")
    parser.add_argument("--npm-index", action="store_true", help="List the published npm version in the DSH index")
    args = parser.parse_args()
    require(args.published_at is None or (args.commit and args.published_at > 0), "Invalid publication time")
    require(not args.npm_index or (args.commit and args.desktop_dir), "The npm index needs a release commit and desktop bundle")
    files = {name: read(HOME / name) for name in FILES}
    skill_version, v = validate(files)
    package = f"DaFeiYu-{v}-submission"
    out = args.out.resolve() / package
    data = {f"Codex/DaFeiYu-Codex-{skill_version}.zip": archive({p: files[p] for p in CODEX}),
            f"Claude-Code/DaFeiYu-Claude-Code-{skill_version}.zip": archive({p: files[p] for p in CLAUDE}),
            f"DSH/dsh-plugin-dafeiyu-{v}.tgz": tarball(files, args.desktop_dir),
            "assets/rice.png": files["assets/rice.png"], "LICENSE": files["LICENSE"]}
    for name in ("docs/startup.png", "docs/modes.png", "docs/PRIVACY.md", "docs/listing/README.md",
                 "docs/listing/CODEX.md", "docs/listing/CLAUDE.md", "docs/listing/DSH.md", "docs/listing/REVIEW.md"):
        data[name] = read(ROOT / name)
    page = render_guides(data, read(ROOT / "scripts/listing-kit.html").decode())
    target = "未指定提交，未生成索引"
    if args.commit:
        commit, timestamp = revision(args.commit)
        data["DSH/index.json"] = index(files, commit, args.published_at or timestamp, args.npm_index)
        target = ("npm 上的 dsh-plugin-dafeiyu@" + v) if args.npm_index else "索引引用 " + commit
    data["index.html"] = page.replace("@@VERSION@@", v).replace("@@SKILL_VERSION@@", skill_version).replace("@@REVISION@@", target).encode()
    data["SHA256SUMS.txt"] = "".join(
        hashlib.sha256(body).hexdigest() + "  " + name + "\n" for name, body in sorted(data.items())).encode()
    if out.exists():
        existing = {p.relative_to(out).as_posix() for p in out.rglob("*") if p.is_file() or p.is_symlink()}
        require(not existing.difference(data), "Output contains other files or a stale index, use a fresh --out")
    for name, body in data.items():
        target = out / name
        require(target.resolve() == target and not target.is_symlink(), "Unexpected link in output")
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(body)
    zip_path = out.with_suffix(out.suffix + ".zip")
    require(zip_path.resolve() == zip_path, "Unexpected output link")
    blob = archive(data)
    zip_path.write_bytes(blob)
    zip_path.with_suffix(".sha256").write_text(hashlib.sha256(blob).hexdigest() + "  " + zip_path.name + "\n", "ascii")
    print(f"PASS {len(data)} kit files. {zip_path.name} ({len(blob)} bytes)")
    print("DSH index verified against local source" if args.commit else "DSH index omitted without --commit")
    player_package(files, data[f"DSH/dsh-plugin-dafeiyu-{v}.tgz"], v, out.parent)


if __name__ == "__main__":
    main()
