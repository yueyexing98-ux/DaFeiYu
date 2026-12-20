"""Compare the shipped Excel price guide against the live constants. Python 3.10+."""
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile
import argparse
import json
import math
import re

root = Path(__file__).resolve().parents[1]
source = "\n".join((root / "src" / (name + ".cs")).read_text("utf-8-sig")
                   for name in ("Fishery", "Fleet", "Usage"))


def array(name):
    return json.loads("[" + re.search(r"\b" + name + r"\s*=\s*\{([^}]+)\}", source)[1] + "]")


def number(name):
    return int(re.search(r"\b" + name + r"\s*=\s*(\d+)", source)[1])


def same(found, expected, label):
    if isinstance(expected, str):
        ok = found == expected
    else:
        ok = math.isclose(float(found), expected, rel_tol=1e-8, abs_tol=1e-8)
    if not ok:
        raise ValueError(f"{label}: {found} != {expected}")


def read_tables():
    with ZipFile(root / "design/balance/大肥鱼钓鱼数值表.xlsx") as z:
        shared = ["".join(x.itertext()) for x in ET.fromstring(z.read("xl/sharedStrings.xml"))]
        for i in range(1, 5):
            values = {}
            xml = ET.fromstring(z.read(f"xl/worksheets/sheet{i}.xml"))
            for cell in xml.findall(".//{*}c"):
                if cell.get("t") == "e":
                    raise ValueError(f"Excel error in sheet {i}, {cell.get('r')}")
                v = cell.findtext("{*}v")
                if v:
                    values[cell.get("r")] = shared[int(v)] if cell.get("t") == "s" else v
            yield values


def check_row(table, start, row, expected):
    for n, expected_value in enumerate(expected):
        key = chr(ord(start) + n) + str(row)
        same(table[key], expected_value, key)


income, guide, odds, routes = read_tables()
meal, limit = number("PerMeal"), number("PremiumLimit")
minutes = meal * int(re.search(r"Period=TimeSpan.TicksPerMinute\*(\d+)", source)[1])
check_row(income, "B", 8, [number("Capacity"), minutes, meal, number("BowlLimit"), "99+", limit])
ranks = array("RankNames")
fish = re.findall(r'Tuple.Create\("([^"]+)",(\d),(\d+)\)', source)
same(len(fish), 68, "species count")
prices = [[] for _ in ranks]
seen = set()
for row in range(2, len(fish) + 2):
    index = int(guide[f"D{row}"]) - 1
    name, rank, price = fish[index]
    check_row(guide, "A", row, [name, ranks[int(rank)], int(price)])
    prices[int(rank)].append(int(price))
    seen.add(index)
if seen != set(range(len(fish))):
    raise ValueError("Invalid or duplicate species ID")
means = [sum(p) / len(p) for p in prices]
rods, costs = array("Rods"), array("RodCost")
rod_values = []
hours = 0
for i, rod in enumerate(rods):
    u, r, e, l = (array(name)[i] / 100 for name in ("FlexUncommon", "FlexRare", "Epic", "Legendary"))
    legendary = l / (1 - (1 - l) ** limit)
    epic = e * (1 - legendary) / (1 - l)
    regular = meal - 1
    counts = [regular * (1 - u - r), regular * u, regular * r + 1 - epic - legendary, epic, legendary]
    check_row(odds, "B", 36 + i, [rod] + [v / meal for v in counts] + [1])
    value = sum(n * price for n, price in zip(counts, means, strict=True))
    rod_values.append({"name": rod, "cost": costs[i], "meanCoins": round(value, 8)})
    check_row(income, "B", 14 + i, [rod, costs[i]])
    check_row(income, "E", 14 + i, [value, value / meal, value * 60 / minutes])
    if i + 1 < len(rods):
        hours += (costs[i + 1] - costs[i]) * minutes / (60 * value)
same(routes["G12"], hours, "main rod path")
auto = re.search(r"AutoWeights=\{([^;]+);", source)[1]
weights = re.findall(r"new\[\]\{([^}]+)\}", auto)
auto_values = []
for i, (rate, period) in enumerate(zip(weights, array("AutoMinutes"), strict=True)):
    value = sum(int(w) * price for w, price in zip(rate.split(","), means, strict=True)) / 1000
    auto_values.append(round(value * minutes / period, 8))
    check_row(income, "B", 26 + i, [i + 1, array("AutoUpgradePrice")[i-1] if i else "初始等级",
                                    period, 30 / period, value * 30 / period, value * 60 / period])
hulls, purchases = array("HullPrice"), [0] + array("AutoRodPrice")
for i, price in enumerate(hulls):
    check_row(income, "C", 36 + i, [price, price - (hulls[i-1] if i else 0), i, purchases[i], sum(purchases[:i+1])])
print("PASS workbook: 68 species, rice, 6 main rods, odds, 5 auto levels, 4 ships and upgrade path.")

# Ship only verified numbers, without a copy of the workbook or game logic.
cli = argparse.ArgumentParser(description=__doc__)
cli.add_argument("--sync-plugin", action="store_true", help="write the verified directory skill data")
target = root / "plugins/dafeiyu/skills/dafeiyu/scripts/rules.json"
rules = {
    "tokensPerBowl": number("Capacity"), "bowlLimit": number("BowlLimit"),
    "minutes": minutes, "bites": meal, "saveVersion": number("VersionNow"),
    "rods": rod_values, "autoMeanCoins": auto_values, "hullPrices": hulls,
    "fish": {name: int(price) for name, _, price in fish},
}
if cli.parse_args().sync_plugin:
    target.write_text(json.dumps(rules, ensure_ascii=False, indent=2) + "\n", "utf-8", newline="\n")
if json.loads(target.read_text("utf-8")) != rules:
    raise ValueError("Outdated skill data. Run python tests/check-balance.py --sync-plugin")
print("PASS skill data matches the desktop rules.")
