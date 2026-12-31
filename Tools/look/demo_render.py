#!/usr/bin/env python3
"""Builds the 4-part 60-second vertical (1080x1920) product demo videos for why-2 (Pass 4).

1. Synthesizes each narration script via ElevenLabs /with-timestamps (JohnV4, key in ~/.secrets/api-keys/eleven-key.txt),
   capturing exact character/word start timestamps so every visual cue, icon pop-up, close-up zoom, and HDR label glow
   fires at the exact moment John speaks the word.
2. Uses cleanhud=1 + cleanlabels=1 across all 4 videos (zero UI chrome clutter; only 3D structure + glowing relevant labels).
3. Renders silent 30 fps 1080x1920 frames via Builds/Look/why.x86_64 (Tools/look/film.py), including Economy-scene opening
   for Video 4 spliced seamlessly with ffmpeg xfade into the clean actor drives & company-hill trajectory stage.
4. Muxes loudness-normalized JohnV4 audio (-16 LUFS) + clean 1080x1920 H.264 MP4s into Captures/demo-v1/.

Usage:
    python3 Tools/look/demo_render.py --voice-only
    python3 Tools/look/demo_render.py --render
    python3 Tools/look/demo_render.py --render --only 01 03
"""
import argparse
import base64
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))
import karaoke_captions  # noqa: E402

ROOT = HERE.parents[1]
OUT_DIR = ROOT / "Captures" / "demo-v1"
VOICE_ID = "7NoxJCAEPTXbnfIvyaF6"  # JohnV4 (natural cloned voice)
MODEL_ID = "eleven_multilingual_v2"
API_URL = f"https://api.elevenlabs.io/v1/text-to-speech/{VOICE_ID}/with-timestamps?output_format=mp3_44100_128"
KEY_FILE = Path.home() / ".secrets" / "api-keys" / "eleven-key.txt"
RATE = 30
AUDIO_DELAY = 0.40  # matches ffmpeg adelay=400|400

