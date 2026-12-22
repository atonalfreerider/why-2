#!/usr/bin/env python3
"""Compares the stop rule of the app with that of the tools. "What if it stops?" is reckoned twice: by ChainShock.cs while the app runs, and by class Shock in
build_chain.py, which writes `loss` into chain.json. They must say the same. Run this after every change to either of them.

    python3 Tools/frontier/check_stop.py [--project DIR] [--limit 0.6]

It compiles the project's scripts with check_stop.cs into a small program, runs it over chain.json and compares every thing's worst month. Prints the largest
differences, in hundredths of everything all others make, and fails when one is larger than --limit.
"""
import argparse
import glob
import json
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
WORK = os.path.join(os.path.expanduser("~"), ".cache", "why2-look", "stop")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--project", default=ROOT)
    ap.add_argument("--limit", type=float, default=0.6, help="how far the two may be apart, in hundredths")
    args = ap.parse_args()
    project = os.path.abspath(args.project)
    data = os.path.join(project, "Assets", "Resources", "Data", "frontier")
    version = re.search(r"m_EditorVersion: (\S+)", open(os.path.join(project, "ProjectSettings", "ProjectVersion.txt")).read()).group(1)
    editor = os.path.join(os.path.expanduser("~"), "Unity", "Hub", "Editor", version, "Editor", "Data")
    os.makedirs(WORK, exist_ok=True)

    rsp, program, mirror = os.path.join(WORK, "check.rsp"), os.path.join(WORK, "check.exe"), os.path.join(os.path.dirname(WORK), "mirror")
    command = [sys.executable, os.path.join(ROOT, "Tools", "compile-check.py"), "--project", project, "--write-rsp", rsp]
    if os.path.isdir(os.path.join(mirror, "Library", "ScriptAssemblies")):
        command += ["--refs-from", mirror]
    subprocess.check_call(command)
    text = open(rsp, encoding="utf-8").read().replace("-target:library", "-target:exe -main:CheckStop")
    text = re.sub(r"^-out:.*$", f'-out:"{program}"', text, flags=re.M) + f'"{HERE}/check_stop.cs"\n'
    open(rsp, "w", encoding="utf-8").write(text)
    compiler = sorted(glob.glob(os.path.join(editor, "DotNetSdk", "sdk", "*", "Roslyn", "bincore", "csc.dll")))[-1]
    made = subprocess.run([os.path.join(editor, "DotNetSdk", "dotnet"), compiler, "@" + rsp], capture_output=True, text=True)
    if made.returncode:
        sys.exit("\n".join(l for l in made.stdout.splitlines() if "error" in l)[:3000])
    folders = sorted({os.path.dirname(r) for r in re.findall(r'^-r:"([^"]+)"', text, re.M)})
    run = subprocess.run([os.path.join(editor, "MonoBleedingEdge", "bin", "mono"), program, data], capture_output=True, text=True,
                         env={**os.environ, "MONO_PATH": os.pathsep.join(folders)})
    if run.returncode or not run.stdout:
        sys.exit(run.stdout[-1000:] + run.stderr[-2000:])

    app = {line.split()[0]: float(line.split()[1]) for line in run.stdout.splitlines()}
    tool = {n["id"]: 100 * n["loss"] for n in json.load(open(os.path.join(data, "chain.json"), encoding="utf-8"))["nodes"]
            if n.get("loss") is not None and n["kind"] not in ("state", "person", "class")}
    both = sorted(((abs(app[k] - tool[k]), k) for k in app if k in tool), reverse=True)
    for apart, k in both[:5]:
        print(f"  {k:<24} app {app[k]:6.2f}   tools {tool[k]:6.2f}   apart {apart:.2f}")
    missing = sorted(set(app) ^ set(tool))
    if missing:
        print("  only on one side:", ", ".join(missing[:12]))
    far = sum(a > args.limit for a, _ in both)
    print(f"STOP RULE {'DIFFERS' if far else 'OK'} ({len(both)} things compared, {far} further apart than {args.limit})")
    return 1 if far or not both else 0


if __name__ == "__main__":
    sys.exit(main())
