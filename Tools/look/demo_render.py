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
            "Start with nothing but the rules beneath the Big Bang: "
            "E8 glowing at the root, surrounded by the equations that govern everything. "
            "Now watch thirteen point eight billion years unfold from a God's-eye view. "
            "Scale after scale fans outward across the cosmos. "
            "Then the emerald biosphere explodes into a branching tree of life. "
            "Then human civilization erupts toward the present. "
            "Now glide along that spiral from the beginning to this exact second of your existence. "
            "Symmetry, gravity, and entropy sculpt galaxies, stars, and Earth. "
            "Chemistry and Gibbs free energy cross the threshold into living cells, "
            "where organisms compete in food chains and hormones wire every mammal with fear and desire. "
            "Out of that crucible rise humans: doubled synaptic wiring, Dunbar bands of one hundred and fifty, "
            "language, gossip, and tribal hierarchy. "
            "Every empire, market, and moment in your life flows unbroken from what came before."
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
            "Now step onto the living economic topology of today. "
            "Start with the world wrapped as a globe, then unwrap it smoothly along the west-to-east axis: "
            "the United States, Europe, and China laid side by side. "
            "Rescale the surface upward and wealth spikes rise out of the geography, "
            "exposing where capital and power concentrate. "
            "Now light up the real geographic headquarters of the world's dominant companies: "
            "NVIDIA in Silicon Valley, ASML in Europe, TSMC in Taiwan, Samsung in Korea, "
            "already wired together by live global supply links. "
            "Watch those headquarters lift off the map and assemble straight into the three-dimensional dependency tree, "
            "keeping every root connection intact. "
            "Lock onto the semiconductor NVIDIA AI tower. "
            "Above it stand Microsoft, Meta, and the global server fleets. "
            "Beneath it sit TSMC, SK hynix, ASML, and raw energy, all anchored back to America. "
            "This is how firms, states, and agent swarms interlock to push the economic frontier forward."
        ),
    },
    {
        "id": "04-individual-mobility-and-agents",
        "title": "Part 4 — The Individual Actor, Five Fears, Five Desires & Probability Field",
        "narration": (
            "Step back from the dependency tree, and descend smoothly onto the living economic topology beneath it. "
            "Dive down through the golden peaks of the global economy, all the way to one individual actor. "
            "Strip away the noise, and human decision-making reduces to two opposing rivers. "
            "Behind the actor, five primal fears—scarcity, illness, ostracism, harm, and no lineage—"
            "drive straight into the rear base of the skull, pushing directly on the limbic brain. "
            "In front, the frontal cortex lights up, sending five primal desires extending outward: "
            "mastery, love and family, status and belonging, pleasure, and shelter and wealth. "
            "Fear pushes from behind; desire pulls from ahead. "
            "Now project those forces forward into the probability field directly in front of the actor: "
            "eight hundred branching life paths across twenty years. "
            "Trading raw hours keeps most trajectories flat. "
            "Position yourself in a high-leverage stream amplified by agentic intelligence, "
            "and the probability distribution bends upward."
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

    # Video 1 (Pass 3): Pure HDR E8 + soft equations (0-6.5s) -> Rapid ~9.5s God's-Eye sequential unfold (6.5-18s: Cosmos blades -> Biosphere -> Civilization) -> Graceful continuous 3D Spiral Navigation (18-55s)
    t1 = round(durations["01-universe-cause-and-effect"] + 1.6, 2)
    d1 = scale_segs([6.5, 11.5, max(14.0, t1 - 18.0)], t1)
    p1 = lists_dir / "01-universe-cause-and-effect.txt"
    p1.write_text("\n".join([
        "@1080x1920",
        "set view=overview arrive=0 unfoldat=0.05 wait=2",
        f"s0 film={d1[0]}",
        f"s1 film={d1[1]} cue=0.1:unfold={max(8.5, d1[1] - 0.5):.2f}",
        f"s2 film={d1[2]} cue=0.1:spiralfly={max(10.0, d1[2] - 1.2):.2f}",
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

    # Video 3 (Pass 3): 3D Globe (0-14.5s) -> Smooth West-to-East Unwrap -> Wealth Spikes Rescale (14.5-22.5s) -> Geographic Company HQs + Root Links (22.5-34s) -> Live Assembly into Dependency Tree (34-43.5s) -> Clear NVIDIA/AI Tower (43.5-56.5s) -> AI Frontier Push (56.5-64.2s)
    t3 = round(durations["03-economic-topology-and-players"] + 1.6, 2)
    d = scale_segs([14.5, 8.0, 11.5, 9.5, 13.0, 7.7], t3)
    p3 = lists_dir / "03-economic-topology-and-players.txt"
    p3.write_text("\n".join([
        "@1080x1920",
        "set view=frontier lens=people spikes=0.02 globe=1,-24 x=0.35 y=2.15 z=-0.10 yaw=0 pitch=16 dist=10.4 wait=3",
        f"s0 film={d[0]} cue=0.1:globefly=1,5.0,10 cue=5.2:globefly=0,7.5,0 cue=5.2:view=frontier,7.5",
        f"s1 film={d[1]} cue=0.2:spikesfly=1,5.2 cue=0.4:fly={d[1]-1.0:.1f},turn:8,closer:0.94",
        f"s2 film={d[2]} cue=0.2:lens=power cue=0.3:hq=1 cue=3.4:assemble=0",
        f"s3 film={d[3]} cue=0.2:assemblefly=1,{max(5.5, d[3]-1.2):.1f}",
        f"s4 film={d[4]} cue=0.1:hq=0 cue=0.3:node=nvidia",
        f"s5 film={d[5]} cue=0.2:node=none cue=0.8:push=ai-work cue=1.0:pushtime=4",
    ]) + "\n", encoding="utf-8")
    paths.append((p3, t3))

    # Video 4 (Pass 3): Tree View -> Topology View -> Dive to ONE clean actor -> 5 Fear forces (rear skull base -> limbic brain) -> 5 Desire forces (frontal cortex -> outward) -> Probability Field in front of the actor
    t4 = round(durations["04-individual-mobility-and-agents"] + 1.6, 2)
    d = scale_segs([6.4, 7.2, 15.0, 13.4, 18.0], t4)
    p4 = lists_dir / "04-individual-mobility-and-agents.txt"
    p4.write_text("\n".join([
        "@1080x1920",
        "set view=frontier wait=1",
        "set2 mode=why wait=3.5",
        f"s0 film={d[0]} cue=0.8:modefly=where,{max(3.6, d[0]-1.2):.2f}",
        f"s1 film={d[1]} cue=0.2:fly=4.0,x:-1.85,y:0.25,z:0.15,yaw:-14,pitch:32,dist:2.2 cue=4.4:drivesclean=1 cue=4.4:drivesfocus=-0.10,4.55,-98,9 cue=4.5:person=school-teacher",
        f"s2 film={d[2]} cue=0.8:fearfly=1,3.2 cue=1.0:drivesfocus=-0.16,4.35,-96,8",
        f"s3 film={d[3]} cue=0.5:desirefly=1,3.2 cue=0.6:drivesfocus=0.02,4.85,-98,9",
        f"s4 film={d[4]} cue=0.4:door=future cue={max(6.5, d[4]*0.48):.2f}:output=made-once",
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
