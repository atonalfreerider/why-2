#!/usr/bin/env python3
"""Builds the app beside the project and takes pictures of it, so that a change is looked at before it is called done.

    python3 Tools/look/look.py check                         compiles all scripts (half a minute, no Unity needed)
    python3 Tools/look/look.py build [--out Builds/Look]      builds the Linux app in a mirror; the Editor may stay open on this project
    python3 Tools/look/look.py shots LIST [--out DIR]         runs the built app through a list of pictures, on a display nobody sees
    python3 Tools/look/look.py test [--out DIR]               the app tests itself: every view and every stop of both tours, about five minutes
    python3 Tools/look/look.py unit                           runs the Editor's own tests (Assets/Scripts/Editor/Tests) in the mirror, about two minutes
    python3 Tools/look/look.py race                          finds layers that read what is not ready yet while the app loads (Tools/look/race)
    python3 Tools/look/look.py words [PART]                   the words a list of pictures may use, each with the line of code that hears it
    python3 Tools/look/look.py display stop                   ends that display (it starts by itself)

The mirror is a second copy of the project with a Library of its own: ~/.cache/why2-look/mirror, or $WHY_MIRROR. The very first
build there imports everything (ten minutes and more); after that a build takes one to three. Another checkout, a worktree for
instance, is built with --project DIR.

A LIST holds one picture a line: a name, then settings ("tree mode=why wait=6"). The words are explained in Docs/FRONTIER.md,
section "Testing"; ready lists are in Tools/look/lists. An empty line starts a new group, and every group is a run of the app of
its own, all at the same time. A group may begin with "@1080x2160" (the size of the window: here a phone) and with
"+-xr -xrmenu" (more arguments for the app: here the menu of the headset). Pictures, logs and a sheet with all pictures land in
--out; what went wrong is printed. Eight groups at once are as much as 32 cores and 60 GB carry well.

"test" starts four copies of the app at once (the views and the tour, of the clock's scene and of the economy's) and fails if any of
them logs an error. "--personal" adds the scene "Your life" with the made-up person; "shots LIST --scene personal" photographs it from a
list. A run that takes pictures never reads anybody's own files (PersonalProfile.Pictured), and here it finds an empty home besides.
"--own" runs the scene with one's own files, without a single picture.

What this cannot see: how it moves (add "film=8,.25" to a line for eight frames), how a hand feels, and the headset itself.
"""
import argparse
import fcntl
import glob
import os
import re
import shutil
import subprocess
import sys
import time
import xml.etree.ElementTree

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HOME = os.path.expanduser("~")
CACHE = os.path.join(HOME, ".cache", "why2-look")
MIRROR = os.environ.get("WHY_MIRROR") or os.path.join(CACHE, "mirror")
RUN = os.path.join(os.environ.get("XDG_RUNTIME_DIR", "/tmp"), "why-look")


def editor(project):
    version = re.search(r"m_EditorVersion: (\S+)", open(os.path.join(project, "ProjectSettings", "ProjectVersion.txt")).read()).group(1)
    path = os.path.join(HOME, "Unity", "Hub", "Editor", version, "Editor", "Unity")
    if not os.path.exists(path):
        sys.exit(f"Unity {version} is not installed at {path}")
    return path


