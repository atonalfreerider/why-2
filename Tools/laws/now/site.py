"""The numbers behind the page Docs/theory/six-months/index.html, taken from what the app shows: the locked forecast and the graded ideas.

    python3 Tools/laws/now/site.py            writes Docs/theory/six-months/data.js
    python3 Tools/laws/now/site.py --check    says whether it is up to date
"""
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[3]
DATA, OUT = ROOT / "Assets/Resources/Data", ROOT / "Docs/theory/six-months/data.js"


def main():
    read = lambda name: json.loads((DATA / name).read_text(encoding="utf-8"))
    months, wins = read("frontier/months.json"), read("laws/wins.json")
    text = "// Written by Tools/laws/now/site.py from the files the app reads. Not to be changed by hand.\n"
    for name, value in (("MONTHS", months), ("GRADES", wins["grades"]), ("IDEAS", wins["ideas"]), ("VOICES", wins["forecasters"])):
        rows = json.dumps(value, ensure_ascii=False, separators=(",", ":")).replace("</", "<\\/")
        text += f"const {name} = {rows};\n"
    if "--check" in sys.argv:
        ok = OUT.exists() and OUT.read_text(encoding="utf-8") == text
        print("the page of the six months is", "up to date" if ok else "not what would be written: python3 Tools/laws/now/site.py")
        sys.exit(0 if ok else 1)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(text, encoding="utf-8")
    print(f"{len(months['lines'])} lines, {len(months['asks'])} questions, {len(wins['ideas'])} ideas, {len(wins['forecasters'])} forecasters, {len(text) // 1000} thousand characters")


if __name__ == "__main__":
    main()
