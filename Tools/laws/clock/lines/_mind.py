"""Shared by the five loaders of the kinds of mind: incomes, business, names, machines, prices. The rules are those of order R21, part 2.

Whether a line stands still, was filled in by its source or repeats another line can only be seen in the numbers as the source prints them (`printed`), not
after they were divided by people or births: a count that stands still, divided by a growing people, looks like a smooth fall.
"""
import collections
import json
import math
import pathlib
import random
import re
import xml.etree.ElementTree as ET
import zipfile

import requests

CACHE = pathlib.Path.home() / ".cache" / "why2-laws"
MOST, THOUSANDS, SEED, READ = 800, 2000, 2712, "2026-12-27"
NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"


def raw(group, name, url):
    """The file as it came, fetched once into ~/.cache/why2-laws/raw/lines-<group>/."""
    path = CACHE / "raw" / f"lines-{group}" / name
    if not path.exists() or path.stat().st_size < 1000:
        path.parent.mkdir(parents=True, exist_ok=True)
        r = requests.get(url, timeout=600)
        r.raise_for_status()
        path.write_bytes(r.content)
    return path


def sheet(path, name):
    """The rows of one sheet of an xlsx file, each as {column letters: text}."""
    with zipfile.ZipFile(path) as z:
        strings = ["".join(t.text or "" for t in si.iter(NS + "t")) for si in ET.fromstring(z.read("xl/sharedStrings.xml"))]
        targets = {r.get("Id"): r.get("Target") for r in ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))}
        for s in ET.fromstring(z.read("xl/workbook.xml")).iter(NS + "sheet"):
            if s.get("name") == name:
                target = targets[s.get("{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id")].lstrip("/").removeprefix("xl/")
                break
        else:
            raise KeyError(name)
        for row in ET.fromstring(z.read("xl/" + target)).iter(NS + "row"):
            out = {}
            for c in row.iter(NS + "c"):
                v = c.find(NS + "v")
                if v is not None:
                    out[re.match("[A-Z]+", c.get("r")).group()] = strings[int(v.text)] if c.get("t") == "s" else v.text
            yield out


def longest(values, gaps):
    """The longest stretch of {step: value}. With gaps: at most two missing steps in a row and at most a twentieth in all."""
    ts = sorted(values)
    best = (0, 0, 0)                                    # length, first, last
    for i, a in enumerate(ts):
        missing, prev = 0, a
        for b in ts[i:]:
            hole = b - prev - 1 if b != a else 0
            if hole > (2 if gaps else 0):
                break
            missing += hole
            prev = b
            if missing * 20 <= b - a + 1 and b - a + 1 > best[0]:
                best = (b - a + 1, a, b)
    return best


def filled_in(x):
    """How many steps lie in runs of three or more equal steps, equal in amount or in rate as far as the printed digits can tell. Nobody counts like that:
    somebody drew a line between two counts, and such a line already knows where it will end. x: numbers as printed, None where there is none."""
    half = [None if v is None else 0.5 * 10.0 ** -len(f"{v:.9f}".rstrip("0").split(".")[1]) for v in x]      # half a unit of the last printed digit
    hit = set()
    for rate in (False, True):
        steps = []                                      # (size, how far rounding may have moved it)
        for a, b, u, w in zip(x, x[1:], half, half[1:]):
            if a is None or b is None or a == b or rate and min(a, b) <= 0:
                steps.append(None)
            else:
                steps.append((math.log(b / a), u / a + w / b) if rate else (b - a, u + w))
        i = 0
        while i < len(steps):
            j = i
            while j + 1 < len(steps) and steps[i] and steps[j + 1]:
                (p, u), (q, w) = steps[i], steps[j + 1]
                if not (abs(p - q) <= 1e-9 * abs(p) and not rate or abs(p) > 20 * u and abs(p - q) <= u + w):
                    break
                j += 1
            if j - i >= 2:
                hit.update(range(i, j + 1))
            i = j + 1
    return len(hit)