def check(args):
    """Compiles what the app is made of and, beside it, the Editor's part with its tests: a build stops at an error in either."""
    command = [sys.executable, os.path.join(ROOT, "Tools", "compile-check.py"), "--project", args.project]
    if os.path.isdir(os.path.join(MIRROR, "Library", "ScriptAssemblies")):
        command += ["--refs-from", MIRROR]
    editors = subprocess.Popen([*command, "--editor"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    app = subprocess.call(command)
    said = editors.communicate()[0]
    print("\n".join("with the Editor's part: " + line for line in said.splitlines() if ": warning " not in line))   # its warnings are those of the app
    return max(app, abs(editors.returncode), tiles(args.project))


def tiles(project):
    """Every way on the sheet of views (key C) has its small picture: without one its tile is a dark frame."""
    try:
        with open(os.path.join(project, "Assets/Scripts/UI/HudViews.cs"), encoding="utf-8-sig") as f:
            ways = re.findall(r"\b(?:Clock|Tree|Told|Next|Present|Scene)\(\"([\w-]+)\"", f.read())
        kept = {os.path.splitext(n)[0] for n in os.listdir(os.path.join(project, "Assets/Resources/UI/views")) if not n.endswith(".meta")}
    except OSError as e:
        print("the sheet of views was not looked at:", e)
        return 0
    bare = [w for w in ways if w not in kept]
    if bare:
        print("no picture on the sheet of views for:", ", ".join(bare), "(python3 Tools/look/tiles.py --only ...)")
    return 1 if bare else 0


def race(args):
    return subprocess.call([sys.executable, os.path.join(ROOT, "Tools", "look", "race", "race.py"), "--project", args.project])


def slot(many=3):
    """Waits for one of so many places; it is free again when the file is closed."""
    while True:
        for k in range(many):
            place = open(os.path.join(CACHE, f"slot-{k}.lock"), "w")
            try:
                fcntl.flock(place, fcntl.LOCK_EX | fcntl.LOCK_NB)
                return place
            except BlockingIOError:
                place.close()
        time.sleep(1)


def bring(project):
    """Copies the project into the mirror and keeps both to itself while the caller holds what this gives back."""
    os.makedirs(MIRROR, exist_ok=True)
    os.makedirs(os.path.join(CACHE, "logs"), exist_ok=True)
    name = os.path.basename(MIRROR.rstrip("/"))
    own = open(os.path.join(CACHE, name + ".lock"), "w")           # sessions in several worktrees may share a mirror: one builds in it at a time
    fcntl.flock(own, fcntl.LOCK_EX)
    turn = slot()                                                  # and three on the machine
    keep = []
    if not os.path.isdir(os.path.join(project, "Assets", "TextMesh Pro")):
        # Git leaves the font out, so a fresh worktree or clone has none, and without it no text shows; the mirror keeps the one it has
        if not os.path.isdir(os.path.join(MIRROR, "Assets", "TextMesh Pro")):
            sys.exit("Assets/TextMesh Pro is missing here and in the mirror: copy it from the main checkout, or import the TMP essentials in the Editor")
        keep = ["--exclude", "/TextMesh Pro/", "--exclude", "/TextMesh Pro.meta"]
    for part in ("Assets", "Packages", "ProjectSettings"):
        # the social graph (Assets/StreamingAssets) is large, private to this machine and only the Economy scene reads it
        subprocess.check_call(["rsync", "-a", "--delete", "--exclude", "StreamingAssets/", *keep, f"{project}/{part}/", f"{MIRROR}/{part}/"])
    return name, (own, turn)


def unit(args):
    """The Editor's own tests. Never in the open project: Unity runs them in the mirror."""
    project = os.path.abspath(args.project)
    unity = editor(project)
    name, held = bring(project)
    # one test holds the numbers in the code against the research they come from
    os.makedirs(os.path.join(MIRROR, "Docs"), exist_ok=True)
    subprocess.check_call(["rsync", "-a", "--delete", f"{project}/Docs/research/", f"{MIRROR}/Docs/research/"])
    log, out = (os.path.join(CACHE, "logs", f"unit-{name}.{end}") for end in ("log", "xml"))
    if os.path.exists(out):
        os.remove(out)
    print(f"testing {project} in {MIRROR} (log: {log}) ...", flush=True)
    began = time.time()
    subprocess.call([unity, "-batchmode", "-nographics", "-projectPath", MIRROR, "-runTests", "-testPlatform", "EditMode", "-testResults", out, "-logFile", log])
    if not os.path.exists(out):
        text = open(log, encoding="utf-8", errors="replace").read()
        for line in sorted(set(re.findall(r"^.*error CS\d+.*$", text, re.M)))[:20]:
            print("  " + line[:220])
        sys.exit("the tests did not run; read the log")
    bad = 0
    for case in xml.etree.ElementTree.parse(out).getroot().iter("test-case"):
        if case.get("result") not in ("Passed", "Skipped"):
            bad += 1
            said = (case.findtext("failure/message") or "").strip().replace("\n", " ")
            print(f"  FELL {case.get('fullname')}: {said[:300]}")
    many = sum(1 for _ in xml.etree.ElementTree.parse(out).getroot().iter("test-case"))
    print(f"{many} tests in {time.time() - began:.0f} s, {bad} fell")
    return 1 if bad or not many else 0


def build(args):
    project = os.path.abspath(args.project)
    unity = editor(project)
    name, held = bring(project)
    log = os.path.join(CACHE, "logs", "build.log" if name == "mirror" else f"build-{name}.log")
    print(f"building {project} in {MIRROR} (log: {log}) ...", flush=True)
    began = time.time()
    subprocess.call([unity, "-batchmode", "-quit", "-projectPath", MIRROR, "-buildTarget", "Linux64",
                     "-executeMethod", "Why.EditorTools.DesktopBuild.BuildLinuxFromCommandLine", "-logFile", log])
    text = open(log, encoding="utf-8", errors="replace").read()
    for line in sorted(set(re.findall(r"^.*(?:error CS\d+|Shader error in 'Why|Shader warning in 'Why).*$", text, re.M)))[:20]:
        print("  " + line[:220])
    if "desktop build Succeeded" not in text:
        sys.exit("the build failed; read the log")
    if "Shader error in 'Why" in text:
        sys.exit("a shader does not compile: what it draws is missing or pink. The compile check cannot see that, only a build can.")
    out = os.path.join(ROOT, args.out)
    # Builds/Linux in the project is the owner's own; this only ever writes where it is told to
    os.makedirs(out, exist_ok=True)
    subprocess.check_call(["rsync", "-a", "--delete", f"{MIRROR}/Builds/Linux/", out + "/"])
    metas(project)
    print(f"built in {time.time() - began:.0f} s: {os.path.join(out, 'why.x86_64')}")
    return 0


def metas(project):
    """Unity gives every new asset a .meta file, in the mirror. They belong into the project and into the same commit as the asset."""
    new = []
    for folder, folders, files in os.walk(os.path.join(project, "Assets")):
        folders[:] = [d for d in folders if not d.startswith(".") and not d.endswith("~") and d not in ("TextMesh Pro", "StreamingAssets")]
        for name in folders + files:
            meta = os.path.join(folder, name + ".meta")
            made = os.path.join(MIRROR, os.path.relpath(meta, project))
            if not name.endswith(".meta") and not name.startswith(".") and not os.path.exists(meta) and os.path.exists(made):
                shutil.copy(made, meta)
                new.append(os.path.relpath(meta, project))
    if new:
        print(f"{len(new)} new .meta files copied into the project; commit them with their assets:\n  " + "\n  ".join(new[:20]))


def display(stop=False):
    """A desktop without a screen, so that windows of a test never open where somebody works. Gives back what the app needs to find it."""
    os.makedirs(CACHE, exist_ok=True)
    with open(os.path.join(CACHE, "display.lock"), "w") as place:     # two that start at the same moment must not both open one
        fcntl.flock(place, fcntl.LOCK_EX)
        return desktop(stop)


def desktop(stop):
    pid_file, env_file = os.path.join(RUN, "pid"), os.path.join(RUN, "env")

    def alive():
        try:
            pid = int(open(pid_file).read())
            return pid if b"wayland-why-look" in open(f"/proc/{pid}/cmdline", "rb").read() else None          # ours, never the desktop somebody works on
        except (OSError, ValueError):
            return None

    def end():
        pid = alive()
        if pid:
            subprocess.call(["pkill", "-TERM", "-P", str(pid)])
            if alive() == pid:
                os.kill(pid, 15)

    if stop:
        end()
        shutil.rmtree(RUN, ignore_errors=True)
        return None
    if not alive() or not os.path.exists(env_file):
        end()                                                          # one that never said where it is
        os.makedirs(RUN, exist_ok=True)
        keys = lambda: set(glob.glob(os.path.join(os.environ.get("XDG_RUNTIME_DIR", "/tmp"), ".mutter-Xwaylandauth.*")))
        before, log = keys(), os.path.join(RUN, "log")
        with open(log, "w") as out:
            shell = subprocess.Popen(["dbus-run-session", "--", "gnome-shell", "--headless", "--wayland", "--virtual-monitor", "1920x1080@60",
                                      "--wayland-display=wayland-why-look"], stdout=out, stderr=out, stdin=subprocess.DEVNULL, start_new_session=True)
        open(pid_file, "w").write(str(shell.pid))
        for _ in range(60):
            time.sleep(0.5)
            shown, new = re.search(r"public X11 display (:\d+)", open(log).read()), keys() - before
            if shown and new:
                open(env_file, "w").write(f"{shown.group(1)}\n{max(new, key=os.path.getmtime)}\n")
                break
        else:
            end()                                                      # or it lives on, and the next run opens a second one
            sys.exit(f"no display came up; read {log}. It needs gnome-shell 46 or newer.")
    name, key = open(env_file).read().split("\n")[:2]
    env = dict(os.environ, DISPLAY=name, XAUTHORITY=key, XDG_CONFIG_HOME=os.path.join(CACHE, "config"))
    env.pop("WAYLAND_DISPLAY", None)
    os.makedirs(env["XDG_CONFIG_HOME"], exist_ok=True)
    return env


def built(args):
    player = os.path.abspath(args.player or os.path.join(ROOT, args.build, "why.x86_64"))
    if not os.path.exists(player):
        sys.exit(f"{player} is not there: build first")
    return player


def test(args):
    player, out = built(args), os.path.abspath(args.out or os.path.join(ROOT, "Captures", "look", "test"))
    env, runs = display(), {
        "why-views": ["-smokescene", "why", "-smokenotour"], "why-tour": ["-smokescene", "why", "-smokeonly", "none", "-smoketour"],
        "economy-views": ["-smokescene", "economy", "-smokenotour"], "economy-tour": ["-smokescene", "economy", "-smokeonly", "none", "-smoketour", "-smokestraight"]}
    if args.personal:
        runs["personal"] = ["-smokescene", "personal", "-smokenotour"]
    if args.own:
        runs["own"] = ["-smokescene", "personal", "-smokenotour", "-smokestraight"]
    started, end, bad = [], time.time() + args.limit, 0
    for name, more in runs.items():
        own = os.path.join(out, name)
        shutil.rmtree(own, ignore_errors=True)
        os.makedirs(own)
        # an own life is tested, never photographed: a run that takes pictures shows the made-up person (PersonalProfile.Pictured) and
        # finds an empty home besides
        pictures = [] if name == "own" else ["-screenshots", own]
        started.append((name, own, time.time(), subprocess.Popen(
            [player, "-logFile", os.path.join(own, "player.log"), "-screen-width", "1600", "-screen-height", "900", "-screen-fullscreen", "0", "-smoketest", *pictures, *more],
            env=nobody(env) if name == "personal" else env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)))
    for name, own, began, run in started:
        try:
            code = run.wait(max(1, end - time.time()))
        except subprocess.TimeoutExpired:
            run.kill()
            run.wait()
            code = "out of time"
        log = open(os.path.join(own, "player.log"), encoding="utf-8", errors="replace").read()
        wrong = sorted(set(re.findall(r"^(?:.*Exception.*|\[Why\] smoke problem.*)$", log, re.M)))
        print(f"{name}: exit {code}, {len(glob.glob(os.path.join(own, '*.png')))} pictures, {len(wrong)} problems", flush=True)
        for line in wrong[:12]:
            print("   " + line[:220])
        bad += len(wrong) + (code != 0)
    print(f"pictures and logs: {out}")
    return 1 if bad else 0


def nobody(env):
    """The surroundings of a run that photographs the scene of one's own life: a home in which nothing of anybody lies."""
    home = os.path.join(CACHE, "nobody")
    shutil.rmtree(home, ignore_errors=True)
    os.makedirs(os.path.join(home, "config"))
    return dict(env, HOME=home, XDG_CONFIG_HOME=os.path.join(home, "config"), XDG_DATA_HOME=os.path.join(home, "data"))


def shots(args):
    player = built(args)
    out = os.path.abspath(args.out or os.path.join(ROOT, "Captures", "look", os.path.splitext(os.path.basename(args.list))[0]))
    os.makedirs(out, exist_ok=True)
    for old in glob.glob(os.path.join(out, "fr-*.png")) + glob.glob(os.path.join(out, "player-*.log")):
        os.remove(old)
    personal = args.scene == "personal"
    env, runs = nobody(display()) if personal else display(), []
    groups = [g for g in re.split(r"\n\s*\n", open(args.list, encoding="utf-8").read()) if g.strip()]
    for k, group in enumerate(groups, 1):
        lines = [l for l in group.strip().split("\n") if not l.startswith("#")]
        size, more = "1920x1080", []
        if lines and lines[0].startswith("@"):
            size = lines.pop(0)[1:].strip()
        if lines and lines[0].startswith("+"):
            more = lines.pop(0)[1:].split()
        if not lines:
            continue
        own = os.path.join(out, f".run{k}")
        shutil.rmtree(own, ignore_errors=True)
        os.makedirs(own)
        listed = os.path.join(own, "shots.txt")
        open(listed, "w").write("\n".join(lines) + "\n")
        wide, high = size.split("x")
        listing = {"personal": ["-smokenotour", "-smokeextra", "life-shots", "-lifeshots", listed],
                   "economy": ["-smokenotour", "-smokeextra", "economy-shots", "-ecshots", listed],
                   "why": ["-smokeextra", "frontier-shots", "-frshots", listed]}[args.scene]
        runs.append((k, own, subprocess.Popen(
            [player, "-logFile", os.path.join(out, f"player-{k}.log"), "-screen-width", wide, "-screen-height", high, "-screen-fullscreen", "0",
             "-smoketest", "-screenshots", own, "-smokeonly", "none", "-smokescene", args.scene, *listing, *more],
            env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)))
    end, bad, thrown = time.time() + args.limit, 0, []
    for k, own, run in runs:
        try:
            code = run.wait(max(1, end - time.time()))
        except subprocess.TimeoutExpired:
            run.kill()
            run.wait()
            code = "out of time"
        log = open(os.path.join(out, f"player-{k}.log"), encoding="utf-8", errors="replace").read()
        if personal and "[Why] your life: the made-up person, the made-up years ahead" not in log:
            shutil.rmtree(own, ignore_errors=True)
            thrown.append(k)
            print(f"group {k}: exit {code}; the player does not say that it showed the made-up person, so its pictures were thrown away. Build it anew.")
            continue
        for picture in glob.glob(os.path.join(own, "*.png")):
            shutil.move(picture, os.path.join(out, os.path.basename(picture)))
        shutil.rmtree(own, ignore_errors=True)
        wrong = sorted(set(re.findall(r"^(?:.*Exception.*|\[Why\] smoke problem.*)$", log, re.M)))
        slow = [float(m) for m in re.findall(r"(?:frontier|economy) shots: '[^']+' ([\d.]+) ms a frame", log)]
        loaded = re.search(r"graph loaded in ([\d.]+) s", log)
        print(f"group {k}: exit {code}, loaded in {loaded.group(1) if loaded else '?'} s, slowest frame {max(slow) if slow else 0:.1f} ms, {len(wrong)} problems")
        for line in wrong[:8]:
            print("   " + line[:200])
        bad += len(wrong) + (code != 0)
    pictures = sorted(glob.glob(os.path.join(out, "fr-*.png")), key=os.path.getmtime)
    print(f"{len(pictures)} pictures in {out}")
    if pictures and args.wide:
        sheet(pictures, os.path.join(out, "sheet.jpg"), args.wide, args.columns)
    return 1 if bad or thrown else 0


def sheet(pictures, path, wide, columns):
    from PIL import Image, ImageDraw
    small = []
    for p in pictures:
        im = Image.open(p).convert("RGB")
        im = im.resize((wide, max(1, im.height * wide // im.width)), Image.LANCZOS)
        name, pen = os.path.basename(p)[3:-4], ImageDraw.Draw(im)
        pen.rectangle([0, im.height - 14, 8 + 6 * len(name), im.height], fill=(0, 0, 0))
        pen.text((3, im.height - 13), name, fill=(255, 230, 120))
        small.append(im)
    high = max(i.height for i in small)
    whole = Image.new("RGB", (columns * (wide + 4), (len(small) + columns - 1) // columns * (high + 4)), (40, 40, 40))
    for k, im in enumerate(small):
        whole.paste(im, (k % columns * (wide + 4), k // columns * (high + 4)))
    whole.save(path, quality=88)
    print(f"all of them on one sheet: {path}")


def words(args):
    """Read from the code, so that none is missing: the present's own (FrontierShots.cs) and those a layer or a panel adds (FrontierShots.Setting)."""
    home, found = os.path.join(args.project, "Assets", "Scripts"), []
    for folder, _, files in os.walk(home):
        for name in sorted(f for f in files if f.endswith(".cs")):
            path = os.path.join(folder, name)
            lines = open(path, encoding="utf-8-sig").read().splitlines()
            for k, line in enumerate(lines):
                heard = re.search(r'(?:FrontierShots\.|\s)Setting\("([A-Za-z0-9]+)",\s*(.*)', line)
                if heard is None and name == "FrontierShots.cs":
                    heard = re.search(r'^\s*case "([a-z0-9]+)":\s*(.*)', line)
                if not heard:
                    continue
                said = heard.group(2).strip()
                if said.endswith("=>") or not said:                    # what it does stands on the lines below
                    said += " " + " ".join(x.strip() for x in lines[k + 1:k + 4] if x.strip() not in "{}")
                found.append((heard.group(1), f"{os.path.relpath(path, home)}:{k + 1}", said))
    for word, place, said in sorted(set(found)):
        if args.part.lower() in (word + place).lower():
            print(f"{word + '=':12} {place:46} {said[:150]}")
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    what = parser.add_subparsers(dest="what", required=True)
    for name in ("check", "race", "build", "unit"):
        one = what.add_parser(name)
        one.add_argument("--project", default=ROOT)
        if name == "build":
            one.add_argument("--out", default="Builds/Look")
    one = what.add_parser("words")
    one.add_argument("part", nargs="?", default="", help="only those with this in their name or place: \"law\", \"Clocks\"")
    one.add_argument("--project", default=ROOT)
    one = what.add_parser("shots")
    one.add_argument("list")
    one.add_argument("--out")
    one.add_argument("--build", default="Builds/Look", help="the folder of the built app")
    one.add_argument("--player", help="another built app, by its path")
    one.add_argument("--limit", type=float, default=240, help="seconds until runs that hang are ended")
    one.add_argument("--wide", type=int, default=640, help="how wide each picture is on the sheet (0: no sheet)")
    one.add_argument("--columns", type=int, default=3)
    one.add_argument("--scene", choices=("why", "personal", "economy"), default="why",
                     help="personal: the scene \"Your life\" with the made-up person; economy: the older economy scene (words: EconomyShots.cs)")
    one = what.add_parser("test")
    one.add_argument("--out")
    one.add_argument("--build", default="Builds/Look", help="the folder of the built app")
    one.add_argument("--player", help="another built app, by its path")
    one.add_argument("--limit", type=float, default=600, help="seconds until runs that hang are ended")
    one.add_argument("--personal", action="store_true", help="the scene \"Your life\" too, with the made-up person")
    one.add_argument("--own", action="store_true", help="the same scene with one's own files, without pictures")
    one = what.add_parser("display")
    one.add_argument("do", choices=("start", "stop"))
    args = parser.parse_args()
    if args.what == "display":
        display(args.do == "stop")
        return 0
    return {"check": check, "race": race, "build": build, "unit": unit, "words": words, "shots": shots, "test": test}[args.what](args)


if __name__ == "__main__":
    sys.exit(main())
