#!/usr/bin/env python3
"""Finds layers that touch the same thing at the same time while the app loads.

    python3 Tools/look/look.py race [--project DIR]          (about a minute; prints only what is new)
    python3 Tools/look/race/race.py --project DIR --accept   writes today's list to known.txt, after somebody has looked at every new line

While the app loads, the layers of one tier run Upload on the main thread and at the same time higher tiers run Prepare on worker threads (GraphRoot.Start).
So an Upload may only read what its own tier or a lower one has prepared, and nothing static may be written on one side and used on the other. A layer that names what it
needs (GraphLayer.Needs) begins as soon as that stands, so its Prepare may read nothing else that is shared. The compiler does not see that, and a run shows it only now and then. Race.cs follows the calls of every layer through the code and lists what both sides touch.

It follows names, not values, so most lines are harmless (both scenes' layers in one list, fields behind a lock, a cache that is written once). known.txt holds the 86 that
stood there on 22 December 2026, when the app had loaded some hundred times without a fault; they were taken over as they were, not each of them was looked at. A line that is
not in it needs a look: who writes, who reads, can it happen in one tier's Upload and a higher tier's Prepare?
"""
import argparse
import fcntl
import glob
import os
import re
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(HERE)))
WORK = os.path.join(os.path.expanduser("~"), ".cache", "why2-look", "race")
KNOWN = os.path.join(HERE, "known.txt")


def tools(project):
    """The .NET that comes with the project's own Unity: the host, the compiler's folder, the runtime's folder."""
    version = re.search(r"m_EditorVersion: (\S+)", open(os.path.join(project, "ProjectSettings", "ProjectVersion.txt")).read()).group(1)
    sdk = os.path.join(os.path.expanduser("~"), "Unity", "Hub", "Editor", version, "Editor", "Data", "DotNetSdk")
    return os.path.join(sdk, "dotnet"), sorted(glob.glob(os.path.join(sdk, "sdk", "*", "Roslyn", "bincore")))[-1], sorted(glob.glob(os.path.join(sdk, "shared", "Microsoft.NETCore.App", "*")))[-1]


def arguments(project):
    """What the compile check would give the compiler: every script and every assembly it needs."""
    os.makedirs(WORK, exist_ok=True)
    out, mirror = os.path.join(WORK, "project.rsp"), os.path.join(os.path.dirname(WORK), "mirror")
    command = [sys.executable, os.path.join(ROOT, "Tools", "compile-check.py"), "--project", project, "--write-rsp", out]
    if os.path.isdir(os.path.join(mirror, "Library", "ScriptAssemblies")):
        command += ["--refs-from", mirror]
    subprocess.check_call(command)
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--project", default=ROOT)
    ap.add_argument("--accept", action="store_true", help="take today's list as known")
    args = ap.parse_args()
    project = os.path.abspath(args.project)
    dotnet, roslyn, runtime = tools(project)
    rsp = arguments(project)

    build = os.path.join(WORK, "build.rsp")
    with open(build, "w") as f:
        f.write(f'-nologo -noconfig -nostdlib+ -target:exe -langversion:latest -nowarn:1701,1702\n-out:"{WORK}/Race.dll"\n')
        for dll in sorted(glob.glob(os.path.join(runtime, "*.dll"))):
            name = os.path.basename(dll)
            if name.startswith(("System", "Microsoft", "mscorlib", "netstandard")) and "Native" not in name:
                f.write(f'-r:"{dll}"\n')
        for name in ("Microsoft.CodeAnalysis.dll", "Microsoft.CodeAnalysis.CSharp.dll"):
            f.write(f'-r:"{roslyn}/{name}"\n')
            shutil.copy(os.path.join(roslyn, name), WORK)
        f.write(f'"{HERE}/Race.cs"\n')
    made = subprocess.run([dotnet, os.path.join(roslyn, "csc.dll"), "@" + build], capture_output=True, text=True)
    if made.returncode:
        sys.exit(made.stdout + made.stderr)
    open(os.path.join(WORK, "Race.runtimeconfig.json"), "w").write(
        '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"%s"}}}' % os.path.basename(runtime))
    run = subprocess.run([dotnet, os.path.join(WORK, "Race.dll"), rsp], capture_output=True, text=True, env={**os.environ, "DOTNET_PROCESSOR_COUNT": "4"})
    if run.returncode:
        sys.exit((run.stdout + run.stderr)[-3000:])
    open(os.path.join(WORK, "result.txt"), "w").write(run.stdout)
    lines = run.stdout.splitlines()
    print(lines[0] + ", " + lines[1])

    # a thing shared under a key and read too early, or a static field that both sides use
    now = {re.sub(r" \(tier \d+\)", "", l) if l.startswith("KEY") else l.split(" | ")[0]: l for l in lines if l.startswith(("KEY", "STATIC", "SHARED"))}
    if args.accept:
        open(KNOWN, "w").write("\n".join(sorted(now)) + "\n")
        print(f"{len(now)} lines are known now")
        return 0
    known = set(open(KNOWN).read().split("\n")) if os.path.exists(KNOWN) else set()
    new = [now[k] for k in sorted(now) if k not in known]
    for line in new:
        print("NEW " + line[:600])
    print(f"RACE {'CHECK: ' + str(len(new)) + ' new' if new else 'OK'} ({len(now)} known or new; the whole list: {WORK}/result.txt)")
    return 1 if new else 0


if __name__ == "__main__":
    # all runs work in one folder: one at a time, or a second run would take away what the first is compiling
    os.makedirs(WORK, exist_ok=True)
    with open(os.path.join(WORK, "one-at-a-time"), "w") as place:
        fcntl.flock(place, fcntl.LOCK_EX)
        sys.exit(main())