def line(values, least, printed, rest):
    """([[t, x], ...], filled steps, printed numbers), or None and why it fell out. `rest` holds known values that only fail a mark of the plan."""
    if not values:
        return None, "empty"
    n, a, b = longest(values, False)
    if n < least:
        n, a, b = longest(values, True)
    if n < least:
        return None, f"shorter than {least}"
    out, filled, prev = [], 0, a
    for t in range(a, b + 1):
        if t in values:
            prev = t
        elif t not in rest:                             # nobody knows it: the straight line between the neighbours
            after = min(u for u in values if u > t)
            out.append([t, values[prev] + (values[after] - values[prev]) * (t - prev) / (after - prev)])
            filled += 1
            continue
        out.append([t, values[t] if t in values else rest[t]])
    p = [printed.get(t) for t in range(a, b + 1)]
    if sum(x == y for x, y in zip(p, p[1:]) if x is not None) * 3 > b - a:
        return None, "the same number for more than a third of the steps"
    if filled_in(p) * 3 > b - a:
        return None, "filled in by the source for more than a third of the steps (runs of three or more equal steps, in amount or in rate)"
    return (out, filled, p), None


def copies(lines, dated):
    """The names of those that repeat an earlier line, number for number and in the same order, in more than a third of the steps of the shorter one.
    lines: {name: (first step, numbers)}. Lines without a date may repeat each other shifted."""
    seen, out = {}, set()
    for name in sorted(lines):
        first, x = lines[name]
        steps = [(t, (p, q)) for t, (p, q) in enumerate(zip(x, x[1:]), first) if None not in (p, q) and p != q]
        twins = collections.Counter((other, t - u) for t, s in steps for other, u in seen.get(s, ()) if not dated or t == u)
        if any(n * 3 > min(len(x), len(lines[other][1])) - 1 for (other, _), n in twins.items()):
            out.add(name)
        else:
            for t, s in steps:
                seen.setdefault(s, []).append((name, t))
    return out


def write(group, candidates, least, source, url, licence, drawn, out_before=None, printed=None, rest=None, dated=True):
    """candidates: {name: {step: value}}; printed: the same before any division; rest: known values that fail a mark of the plan; out_before: {why: how many}
    already left out; dated: the steps are years, not places in a series. Draws if there are thousands, writes, says what fell out."""
    good, fell = {}, dict(out_before or {})
    for name, values in candidates.items():
        got, why = line(values, least, (printed or candidates)[name], (rest or {}).get(name, {}))
        if got is None:
            fell[why] = fell.get(why, 0) + 1
        else:
            good[name] = got
    twice = copies({k: (v[0][0][0], v[2]) for k, v in good.items()}, dated)
    if twice:
        fell["repeat another line number for number in more than a third of the steps"] = len(twice)
    ids = sorted(set(good) - twice)
    fit = len(ids)
    if fit >= THOUSANDS:
        ids = sorted(random.Random(SEED).sample(ids, MOST))
    series = {i: [[t, float(f"{x:.7g}")] for t, x in good[i][0]] for i in ids}
    under = f"; lines with known years under the mark inside, real numbers kept: {sum(any(t not in candidates[i] for t, _ in good[i][0]) for i in ids)}"
    said = "; ".join(f"{v} {k}" for k, v in sorted(fell.items())) or "none"
    drawn = f"{drawn} Fit: {fit}, taken: {len(ids)}" + (f" (random.Random({SEED}))" if fit > len(ids) else "") + \
        f"; lines with filled steps: {sum(good[i][1] > 0 for i in ids)}{under if rest else ''}; left out: {said}."
    path = CACHE / "lines" / f"{group}.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(dict(group=group, kind="amount", source=source, url=url, licence=licence, read=READ, drawn=drawn, series=series),
                               ensure_ascii=False), encoding="utf-8")
    lengths = sorted(len(v) for v in series.values())
    print(f"{group}: {len(series)} lines, median length {lengths[len(lengths) // 2]}, from {lengths[0]} to {lengths[-1]}")
    print(drawn)
