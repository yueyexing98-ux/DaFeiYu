"""Rebuild the OFL-licensed desktop fallback from ResourceHanRoundedCN-Medium.ttf."""
import argparse
from pathlib import Path
import re
from fontTools import subset
from fontTools.ttLib import TTFont

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("source", type=Path)
font = TTFont(parser.parse_args().source)
text = {chr(i) for i in range(32, 127)} | set("×＋−－—–…·～℃°•￥±％㎡²，。？！、：；《》「」“”（）【】")
# Dynamically detected applications can have Chinese names that do not
# appear in UI literals. Include the common GB2312 Chinese character set.
for a in range(0xb0, 0xf8):
    for b in range(0xa1, 0xff):
        text.update(bytes((a, b)).decode("gb2312", "ignore"))
for folder in ["src", "desktop"]:
    for file in (root / folder).glob("*.cs"):
        text.update(re.findall(r'[^\x00-\x7f\s]', file.read_text(encoding="utf-8-sig")))
missing = sorted(text - set(map(chr, font.getBestCmap())))
if missing:
    print("Unmapped glyphs", "".join(missing))
opts = subset.Options()
opts.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]
opts.drop_tables += ["DSIG", "GPOS", "GSUB", "vmtx", "vhea", "VORG"]
sub = subset.Subsetter(options=opts)
sub.populate(text=''.join(sorted(text)))
sub.subset(font)
names = {1: "Harbor Round Subset", 2: "Regular", 3: "HarborRoundSubset-0.990",
         4: "Harbor Round Subset", 6: "HarborRoundSubset"}
for rec in font["name"].names:
    if rec.nameID in names:
        rec.string = names[rec.nameID].encode(rec.getEncoding())
font.recalcTimestamp = False
font.save(root / "desktop" / "HarborRound.ttf")
print("UI glyphs", len(font.getBestCmap()))
