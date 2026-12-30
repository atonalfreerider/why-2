#!/usr/bin/env python3
"""Builds the 4-part 60-second vertical (1080x1920) product demo videos for why-2.

1. Synthesizes each narration script via ElevenLabs (JohnV4, key in ~/.secrets/api-keys/eleven-key.txt).
2. Measures exact audio duration via ffprobe and writes synced vertical 1080x1920 film lists.
3. Renders silent 30 fps 1080x1920 frames via Builds/Look/why.x86_64 (Tools/look/look.py).
4. Muxes normalized JohnV4 audio (-16 LUFS) + clean 1080x1920 H.264 MP4s into Captures/demo-v1/.

Usage:
    python3 Tools/look/demo_render.py --voice-only
    python3 Tools/look/demo_render.py --render
"""
import argparse
import glob
import hashlib
import json
import os
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT_DIR = ROOT / "Captures" / "demo-v1"
VOICE_ID = "7NoxJCAEPTXbnfIvyaF6"  # JohnV4 (natural cloned voice)
MODEL_ID = "eleven_multilingual_v2"
API_URL = f"https://api.elevenlabs.io/v1/text-to-speech/{VOICE_ID}?output_format=mp3_44100_128"
KEY_FILE = Path.home() / ".secrets" / "api-keys" / "eleven-key.txt"
RATE = 30

SCRIPTS = [
    {
        "id": "01-universe-cause-and-effect",
        "title": "Part 1 — Cause and Effect From the Big Bang to You",
        "narration": (
            "Everything that has ever happened, from the Big Bang to this exact second of your life, "
            "is one unbroken chain of cause and effect. "
            "This is Why: an interactive causal map of reality. "
            "At the base sit nearly three hundred empirically tested laws. "
            "First, the physical universe: symmetry, least action, gravity, and entropy sculpting galaxies, stars, and Earth. "
            "Then Gibbs free energy and chemistry cross the threshold into living cells. "
            "Inside the biosphere, self-replicating life competes in food chains, tunes brains with hormones, "
            "and wires every mammal with limbic fear and desire. "
            "Out of that crucible rise humans: doubled synaptic wiring, Dunbar bands of one hundred and fifty, "
            "language, gossip, storytelling, and tribal hierarchy. "
            "Every civilization, market, and institution flows directly out of those older layers. "
            "Nothing in your world is random. It all stands on what came before."
        ),
    },
    {
        "id": "02-3d-causal-node-graph",
        "title": "Part 2 — The 3D Causal Node Graph and Prediction",
        "narration": (
            "Now watch what happens when we strip away the timeline and reduce thirteen point eight billion years "
            "into pure three-dimensional cause-and-effect geometry. "
            "Every glowing node here is a real law, drive, or empirical cause. "
            "Higher means it rests on what stands beneath it. Larger means more of the universe depends on it. "
            "Take away a foundational law like entropy, and watch nearly the entire structure above it collapse. "
            "Bring it back, and every layer snaps into place: Gibbs free energy bridging chemistry to life, "
            "Dunbar's circles shaping human psychology and cognitive bias. "
            "At the top hang four players: a person pulled between five primal fears and five desires, "
            "an organization, a state, and a swarm of AI agents. "
            "Once you map what actually drives each node, you stop guessing. "
            "You can perturb the graph and forecast future universe and decision states."
        ),
    },
    {
        "id": "03-economic-topology-and-players",
        "title": "Part 3 — The Live Economic Topology and Four Players",
        "narration": (
            "Built directly on top of physics, biology, and civilization is the living economic topology of today. "
            "Here we map the United States, the European Union, and China not as static charts, "
            "but as competing layers of supply chains, energy, silicon, software, and capital. "
            "Zoom into the dependency tree and you see where real leverage concentrates. "
            "Every firm fights inside a Darwinian landscape of Pareto frontiers, critical choke points, and moats. "
            "Follow a single semiconductor bottleneck and you see how corporations and governments interlock to defend power "
            "as the economic wave pushes forward into twenty twenty-six and twenty twenty-seven. "
            "And now a fourth player has entered the topology alongside individuals, firms, and states: "
            "autonomous agent swarms. "
            "Across nineteen commercial streams, intelligence is reorganizing how value flows, "
            "collapsing old information asymmetries and opening brand-new lanes of capture."
        ),
    },
    {
        "id": "04-individual-mobility-and-agents",
        "title": "Part 4 — The Individual Actor in an Agentic World",
        "narration": (
            "So where does one person stand inside this vast economic river? "
            "Zoom down to a single actor. Every dollar of their work runs through one mind, "
            "pushed forward by fear of scarcity and desire for security, belonging, and status. "
            "Now watch what happens when that individual deploys autonomous agentic helpers. "
            "One agent scans markets and compares offers. Another bargains. "
            "A third pauses at your brow for human approval before spending a cent, while another builds deliverables with you. "
            "Open the future lens and we simulate eight hundred branching life trajectories across the topology. "
            "Trading raw hours keeps most paths flat. "
            "But position yourself in a real economic stream and build scalable intelligence that works while you sleep, "
            "and the probability distribution bends upward. "
            "In a world ruled by intelligence and agents, understanding causality is how you climb the ladder."
        ),
    },
]