SCRIPTS = [
    {
        "id": "01-universe-cause-and-effect",
        "title": "Part 1 — Cause and Effect From the Big Bang to the Earth-Biosphere-Human Stack",
        "narration": (
            "Begin at the Big Bang: E8 glowing in pure darkness as the fundamental laws of physics sprout outward. "
            "Watch thirteen point eight billion years unfold from a God's-eye view—cosmic scales fanning out, "
            "the emerald biosphere igniting, and humanity emerging. "
            "Now glide along the spiral arm of time. "
            "First the Milky Way gathers out of gravity and dark matter. "
            "Then our solar system ignites inside a collapsing nebula. "
            "Then Earth coalesces, and chemistry crosses the threshold into life. "
            "Dive straight down into the biosphere layer and watch the tree of life sprout branch after branch, "
            "evolving competitive food chains, mammals, and primates. "
            "Out of that tree rises human civilization, stretching west to east and flaring exponentially "
            "as world population explodes into the modern era. "
            "Pull back on today's living stack: eight billion people on top, the global biosphere at its current biomass beneath us, "
            "and the physical Earth supporting everything below."
        ),
    },
    {
        "id": "02-3d-causal-node-graph",
        "title": "Part 2 — Close-Up 3D Causal Node Graph and Prediction",
        "narration": (
            "Now strip away the timeline and reduce thirteen point eight billion years into a three-dimensional causal node graph. "
            "Every glowing node is an empirical law, biological drive, or human mechanism. "
            "Fly in close to entropy: remove this foundational law, and watch the entire tower of structure above it lose support. "
            "Restore it, and every causal connection snaps back with light. "
            "Now fly over to Gibbs free energy, the glowing bridge connecting raw chemistry to self-replicating life. "
            "Climb into the human layer and lock onto Dunbar's circles, where tribal bands of one hundred and fifty "
            "wire gossip, status, and cognitive bias across every connected node. "
            "At the summit sit four decision-making players: the individual person, the firm, the state, and autonomous AI swarms. "
            "When you map the real cause-and-effect connections, you can perturb the graph and forecast what happens next."
        ),
    },
    {
        "id": "03-economic-topology-and-players",
        "title": "Part 3 — True Earth to Economic Power Cartogram, Sub-Surface Supply & Semiconductor Stack",
        "narration": (
            "Now examine where wealth and power actually live on Earth. "
            "Start with the true geography of our planet as a three-dimensional globe. "
            "First, smoothly flatten the globe west to east into its true geographic proportions. "
            "Now rescale the world map from empty geography to combined economic power and populated density—"
            "shrinking vast uninhabited deserts and tundra while elevating the dense hubs where wealth truly concentrates. "
            "Look beneath the surface: glowing global supply-chain dependencies run underneath the map, "
            "wiring together the world's critical industrial choke points. "
            "Now lift those companies directly into the three-dimensional dependency tree, keeping every root link intact. "
            "Here is the semiconductor AI stack. "
            "Zoom in on NVIDIA at the center of AI compute. "
            "Beneath it sit TSMC fabricating the silicon, ASML building the lithography machines, and SK hynix supplying memory. "
            "Above it stand Microsoft and the global cloud fleets pushing the frontier forward."
        ),
    },
    {
        "id": "04-individual-mobility-and-agents",
        "title": "Part 4 — Economic Landscape, Original 5+5 Drives & Wage Orbit vs Wealth Climb",
        "narration": (
            "Now step directly onto the economic landscape topology—the real peaks and valleys of company hills, "
            "supply-chain position, global wealth, and the rivers of capital flowing between them. "
            "Drop down to one individual actor inside this landscape. "
            "Strip away the noise and two opposing rivers govern every choice. "
            "Behind the skull, five primal fears—starvation, isolation, murder, exposure, and childless—"
            "drive directly into the rear base of the skull, pushing on the limbic brain. "
            "In front, the frontal cortex lights up, sending five primal desires extending outward: "
            "food, collective, law, shelter, and sex. "
            "Project those forces forward into the probability field ahead. "
            "The standard wage path circles in a flat concentric orbit around a company hill—steady, bounded, never escaping the contour. "
            "The wealth climb path breaks out steeply upward through entrepreneurial leverage and agentic scale, "
            "bending the probability distribution dramatically higher."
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


def synthesize_one(key: str, text: str, out_mp3: Path, out_ts: Path):
    body = {
        "text": text,
        "model_id": MODEL_ID,
        "voice_settings": {"stability": 0.48, "similarity_boost": 0.80, "style": 0.15, "use_speaker_boost": True},
    }
    req = urllib.request.Request(
        API_URL,
        data=json.dumps(body).encode("utf-8"),
        headers={"xi-api-key": key, "Content-Type": "application/json", "Accept": "application/json"},
        method="POST",
    )
    for attempt in range(4):
        try:
            with urllib.request.urlopen(req, timeout=180) as resp:
                payload = json.loads(resp.read().decode("utf-8"))
            audio_b64 = payload.get("audio_base64")
            if not audio_b64:
                raise RuntimeError("ElevenLabs /with-timestamps returned no audio_base64")
            out_mp3.write_bytes(base64.b64decode(audio_b64))
            align = payload.get("normalized_alignment") or payload.get("alignment") or {}
            out_ts.write_text(json.dumps(align), encoding="utf-8")
            return
        except urllib.error.HTTPError as e:
            detail = e.read().decode("utf-8", "replace")[:240]
            if e.code in (429, 500, 502, 503, 504) and attempt < 3:
                time.sleep(3 * (2 ** attempt))
                continue
            raise RuntimeError(f"ElevenLabs HTTP {e.code}: {detail}") from None


def word_time(ts_path: Path, phrase: str, fallback: float) -> float:
    """Returns exact video timestamp (including AUDIO_DELAY) when `phrase` begins in the spoken narration."""
    if not ts_path.exists():
        return fallback
    data = json.loads(ts_path.read_text(encoding="utf-8"))
    chars = data.get("characters") or []
    starts = data.get("character_start_times_seconds") or []
    if not chars or len(chars) != len(starts):
        return fallback
    full = "".join(chars).lower()
    target = phrase.lower()
    idx = full.find(target)
    if idx < 0:
        # fallback: strip punctuation/hyphens
        clean_full = re.sub(r"[^a-z0-9 ]+", " ", full)
        clean_target = re.sub(r"[^a-z0-9 ]+", " ", target)
        idx = clean_full.find(clean_target)
    if idx < 0 or idx >= len(starts):
        return fallback
    return round(float(starts[idx]) + AUDIO_DELAY, 2)


def voice_all(only=None):
    audio_dir = OUT_DIR / "audio"
    audio_dir.mkdir(parents=True, exist_ok=True)
    manifest_p = audio_dir / "manifest.json"
    manifest = json.loads(manifest_p.read_text(encoding="utf-8")) if manifest_p.exists() else {}
    key = read_key()
    durations = {}
    ts_paths = {}
    for s in SCRIPTS:
        sid, text = s["id"], s["narration"]
        digest = hashlib.sha1(f"{VOICE_ID}|{MODEL_ID}|ts|{text}".encode("utf-8")).hexdigest()
        mp3 = audio_dir / f"{sid}.mp3"
        ts = audio_dir / f"{sid}.timestamps.json"
        need = not (mp3.exists() and ts.exists() and manifest.get(sid) == digest)
        if need and (not only or any(tok in sid for tok in only)):
            print(f"Voicing {sid} ({len(text.split())} words, {len(text)} chars) via /with-timestamps...")
            synthesize_one(key, text, mp3, ts)
            manifest[sid] = digest
            manifest_p.write_text(json.dumps(manifest, indent=2), encoding="utf-8")
        if mp3.exists():
            dur = probe_duration(mp3)
            durations[sid] = dur
            ts_paths[sid] = ts
            print(f"  {sid}: {dur:.2f} s ({len(text.split())} words)")
    return durations, ts_paths


def seg_cues(t_start, seg_dur, items):
    """Formats absolute video-time cues (t_abs, cue_str) relative to segment start `t_start`."""
    out = []
    for t_abs, cue in items:
        rel = round(t_abs - t_start, 2)
        if 0.0 <= rel < seg_dur - 0.15:
            out.append(f"cue={rel:.2f}:{cue}")
    return " ".join(out)


def build_film_lists(durations, ts_paths, only=None):
    lists_dir = OUT_DIR / "lists"
    lists_dir.mkdir(parents=True, exist_ok=True)
    jobs = []  # list of (sid, scene_list_pairs) where each pair is (scene, list_path)

    # ------------------------------------------------------------------ VIDEO 1
    sid1 = "01-universe-cause-and-effect"
    if sid1 in durations:
        t1 = round(durations[sid1] + 1.8, 2)
        ts1 = ts_paths[sid1]
        t_unfold = max(4.2, word_time(ts1, "unfold", 5.8) - 0.8)
        t_spiral = max(t_unfold + 8.5, word_time(ts1, "spiral arm", 15.0) - 0.4)
        t_milky = word_time(ts1, "Milky Way", t_spiral + 2.5)
        t_solar = word_time(ts1, "solar system", t_spiral + 7.5)
        t_earth = word_time(ts1, "Then Earth", t_spiral + 12.0)
        t_bio = word_time(ts1, "biosphere layer", t_spiral + 17.0)
        t_civ = word_time(ts1, "human civilization", t_spiral + 26.0)
        t_stack = max(t_civ + 7.0, word_time(ts1, "living stack", t1 - 11.5) - 0.6)
        t_stack = min(t_stack, t1 - 8.0)

        d_e8 = round(t_unfold, 2)
        d_unfold = round(t_spiral - t_unfold, 2)
        d_spiral = round(t_stack - t_spiral, 2)
        d_stack = round(t1 - t_stack, 2)

        spiral_cues = seg_cues(t_spiral, d_spiral, [
            (t_spiral + 0.1, f"spiralfly={max(10.0, d_spiral - 0.6):.2f}"),
            (t_milky, "popicon=galaxy"),
            (t_milky, "glow=Milky_Way|Galaxy,4.5"),
            (t_solar, "popicon=solar"),
            (t_solar, "glow=Solar_System|Sun,4.5"),
            (t_earth, "popicon=earth"),
            (t_earth, "glow=Earth,4.5"),
            (t_bio, "popicon=none"),
            (t_bio, "glow=Life|Animals|Vertebrates|Mammals,6.0"),
            (t_civ, "glow=Civilization|China|Europe|India|America,6.0"),
        ])
        stack_cues = seg_cues(t_stack, d_stack, [
            (t_stack + 0.1, "view=footprint,2.8"),
            (t_stack + 1.4, "glow=People|Human|Population,3.5"),
            (t_stack + 4.2, "glow=Biomass|Biosphere|Life|Crops|Livestock,3.5"),
            (t_stack + 6.8, "glow=Earth|Matter|Rock|Land,3.5"),
        ])

        p1 = lists_dir / f"{sid1}.txt"
        p1.write_text("\n".join([
            "@1080x1920",
            "set view=overview arrive=0 cleanhud=1 cleanlabels=1 wait=1.5",
            "set2 unfoldat=0.01 wait=0.5",
            f"s0 film={d_e8:.2f} cue=0.2:unfold={max(11.0, d_e8 + d_unfold):.2f}",
            f"s1 film={d_unfold:.2f}",
            f"s2 film={d_spiral:.2f} {spiral_cues}",
            f"s3 film={d_stack:.2f} {stack_cues}",
        ]) + "\n", encoding="utf-8")
        jobs.append((sid1, [("why", p1)]))

    # ------------------------------------------------------------------ VIDEO 2
    sid2 = "02-3d-causal-node-graph"
    if sid2 in durations:
        t2 = round(durations[sid2] + 1.8, 2)
        ts2 = ts_paths[sid2]
        t_ent = word_time(ts2, "entropy", 12.0)
        t_rem = word_time(ts2, "remove", t_ent + 2.2)
        t_res = word_time(ts2, "Restore", t_rem + 4.2)
        t_gibbs = word_time(ts2, "Gibbs", t_res + 4.0)
        t_dunbar = word_time(ts2, "Dunbar", t_gibbs + 7.0)
        t_players = word_time(ts2, "four decision", t_dunbar + 9.0)
        t_firm = word_time(ts2, "the firm", t_players + 4.2)
        t_state = word_time(ts2, "the state", t_firm + 1.8)
        t_swarm = word_time(ts2, "swarms", t_state + 1.8)
        t_end = max(t_swarm + 2.5, word_time(ts2, "perturb", t2 - 6.5))

        cues2 = seg_cues(0.0, t2, [
            (0.4, "gfly=0.5"),
            (4.8, "gfly=1"),
            (t_ent - 0.5, "gfocus=entropy,0.34,14"),
            (t_ent, "glow=Entropy,5.5"),
            (t_rem, "gwithout=1"),
            (t_res, "gwithout=0"),
            (t_gibbs - 0.5, "gfocus=gibbs,0.32,-14"),
            (t_gibbs, "glow=Gibbs|Free_energy,5.5"),
            (t_dunbar - 0.5, "gfocus=circles-of-friends,0.32,16"),
            (t_dunbar, "glow=Dunbar|150|circles,6.0"),
            (t_players - 0.5, "gfocus=person,0.36,-10"),
            (t_players + 1.5, "glow=Person,3.0"),
            (t_firm, "gfocus=firm,0.36,8"),
            (t_firm, "glow=Firm,2.5"),
            (t_state, "gfocus=state,0.36,-8"),
            (t_state, "glow=State,2.5"),
            (t_swarm, "gfocus=swarm,0.36,12"),
            (t_swarm, "glow=Swarm|AI,3.0"),
            (t_end, "gfocus=none"),
            (t_end, "glow=clear"),
        ])
        p2 = lists_dir / f"{sid2}.txt"
        p2.write_text("\n".join([
            "@1080x1920",
            "set view=overview arrive=0 cleanhud=1 cleanlabels=1 gcard=0 wait=3.5",
            f"s0 film={t2:.2f} {cues2}",
        ]) + "\n", encoding="utf-8")
        jobs.append((sid2, [("why", p2)]))

    # ------------------------------------------------------------------ VIDEO 3
    sid3 = "03-economic-topology-and-players"
    if sid3 in durations:
        t3 = round(durations[sid3] + 1.8, 2)
        ts3 = ts_paths[sid3]
        t_flat = word_time(ts3, "flatten", 8.5)
        t_rescale = word_time(ts3, "rescale", 14.5)
        t_beneath = word_time(ts3, "beneath the surface", 25.0)
        t_lift = word_time(ts3, "lift those companies", 33.5)
        t_stack = word_time(ts3, "semiconductor AI stack", 41.0)
        t_nv = word_time(ts3, "NVIDIA", 44.5)
        t_tsmc = word_time(ts3, "TSMC", 48.0)
        t_asml = word_time(ts3, "ASML", 50.5)
        t_hynix = word_time(ts3, "SK hynix", 53.0)
        t_msft = word_time(ts3, "Microsoft", 56.0)

        cues3 = seg_cues(0.0, t3, [
            # Start on True Geographic Earth Globe (geoscale=1, globe=1, spikes=0.02)
            (0.2, "globefly=1,4.5,14"),
            # Animation 1: Smoothly flatten true-geography globe West-to-East
            (t_flat - 0.3, f"globefly=0,{max(3.6, t_rescale - t_flat - 0.5):.2f},0"),
            (t_flat - 0.3, f"view=frontier,{max(3.6, t_rescale - t_flat - 0.5):.2f}"),
            # Animation 2: Rescale from empty geography -> combined economic power + populated density + wealth spikes!
            (t_rescale - 0.2, f"geofly=0,{max(4.2, t_beneath - t_rescale - 1.5):.2f}"),
            (t_rescale + 0.6, f"spikesfly=1,{max(4.2, t_beneath - t_rescale - 1.8):.2f}"),
            (t_rescale + 1.5, "glow=United_States|European|China,5.0"),
            # Sub-surface supply-chain dependencies UNDERNEATH the map (assemble=0 curves below terrain)
            (t_beneath - 0.3, "lens=power"),
            (t_beneath - 0.2, "hq=1"),
            (t_beneath, "assemble=0"),
            (t_beneath, "fly=3.0,pitch:44,closer:0.92"),
            (t_beneath + 0.5, "glow=NVIDIA|TSMC|ASML|Samsung,5.0"),
            # Live assembly into the 3D Dependency Tree keeping all root links intact
            (t_lift - 0.2, f"assemblefly=1,{max(4.8, t_stack - t_lift - 0.3):.2f}"),
            # Full Semiconductor / NVIDIA stack overview first
            (t_stack - 0.2, "hq=0"),
            (t_stack, "node=nvidia"),
            (t_stack, "glow=NVIDIA|TSMC|ASML,3.5"),
            # Close-up zoom onto each player right as spoken!
            (t_nv, "nodezoom=nvidia,3.2,1.6"),
            (t_nv, "glow=NVIDIA,3.2"),
            (t_tsmc, "nodezoom=tsmc,3.0,1.5"),
            (t_tsmc, "glow=TSMC,2.8"),
            (t_asml, "nodezoom=asml,3.0,1.5"),
            (t_asml, "glow=ASML,2.8"),
            (t_hynix, "nodezoom=sk-hynix,3.0,1.5"),
            (t_hynix, "glow=SK_hynix|hynix,2.8"),
            (t_msft, "nodezoom=microsoft,3.6,1.8"),
            (t_msft, "glow=Microsoft|Meta|servers,4.0"),
        ])
        p3 = lists_dir / f"{sid3}.txt"
        p3.write_text("\n".join([
            "@1080x1920",
            "set view=frontier cleanhud=1 cleanlabels=1 lens=people geoscale=1 spikes=0.02 globe=1,-22 x=0.35 y=2.15 z=-0.10 yaw=0 pitch=16 dist=10.4 wait=3",
            f"s0 film={t3:.2f} {cues3}",
        ]) + "\n", encoding="utf-8")
        jobs.append((sid3, [("why", p3)]))

    # ------------------------------------------------------------------ VIDEO 4
    # Part A (Economy scene): Company hills, peaks & valleys, global wealth & spending rivers!
    # Part B (Why scene): Clean single actor -> exact original 5 Fears & 5 Desires -> Concentric Wage Orbit vs Steep Wealth Climb!
    sid4 = "04-individual-mobility-and-agents"
    if sid4 in durations:
        t4 = round(durations[sid4] + 1.8, 2)
        ts4 = ts_paths[sid4]
        t_actor = max(7.5, word_time(ts4, "Drop down to one", 10.5) - 0.3)
        t_fears = word_time(ts4, "five primal fears", t_actor + 6.0)
        t_starve = word_time(ts4, "starvation", t_fears + 1.2)
        t_iso = word_time(ts4, "isolation", t_starve + 0.8)
        t_murd = word_time(ts4, "murder", t_iso + 0.8)
        t_exp = word_time(ts4, "exposure", t_murd + 0.8)
        t_child = word_time(ts4, "childless", t_exp + 0.8)
        t_limbic = word_time(ts4, "limbic brain", t_child + 2.0)

        t_desires = word_time(ts4, "frontal cortex", t_limbic + 2.5)
        t_food = word_time(ts4, "food", t_desires + 2.8)
        t_coll = word_time(ts4, "collective", t_food + 0.7)
        t_law = word_time(ts4, "law", t_coll + 0.7)
        t_shelt = word_time(ts4, "shelter", t_law + 0.7)
        t_sex = word_time(ts4, "sex", t_shelt + 0.7)

        t_prob = word_time(ts4, "probability field", t_sex + 2.0)
        t_wage = word_time(ts4, "wage path", t_prob + 3.0)
        t_climb = word_time(ts4, "wealth climb", t_wage + 6.0)

        # Overlap 0.8s for smooth ffmpeg xfade between Economy scene (Part A) and Actor stage (Part B)
        xfade = 0.80
        dur_a = round(t_actor + xfade, 2)
        dur_b = round(t4 - t_actor, 2)

        p4a = lists_dir / f"{sid4}-partA-economy.txt"
        p4a.write_text("\n".join([
            "@1080x1920",
            "set view=landscape cleanhud=1 cleanlabels=1 wait=2.5",
            f"s0 film={dur_a:.2f} cue={max(1.5, dur_a * 0.42):.2f}:view=rivers cue={max(2.5, dur_a * 0.72):.2f}:view=capture",
        ]) + "\n", encoding="utf-8")

        cues4b = seg_cues(t_actor, dur_b, [
            (t_fears - 0.6, "fearfly=1,3.2"),
            (t_fears - 0.4, "drivesfocus=-0.16,4.35,-96,8"),
            (t_starve, "glow=Starvation,1.5"),
            (t_iso, "glow=Isolation,1.5"),
            (t_murd, "glow=Murder,1.5"),
            (t_exp, "glow=Exposure,1.5"),
            (t_child, "glow=Childless,1.5"),
            (t_limbic, "glow=Limbic,2.5"),
            (t_desires - 0.4, "desirefly=1,3.2"),
            (t_desires - 0.2, "drivesfocus=0.02,4.85,-98,9"),
            (t_desires, "glow=Frontal,2.0"),
            (t_food, "glow=Food,1.4"),
            (t_coll, "glow=Collective,1.4"),
            (t_law, "glow=Law,1.4"),
            (t_shelt, "glow=Shelter,1.4"),
            (t_sex, "glow=Sex,1.8"),
            (t_prob - 0.4, "glow=clear"),
            (t_prob - 0.2, "door=future"),
            (t_wage - 0.4, "pathsfly=1,2.6"),
            (t_wage, "glow=Wage|Company_hill,4.5"),
            (t_climb - 0.3, "output=made-once"),
            (t_climb, "glow=Wealth_climb|entrepreneurial,6.0"),
        ])
        p4b = lists_dir / f"{sid4}-partB-actor.txt"
        p4b.write_text("\n".join([
            "@1080x1920",
            "set view=frontier wait=1",
            "set2 mode=why cleanhud=1 cleanlabels=1 drivesclean=1 drivesfocus=-0.10,4.55,-98,9 person=school-teacher wait=2.5",
            f"s0 film={dur_b:.2f} {cues4b}",
        ]) + "\n", encoding="utf-8")
        jobs.append((sid4, [("economy", p4a), ("why", p4b)]))

    if only:
        jobs = [(sid, parts) for sid, parts in jobs if any(tok in sid for tok in only)]
    return jobs


def prepare_captions_only(jobs, ts_paths):
    """Builds karaoke-style active-word highlighted ASS subtitles for all demo videos without re-recording."""
    captions_dir = OUT_DIR / "captions"
    captions_dir.mkdir(parents=True, exist_ok=True)
    for sid, _ in jobs:
        stats = karaoke_captions.write_karaoke_ass(ts_paths[sid], captions_dir / f"{sid}.ass", audio_delay=AUDIO_DELAY)
        print(f"DRY-RUN READY {sid}: karaoke ASS ({stats['words']} words, {stats['chunks']} chunks)")


def render_and_mux(durations, jobs, ts_paths, mux_only=False):
    silent_dir = OUT_DIR / "silent"
    silent_dir.mkdir(parents=True, exist_ok=True)
    audio_dir = OUT_DIR / "audio"
    captions_dir = OUT_DIR / "captions"
    captions_dir.mkdir(parents=True, exist_ok=True)
    preview_dir = OUT_DIR / "previews"
    preview_dir.mkdir(parents=True, exist_ok=True)

    # Batch by scene to minimize Unity player startups
    if not mux_only:
        for scene in ("why", "economy"):
            scene_lists = [str(p) for _, parts in jobs for sc, p in parts if sc == scene]
            if not scene_lists:
                continue
            cmd = [sys.executable, str(HERE / "film.py")] + scene_lists + ["--scene", scene, "--out", str(silent_dir)]
            print(f"Rendering {len(scene_lists)} vertical 1080x1920 film(s) in scene '{scene}' via Tools/look/film.py ...")
            subprocess.run(cmd, check=True)

    for sid, parts in jobs:
        if len(parts) == 1:
            silent_mp4 = silent_dir / f"{parts[0][1].stem}.mp4"
        else:
            # Smooth 0.8s cross-dissolve between Part A (Economy landscape) and Part B (Actor stage)
            part_a = silent_dir / f"{parts[0][1].stem}.mp4"
            part_b = silent_dir / f"{parts[1][1].stem}.mp4"
            silent_mp4 = silent_dir / f"{sid}.mp4"
            if not mux_only or not silent_mp4.exists():
                dur_a = probe_duration(part_a)
                offset = max(0.5, round(dur_a - 0.80, 2))
                subprocess.run([
                    "ffmpeg", "-v", "error", "-y",
                    "-i", str(part_a), "-i", str(part_b),
                    "-filter_complex", f"[0:v][1:v]xfade=transition=fade:duration=0.80:offset={offset}[v]",
                    "-map", "[v]", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", "-r", str(RATE),
                    str(silent_mp4),
                ], check=True)

        raw_mp3 = audio_dir / f"{sid}.mp3"
        final_mp4 = OUT_DIR / f"{sid}.mp4"
        if not silent_mp4.exists():
            raise RuntimeError(f"Missing rendered silent video: {silent_mp4}")

        ass_path = captions_dir / f"{sid}.ass"
        karaoke_captions.write_karaoke_ass(ts_paths[sid], ass_path, audio_delay=AUDIO_DELAY)

        subprocess.run([
            "ffmpeg", "-v", "error", "-y",
            "-i", str(silent_mp4),
            "-i", str(raw_mp3),
            "-filter_complex", (
                f"[0:v]{karaoke_captions.ffmpeg_ass_filter(ass_path)}[vout];"
                f"[1:a]adelay={int(AUDIO_DELAY * 1000)}|{int(AUDIO_DELAY * 1000)},loudnorm=I=-16:TP=-1.5:LRA=11,apad=pad_dur=3[aout]"
            ),
            "-map", "[vout]", "-map", "[aout]",
            "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", "-r", str(RATE),
            "-c:a", "aac", "-b:a", "192k", "-ar", "44100",
            "-shortest",
            "-movflags", "+faststart",
            str(final_mp4),
        ], check=True)
        vdur = probe_duration(final_mp4)
        mb = final_mp4.stat().st_size / 1e6
        print(f"FINAL: {final_mp4.name} | {vdur:.2f} s | {mb:.1f} MB | karaoke captions")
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
    ap.add_argument("--dry-run-assets", action="store_true", help="Generate karaoke ASS subtitles without re-recording video")
    ap.add_argument("--render", action="store_true")
    ap.add_argument("--mux-only", action="store_true", help="Re-mux existing silent renders with karaoke captions without re-running Unity")
    ap.add_argument("--only", nargs="+", help="Substrings of video IDs to process (e.g. 01 03)")
    args = ap.parse_args()
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    durations, ts_paths = voice_all(only=args.only)
    jobs = build_film_lists(durations, ts_paths, only=args.only)
    if args.dry_run_assets:
        prepare_captions_only(jobs, ts_paths)
        return
    if args.render or args.mux_only:
        render_and_mux(durations, jobs, ts_paths, mux_only=args.mux_only)


if __name__ == "__main__":
    main()