def read_key():
    k = os.environ.get("ELEVENLABS_API_KEY", "").strip()
    if k:
        return k
    if KEY_FILE.exists():
        return KEY_FILE.read_text(encoding="utf-8").splitlines()[0].strip()
    sys.exit(f"Missing ElevenLabs API key at {KEY_FILE}")


def probe_duration(path: Path) -> float:
    out = subprocess.check_output(
        ["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(path)],
        text=True,
    ).strip()
    return float(out)


def synthesize_one(key: str, text: str, out_mp3: Path):
    body = {
        "text": text,
        "model_id": MODEL_ID,
        "voice_settings": {"stability": 0.48, "similarity_boost": 0.80, "style": 0.15, "use_speaker_boost": True},
    }
    req = urllib.request.Request(
        API_URL,
        data=json.dumps(body).encode("utf-8"),
        headers={"xi-api-key": key, "Content-Type": "application/json", "Accept": "audio/mpeg"},
        method="POST",
    )
    for attempt in range(4):
        try:
            with urllib.request.urlopen(req, timeout=180) as resp, open(out_mp3, "wb") as f:
                shutil.copyfileobj(resp, f)
            return
        except urllib.error.HTTPError as e:
            detail = e.read().decode("utf-8", "replace")[:240]
            if e.code in (429, 500, 502, 503, 504) and attempt < 3:
                time.sleep(3 * (2 ** attempt))
                continue
            raise RuntimeError(f"ElevenLabs HTTP {e.code}: {detail}") from None


def voice_all():
    audio_dir = OUT_DIR / "audio"
    audio_dir.mkdir(parents=True, exist_ok=True)
    manifest_p = audio_dir / "manifest.json"
    manifest = json.loads(manifest_p.read_text(encoding="utf-8")) if manifest_p.exists() else {}
    key = read_key()
    durations = {}
    for s in SCRIPTS:
        sid, text = s["id"], s["narration"]
        digest = hashlib.sha1(f"{VOICE_ID}|{MODEL_ID}|{text}".encode("utf-8")).hexdigest()
        mp3 = audio_dir / f"{sid}.mp3"
        if not (mp3.exists() and manifest.get(sid) == digest):
            print(f"Voicing {sid} ({len(text.split())} words, {len(text)} chars)...")
            synthesize_one(key, text, mp3)
            manifest[sid] = digest
            manifest_p.write_text(json.dumps(manifest, indent=2), encoding="utf-8")
        dur = probe_duration(mp3)
        durations[sid] = dur
        print(f"  {sid}: {dur:.2f} s ({len(text.split())} words)")
    return durations


def scale_segs(weights, total_sec):
    s = sum(weights)
    vals = [round(total_sec * w / s, 2) for w in weights]
    vals[-1] = round(total_sec - sum(vals[:-1]), 2)
    return vals


def build_film_lists(durations, only=None):
    lists_dir = OUT_DIR / "lists"
    lists_dir.mkdir(parents=True, exist_ok=True)
    paths = []

    # Video 1 (Pass 2): Clean isolated chapter focal points (Overview -> Rules zoom -> Stars/disk -> Early Earth (clean) -> Complex Life -> Hominins -> Prehistory/Out-of-Africa -> Modern -> Overview)
    t1 = round(durations["01-universe-cause-and-effect"] + 1.6, 2)
    d = scale_segs([8.0, 8.5, 8.0, 8.5, 8.5, 11.0, 12.4], t1)
    p1 = lists_dir / "01-universe-cause-and-effect.txt"
    p1.write_text("\n".join([
        "@1080x1920",
        "set view=overview arrive=0 wait=5",
        f"s0 film={d[0]} cue=0.4:fly={d[0]-1:.1f},turn:10,closer:0.86",
        f"s1 film={d[1]} cue=0.2:view=rules,2.0 cue=3.0:fly={d[1]-3.5:.1f},closer:0.82",
        f"s2 film={d[2]} cue=0.2:view=stars,2.0 cue=2.6:fly={d[2]-3.0:.1f},closer:0.88",
        f"s3 film={d[3]} cue=0.2:view=earth,2.0 cue=2.6:fly={d[3]-3.0:.1f},closer:0.88",
        f"s4 film={d[4]} cue=0.2:view=complex_life,2.0 cue=2.6:fly={d[4]-3.0:.1f},closer:0.88",
        f"s5 film={d[5]} cue=0.2:view=hominins,2.0 cue=5.4:view=prehistory,2.0",
        f"s6 film={d[6]} cue=0.2:view=modern,2.0 cue={max(5.5, d[6]-4.2):.1f}:view=overview,2.8",
    ]) + "\n", encoding="utf-8")
    paths.append((p1, t1))

    # Video 2: 3D Causal Node Graph + HDR Bloom Highlights & Perturbation (locked — approved Pass 1)
    t2 = round(durations["02-3d-causal-node-graph"] + 1.6, 2)
    d = scale_segs([8.5, 9.5, 11.0, 10.0, 11.5, 9.5], t2)
    p2 = lists_dir / "02-3d-causal-node-graph.txt"
    p2.write_text("\n".join([
        "@1080x1920",
        "set view=overview arrive=0 gcard=0 wait=4",
        f"s0 film={d[0]} cue=0.6:gfly=0.5",
        f"s1 film={d[1]} cue=0.3:gfly=1 cue=4.2:gturn=22,6",
        f"s2 film={d[2]} cue=0.3:gnode=entropy cue=3.0:gwithout=1 cue=7.2:gwithout=0",
        f"s3 film={d[3]} cue=0.3:gnode=gibbs cue=4.8:gnode=circles-of-friends",
        f"s4 film={d[4]} cue=0.3:gcard=1 cue=0.4:gnode=person cue=4.5:gcard=0 cue=4.7:gnode=firm cue=7.0:gnode=state cue=9.2:gnode=swarm",
        f"s5 film={d[5]} cue=0.3:gnode=none cue=0.8:gturn=-18,8",
    ]) + "\n", encoding="utf-8")
    paths.append((p2, t2))

    # Video 3 (Pass 2): Bright golden Economic Topology -> Dependency Tree + NVIDIA -> TSMC 11-yr Moat -> Live Taiwan Choke-Point Shock -> AI-at-Work Push -> Isolated Swarm Commercial Streams
    t3 = round(durations["03-economic-topology-and-players"] + 1.6, 2)
    d = scale_segs([9.5, 9.5, 9.0, 9.5, 9.0, 10.9], t3)
    p3 = lists_dir / "03-economic-topology-and-players.txt"
    p3.write_text("\n".join([
        "@1080x1920",
        "set view=frontier lens=money wait=5",
        f"s0 film={d[0]} cue=0.4:fly={d[0]-1:.1f},turn:14,closer:0.84",
        f"s1 film={d[1]} cue=0.2:mode=why cue=0.2:lens=power cue=3.8:node=nvidia",
        f"s2 film={d[2]} cue=0.2:node=none cue=0.4:moat=tsmc",
        f"s3 film={d[3]} cue=0.2:moat=none cue=0.4:stop=TWN cue=0.5:month=6",
        f"s4 film={d[4]} cue=0.2:stop=none cue=0.4:push=ai-work cue=0.5:pushtime=4",
        f"s5 film={d[5]} cue=0.1:push=none cue=0.2:view=overview,0 cue=0.6:gcard=0 cue=0.7:graph=1 cue=1.2:gopen=streams cue=1.5:gnode=good:migration cue=6.2:gnode=good:brokerage",
    ]) + "\n", encoding="utf-8")
    paths.append((p3, t3))

    # Video 4: Individual Actor, Agentic Helpers & Upward Mobility
    t4 = round(durations["04-individual-mobility-and-agents"] + 1.6, 2)
    d = scale_segs([10.0, 12.0, 12.0, 13.0, 13.0], t4)
    p4 = lists_dir / "04-individual-mobility-and-agents.txt"
    p4.write_text("\n".join([
        "@1080x1920",
        "set view=frontier wait=1",
        "set2 mode=why wait=6",
        f"s0 film={d[0]} cue=0.4:fly=4.0,closer:0.86 cue=4.6:person=school-teacher",
        f"s1 film={d[1]} cue=0.3:agents=1 cue=0.3:hands=0.45 cue=2.0:errand=find cue=6.5:errand=bargain",
        f"s2 film={d[2]} cue=0.2:errand=pay cue=6.0:errand=make",
        f"s3 film={d[3]} cue=0.2:errand=0 cue=0.5:door=future",
        f"s4 film={d[4]} cue=0.5:output=made-once",
    ]) + "\n", encoding="utf-8")
    paths.append((p4, t4))

    if only:
        paths = [(p, t) for p, t in paths if any(tok in p.stem for tok in only)]
    return paths


def render_and_mux(durations, film_paths):
    silent_dir = OUT_DIR / "silent"
    silent_dir.mkdir(parents=True, exist_ok=True)
    cmd = [sys.executable, str(HERE / "film.py")] + [str(p) for p, _ in film_paths] + ["--out", str(silent_dir)]
    print(f"Rendering {len(film_paths)} vertical 1080x1920 film(s) via Tools/look/film.py ...")
    subprocess.run(cmd, check=True)

    audio_dir = OUT_DIR / "audio"
    preview_dir = OUT_DIR / "previews"
    preview_dir.mkdir(parents=True, exist_ok=True)
    wanted = {p.stem for p, _ in film_paths}
    for s in SCRIPTS:
        sid = s["id"]
        if sid not in wanted:
            continue
        silent_mp4 = silent_dir / f"{sid}.mp4"
        raw_mp3 = audio_dir / f"{sid}.mp3"
        final_mp4 = OUT_DIR / f"{sid}.mp4"
        if not silent_mp4.exists():
            raise RuntimeError(f"Missing rendered silent video: {silent_mp4}")
        subprocess.run([
            "ffmpeg", "-v", "error", "-y",
            "-i", str(silent_mp4),
            "-i", str(raw_mp3),
            "-filter_complex", "[1:a]adelay=400|400,loudnorm=I=-16:TP=-1.5:LRA=11,apad=pad_dur=3[aout]",
            "-map", "0:v:0", "-map", "[aout]",
            "-c:v", "copy",
            "-c:a", "aac", "-b:a", "192k", "-ar", "44100",
            "-shortest",
            "-movflags", "+faststart",
            str(final_mp4),
        ], check=True)
        vdur = probe_duration(final_mp4)
        mb = final_mp4.stat().st_size / 1e6
        print(f"FINAL: {final_mp4.name} | {vdur:.2f} s | {mb:.1f} MB")
        subprocess.run([
            "ffmpeg", "-v", "error", "-y",
            "-i", str(final_mp4),
            "-vf", "fps=1/5,scale=360:640,drawtext=text='%{pts\\:hms}':x=10:y=10:fontsize=24:fontcolor=yellow:box=1:boxcolor=black@0.7,tile=6x2",
            "-frames:v", "1",
            str(preview_dir / f"{sid}-strip.png"),
        ], check=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--voice-only", action="store_true")
    ap.add_argument("--render", action="store_true")
    ap.add_argument("--only", nargs="+", help="Substrings of video IDs to render (e.g. 01 03)")
    args = ap.parse_args()
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    durations = voice_all()
    film_paths = build_film_lists(durations, only=args.only)
    if args.render:
        render_and_mux(durations, film_paths)


if __name__ == "__main__":
    main()
