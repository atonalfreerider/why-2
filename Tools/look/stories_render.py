#!/usr/bin/env python3
"""Generates 4 compelling 60-second vertical (1080x1920, 30 fps) cause-and-effect story shorts
voiced in John V4 (ElevenLabs /with-timestamps), with zero HUD clutter (cleanhud=1, cleanlabels=1),
narration-synced HDR highlights, and sleek animated pop-up picture cards from Assets/Resources/Data/pictures/.

Usage:
    python3 Tools/look/stories_render.py --voice-only
    python3 Tools/look/stories_render.py --render
    python3 Tools/look/stories_render.py --render --only 05 06
"""
import argparse
import base64
import hashlib
import json
import os
import re
import subprocess
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))
import karaoke_captions  # noqa: E402

ROOT = HERE.parents[1]
PIC_DIR = ROOT / "Assets" / "Resources" / "Data" / "pictures"
OUT_DIR = ROOT / "Captures" / "stories-v1"
VOICE_ID = "7NoxJCAEPTXbnfIvyaF6"  # JohnV4
MODEL_ID = "eleven_multilingual_v2"
API_URL = f"https://api.elevenlabs.io/v1/text-to-speech/{VOICE_ID}/with-timestamps?output_format=mp3_44100_128"
KEY_FILE = Path.home() / ".secrets" / "api-keys" / "eleven-key.txt"
FONT_BOLD = "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
FONT_REG = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
RATE = 30
AUDIO_DELAY = 0.40

# Compact sleek picture-in-picture card dimensions (65% less area than 780x488 -> zero focal occlusion)
CARD_W = 456
CARD_H = 290
CARD_SHADOW_PAD = 22
CANVAS_W = 1080
CANVAS_H = 1920

# Safe unobstructed anchor zones on 1080x1920 vertical canvas.
# Bottom zones stay above y=1560 so they never collide with karaoke captions (y=1600..1760).
POPUP_ZONES = {
    "top-left":     (34, 78),
    "top-right":    (CANVAS_W - CARD_W - 34, 78),
    "top-center":   ((CANVAS_W - CARD_W) // 2, 78),
    "bottom-left":  (34, 1230),
    "bottom-right": (CANVAS_W - CARD_W - 34, 1230),
}

STORIES = [
    {
        "id": "05-cause-effect-asteroid-to-you",
        "title": "How One Rock Made You Possible",
        "narration": (
            "Sixty-six million years ago, a single ten-kilometer rock ended the dinosaurs—and triggered the exact chain of cause and effect that put you here. "
            "Rewind four and a half billion years to Early Earth. "
            "First, a Mars-sized world named Theia slammed into our young planet, forging the Moon—stabilizing Earth's axial tilt and driving ocean tides. "
            "Next, microscopic cyanobacteria learned to split water with sunlight, pumping oxygen into the seas until the entire planet rusted and unlocked complex animal energy. "
            "Then came the turn that changed everything. "
            "At Chicxulub, an asteroid struck Yucatan at twenty kilometers per second. "
            "Watch the tree of life pinch shut as every giant reptile vanishes overnight. "
            "In the ashes, tiny nocturnal mammals inherit an empty world. "
            "From those survivors came primates, upright footprints on the African savanna, expanding brains, and eight billion humans standing at the top of the stack today. "
            "Remove any link in that chain—and none of us exist."
        ),
    },
    {
        "id": "06-cause-effect-dunbar-150-to-modern-status",
        "title": "Why Your Brain Still Lives in a Village of 150",
        "narration": (
            "Why does losing status online feel like a mortal threat? "
            "Because your brain is still running a three-hundred-thousand-year-old village algorithm. "
            "Trace the cause back to early Homo sapiens. "
            "A genetic mutation called SRGAP2C doubled the connections in the human brain. "
            "While Neanderthals stayed trapped in kin bands of six to eight, our ancestors scaled language groups to one hundred and fifty—Dunbar's number—and outcompeted every rival on Earth. "
            "Now lock onto Dunbar's circles inside the causal node graph. "
            "At one hundred and fifty, physical grooming couldn't hold the tribe together—so gossip took over. "
            "In the ancestral dark, exile meant exposure, predators, and death. "
            "Now jump to the present. "
            "Behind your skull, the primal fear of isolation still drives directly into the limbic brain, while your frontal cortex reaches out for the collective. "
            "Modern social media hijacks that exact village circuit—turning global feeds into perceived tribal judgment, and fueling the status race for luxury, cities, and visibility."
        ),
    },
    {
        "id": "07-cause-effect-coal-to-silicon-chokepoint",
        "title": "From One Coal Engine to One Fragile Silicon Island",
        "narration": (
            "For ten thousand years, human wealth barely moved. "
            "Then one coal engine broke the biological energy ceiling—and wired all eight billion of us into one fragile silicon chokepoint. "
            "Look at humanity's footprint across history. "
            "Before eighteen hundred, every empire was capped by sunlight, crops, and muscle. "
            "Then Newcomen and Watt tapped buried coal. "
            "Cheap mechanical energy shattered the Malthusian trap, and world population exploded vertically into the modern era. "
            "Now open the industry dependency tree. "
            "In nineteen hundred, the deepest supply chain had barely six steps—farmers, coal, steel, and railways. "
            "Jump to today: fourteen interlocking layers peak at frontier artificial intelligence. "
            "Zoom into NVIDIA at the summit, and follow the red dependency roots straight down to TSMC in Taiwan—protected by an eleven-year manufacturing moat. "
            "Now pull Taiwan out of the graph. "
            "Within months, the shock cascades through chips, clouds, vehicles, and global markets. "
            "The higher civilization climbs, the narrower the choke points holding it up."
        ),
    },
    {
        "id": "08-cause-effect-entropy-to-life-and-wealth",
        "title": "The Hidden Law Connecting Stars, Cells, and Wealth",
        "narration": (
            "What do a burning star, a living cell, and a trillion-dollar company have in common? "
            "Every single one obeys the exact same thermodynamic rule. "
            "Start at the bottom of the three-dimensional causal node graph: entropy. "
            "Remove entropy, and over two hundred laws collapse with nothing left to stand on. "
            "Restore it, and the entire tower ignites—because the universe always runs downhill toward disorder. "
            "Now climb to Gibbs free energy. "
            "Local order can only survive by harvesting an energy gradient—sunlight hitting oceans, sparking the very first self-replicating cells. "
            "Zoom into the biosphere: life stacks into a competitive food chain, where each predator takes a ten-percent caloric shortcut from the layer beneath it. "
            "Now step into the modern economy. "
            "Wealth follows the exact same gradient physics. "
            "The ordinary wage path circles in a flat concentric orbit around a company hill—trading time inside someone else's system. "
            "The wealth climb breaks steeply upward when you build a new gradient of leverage, capturing value at scale."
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
    durations, ts_paths = {}, {}
    for s in STORIES:
        sid, text = s["id"], s["narration"]
        digest = hashlib.sha1(f"{VOICE_ID}|{MODEL_ID}|ts|{text}".encode("utf-8")).hexdigest()
        mp3 = audio_dir / f"{sid}.mp3"
        ts = audio_dir / f"{sid}.timestamps.json"
        need = not (mp3.exists() and ts.exists() and manifest.get(sid) == digest)
        if need and (not only or any(tok in sid for tok in only)):
            print(f"Voicing {sid} ({len(text.split())} words) via JohnV4 /with-timestamps...")
            synthesize_one(key, text, mp3, ts)
            manifest[sid] = digest
            manifest_p.write_text(json.dumps(manifest, indent=2), encoding="utf-8")
        if mp3.exists():
            dur = probe_duration(mp3)
            durations[sid] = dur
            ts_paths[sid] = ts
            print(f"  {sid}: {dur:.2f} s ({len(text.split())} words)")
    return durations, ts_paths


def find_picture(pic_id: str) -> Path:
    for ext in (".jpg", ".png", ".jpeg"):
        p = PIC_DIR / f"{pic_id}{ext}"
        if p.exists():
            return p
    raise FileNotFoundError(f"Picture not found in {PIC_DIR}: {pic_id}")


def popup_rect(zone: str):
    """Returns (x, y, w, h) of the visible card body on the 1080x1920 vertical canvas."""
    if zone not in POPUP_ZONES:
        raise ValueError(f"Unknown pop-up zone '{zone}'. Expected one of {sorted(POPUP_ZONES)}")
    x, y = POPUP_ZONES[zone]
    return (x, y, CARD_W, CARD_H)


def make_popup_card(pic_id: str, caption: str, out_png: Path, accent=(235, 198, 122)):
    """Renders a compact, dark-glass museum PiP pop-up card (456x290) sized to never occlude highlighted 3D subjects."""
    pad_shadow = CARD_SHADOW_PAD
    cw, ch = CARD_W, CARD_H
    iw, ih = cw - 20, 224
    canvas = Image.new("RGBA", (cw + 2 * pad_shadow, ch + 2 * pad_shadow), (0, 0, 0, 0))

    # Soft outer shadow
    shadow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle([pad_shadow, pad_shadow + 6, pad_shadow + cw, pad_shadow + ch + 6], radius=18, fill=(0, 0, 0, 175))
    shadow = shadow.filter(ImageFilter.GaussianBlur(10))
    canvas.alpha_composite(shadow)

    # Dark glass card body + crisp subtle accent border
    card = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    cd = ImageDraw.Draw(card)
    cd.rounded_rectangle([0, 0, cw - 1, ch - 1], radius=18, fill=(10, 12, 18, 226), outline=(accent[0], accent[1], accent[2], 185), width=2)

    # Center-cropped image fitted cleanly inside rounded inner frame
    src = Image.open(find_picture(pic_id)).convert("RGB")
    scale = max(iw / src.width, ih / src.height)
    nw, nh = max(iw, int(round(src.width * scale))), max(ih, int(round(src.height * scale)))
    src = src.resize((nw, nh), Image.LANCZOS)
    x0, y0 = (nw - iw) // 2, (nh - ih) // 2
    crop = src.crop((x0, y0, x0 + iw, y0 + ih)).convert("RGBA")

    mask = Image.new("L", (iw, ih), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, iw - 1, ih - 1], radius=11, fill=255)
    card.paste(crop, (10, 10), mask)

    # Crisp centered caption along the bottom strip (auto-scales slightly if long)
    font_path = FONT_BOLD if Path(FONT_BOLD).exists() else FONT_REG
    fsize = 20
    font = ImageFont.truetype(font_path, fsize)
    while fsize > 15:
        bbox = cd.textbbox((0, 0), caption, font=font)
        if bbox[2] - bbox[0] <= cw - 24:
            break
        fsize -= 1
        font = ImageFont.truetype(font_path, fsize)
    bbox = cd.textbbox((0, 0), caption, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    tx = (cw - tw) // 2
    ty = 10 + ih + (ch - (10 + ih) - th) // 2 - 2
    cd.text((tx, ty), caption, font=font, fill=(244, 245, 250, 255))

    canvas.alpha_composite(card, (pad_shadow, pad_shadow))
    out_png.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(out_png)
    return out_png


def seg_cues(t_start, seg_dur, items):
    out = []
    for t_abs, cue in items:
        rel = round(t_abs - t_start, 2)
        if 0.0 <= rel < seg_dur - 0.15:
            out.append(f"cue={rel:.2f}:{cue}")
    return " ".join(out)


def build_jobs(durations, ts_paths, only=None):
    lists_dir = OUT_DIR / "lists"
    lists_dir.mkdir(parents=True, exist_ok=True)
    jobs = []  # (sid, parts: [(scene, path)], popups: [(t0, t1, pic_id, caption, y_pos)])
    xf = 0.60

    # ------------------------------------------------------------------ STORY 05: Asteroid to You
    sid5 = "05-cause-effect-asteroid-to-you"
    if sid5 in durations:
        t5 = round(durations[sid5] + 1.8, 2)
        ts5 = ts_paths[sid5]
        t_earth = word_time(ts5, "Rewind four", 8.5)
        t_theia = word_time(ts5, "Theia", 12.0)
        t_tides = word_time(ts5, "ocean tides", 17.5)
        t_cyano = word_time(ts5, "cyanobacteria", 20.5)
        t_rust = word_time(ts5, "planet rusted", 25.0)
        t_chicx = word_time(ts5, "Chicxulub", 31.5)
        t_pinch = word_time(ts5, "tree of life pinch", 35.5)
        t_mamm = word_time(ts5, "nocturnal mammals", 40.0)
        t_hom = word_time(ts5, "primates", 44.0)
        t_foot = word_time(ts5, "footprints", 46.5)
        t_stack = word_time(ts5, "eight billion", 50.0)

        cues5 = seg_cues(0.0, t5, [
            (0.2, "glow=Chicxulub|Asteroid|K-Pg,5.5"),
            (t_earth - 0.4, "view=earth,2.0"),
            (t_theia, "glow=Theia|Moon|Earth,5.5"),
            (t_cyano - 0.5, "view=life,2.4"),
            (t_cyano, "glow=Cyanobacteria|Oxygen|Life|Eukaryotes,6.0"),
            (t_chicx - 0.8, "view=kpg,2.2"),
            (t_chicx, "glow=Chicxulub|Asteroid|Mammals,7.5"),
            (t_mamm, "view=mammals,2.4"),
            (t_hom - 0.6, "view=hominins,2.2"),
            (t_hom, "glow=Homo|Primates|Hominins,5.5"),
            (t_stack - 0.8, "view=footprint,2.4"),
            (t_stack, "glow=People|Biomass|Earth,6.5"),
        ])
        p5 = lists_dir / f"{sid5}.txt"
        p5.write_text("\n".join([
            "@1080x1920",
            "set view=kpg arrive=0 cleanhud=1 cleanlabels=1 wait=2.5",
            f"s0 film={t5:.2f} {cues5}",
        ]) + "\n", encoding="utf-8")
        # Each pop-up is placed in a frame-verified dead-space zone clear of highlighted 3D subjects & labels:
        # (t0, t1, pic_id, caption, zone, focal_box=(x0, y0, x1, y1))
        popups5 = [
            (0.8, min(t_earth - 0.5, 6.2), "chicxulub-impact-painting", "Chicxulub Impact — 66M Years Ago", "bottom-right", (120, 140, 880, 920)),
            (t_theia, t_tides - 0.2, "moon-impact", "Theia Collides With Proto-Earth", "bottom-right", (180, 220, 880, 980)),
            (t_tides, t_cyano - 0.4, "moon-tides", "Lunar Tides & Axial Stability", "bottom-right", (180, 220, 880, 980)),
            (t_cyano, t_rust - 0.2, "anabaena-cyanobacteria", "Cyanobacteria Splitting Water", "top-left", (120, 740, 1020, 1780)),
            (t_rust, t_chicx - 0.6, "banded-iron-dales-gorge", "Great Oxidation — Oceans Rust", "top-left", (120, 740, 1020, 1780)),
            (t_chicx, t_mamm - 0.3, "chicxulub-crater-relief", "Buried Chicxulub Crater, Yucatan", "bottom-right", (120, 140, 880, 920)),
            (t_mamm, t_hom - 0.3, "eomaia-fossil", "Eomaia — Mammals Inherit Earth", "top-right", (80, 440, 980, 1220)),
            (t_foot, t_stack - 0.5, "hominins-laetoli", "Laetoli Footprints — 3.66M Years Ago", "top-left", (80, 460, 1040, 1280)),
        ]
        jobs.append((sid5, [("why", p5)], popups5))

    # ------------------------------------------------------------------ STORY 06: Dunbar 150 to Modern Status
    sid6 = "06-cause-effect-dunbar-150-to-modern-status"
    if sid6 in durations:
        t6 = round(durations[sid6] + 1.8, 2)
        ts6 = ts_paths[sid6]
        t_srgap = word_time(ts6, "SRGAP2C", 11.5)
        t_neand = word_time(ts6, "Neanderthals", 16.0)
        t_dunbar = word_time(ts6, "lock onto Dunbar", 25.0)
        t_gossip = word_time(ts6, "gossip", 31.0)
        t_present = word_time(ts6, "jump to the present", 39.5)
        t_iso = word_time(ts6, "isolation", 43.0)
        t_coll = word_time(ts6, "collective", 47.5)
        t_social = word_time(ts6, "social media", 51.0)

        # Part A: Hominins -> Prehistory -> 3D Cause Graph (Dunbar's circles)
        # Part B: Clean Actor 5 Fears & 5 Desires highlighting Isolation + Collective
        dur_a = round(t_present + xf, 2)
        dur_b = round(t6 - t_present, 2)

        cues6a = seg_cues(0.0, dur_a, [
            (0.2, "glow=Homo|sapiens|Neanderthal,5.0"),
            (t_neand - 0.6, "view=prehistory,2.2"),
            (t_neand, "glow=Africa|Europe|Asia|150,5.5"),
            (t_dunbar - 1.6, "view=overview,1.2"),
            (t_dunbar - 0.5, "gfly=1"),
            (t_dunbar + 0.6, "gfocus=circles-of-friends,0.30,14"),
            (t_dunbar + 0.8, "glow=Circles|Dunbar|150|Gossip,8.5"),
            (t_gossip, "glow=Gossip|exile|Circles,6.5"),
        ])
        p6a = lists_dir / f"{sid6}-partA.txt"
        p6a.write_text("\n".join([
            "@1080x1920",
            "set view=hominins arrive=0 cleanhud=1 cleanlabels=1 gcard=0 wait=2.5",
            f"s0 film={dur_a:.2f} {cues6a}",
        ]) + "\n", encoding="utf-8")

        cues6b = seg_cues(t_present, dur_b, [
            (t_present + 0.2, "fearfly=1,2.6"),
            (t_iso - 0.2, "glow=Isolation|Limbic,4.2"),
            (t_coll - 1.4, "desirefly=1,2.6"),
            (t_coll - 0.2, "glow=Collective|Frontal,4.0"),
            (t_social - 0.2, "glow=Isolation|Collective|Status,7.0"),
        ])
        p6b = lists_dir / f"{sid6}-partB.txt"
        p6b.write_text("\n".join([
            "@1080x1920",
            "set view=frontier wait=1",
            "set2 mode=why cleanhud=1 cleanlabels=1 drivesclean=1 drivesfocus=-0.10,4.55,-98,9 person=school-teacher wait=2.5",
            f"s0 film={dur_b:.2f} {cues6b}",
        ]) + "\n", encoding="utf-8")

        popups6 = [
            (t_srgap, t_neand - 0.3, "sapiens-jebel-irhoud", "Homo sapiens — Doubled Synapses", "top-left", (60, 450, 1040, 1340)),
            (t_neand, t_dunbar - 1.8, "ooa-neanderthal-skull", "Kin Bands (6–8) vs Tribes (150)", "top-right", (40, 460, 920, 1620)),
            (t_gossip, t_present - 0.5, "primates-chimps-grooming", "Gossip Replaced Grooming at 150", "top-right", (20, 120, 520, 1580)),
            (t_social, min(t6 - 1.0, t_social + 6.5), "earth-at-night-2012", "Global Feeds Hijack Village Circuit", "top-center", (40, 960, 1040, 1660)),
        ]
        jobs.append((sid6, [("why", p6a), ("why", p6b)], popups6))

    # ------------------------------------------------------------------ STORY 07: Coal Engine to Silicon Chokepoint
    sid7 = "07-cause-effect-coal-to-silicon-chokepoint"
    if sid7 in durations:
        t7 = round(durations[sid7] + 1.8, 2)
        ts7 = ts_paths[sid7]
        t_before = word_time(ts7, "Before eighteen", 13.5)
        t_watt = word_time(ts7, "Newcomen", 18.0)
        t_pop = word_time(ts7, "population exploded", 23.0)
        t_tree = word_time(ts7, "industry dependency tree", 27.5)
        t_1900 = word_time(ts7, "nineteen hundred", 30.0)
        t_today = word_time(ts7, "Jump to today", 35.5)
        t_nv = word_time(ts7, "Zoom into NVIDIA", 40.0)
        t_tsmc = word_time(ts7, "TSMC", 43.5)
        t_moat = word_time(ts7, "eleven-year", 45.5)
        t_stop = word_time(ts7, "pull Taiwan", 48.5)

        dur_a = round(t_tree + xf, 2)
        dur_b = round(t7 - t_tree, 2)

        cues7a = seg_cues(0.0, dur_a, [
            (0.2, "glow=People|Biomass|Minerals,5.0"),
            (t_before, "glow=Livestock|Crops|Minerals,4.5"),
            (t_watt - 0.3, "view=civilizations,2.2"),
            (t_pop - 0.3, "view=modern,2.2"),
            (t_pop, "glow=United_States|Britain|China|Europe,5.5"),
        ])
        p7a = lists_dir / f"{sid7}-partA.txt"
        p7a.write_text("\n".join([
            "@1080x1920",
            "set view=footprint arrive=0 cleanhud=1 cleanlabels=1 wait=2.5",
            f"s0 film={dur_a:.2f} {cues7a}",
        ]) + "\n", encoding="utf-8")

        cues7b = seg_cues(t_tree, dur_b, [
            (t_1900, "glow=Railways|Coal|Farmers|Standard_Oil,4.5"),
            (t_today - 0.4, "year=2026"),
            (t_today, "glow=NVIDIA|Clouds|Electricity,4.0"),
            (t_nv - 0.2, "node=nvidia"),
            (t_nv + 0.1, "nodezoom=nvidia,3.2,1.5"),
            (t_nv + 0.1, "glow=NVIDIA,3.2"),
            (t_tsmc - 0.2, "nodezoom=tsmc,3.0,1.4"),
            (t_tsmc, "glow=TSMC,3.0"),
            (t_moat, "node=none"),
            (t_moat + 0.1, "moat=tsmc"),
            (t_moat + 0.2, "glow=TSMC,3.0"),
            (t_stop - 0.2, "moat=none"),
            (t_stop, "stop=TWN"),
            (t_stop + 0.1, "month=6"),
            (t_stop + 0.3, "glow=TSMC|NVIDIA|ASML|Taiwan,8.0"),
        ])
        p7b = lists_dir / f"{sid7}-partB.txt"
        p7b.write_text("\n".join([
            "@1080x1920",
            "set view=frontier wait=1",
            "set2 mode=why year=1900 cleanhud=1 cleanlabels=1 wait=2.5",
            f"s0 film={dur_b:.2f} {cues7b}",
        ]) + "\n", encoding="utf-8")

        popups7 = [
            (t_before, t_watt - 0.3, "agri-emmer-wheat", "10,000 Years Capped by Crops", "top-left", (40, 410, 1040, 1540)),
            (t_watt, t_pop - 0.3, "watt-type-beam-engine", "Coal & Steam Break Energy Ceiling", "top-left", (520, 520, 1060, 1620)),
            (t_pop, t_tree - 0.3, "explosion-population-curve", "Population Explodes After 1800", "top-left", (540, 460, 1060, 1620)),
            (t_stop + 1.5, min(t7 - 1.2, t_stop + 6.5), "earth-at-night-2012", "8B People on One Silicon Island", "top-center", (80, 760, 1000, 1740)),
        ]
        jobs.append((sid7, [("why", p7a), ("why", p7b)], popups7))

    # ------------------------------------------------------------------ STORY 08: Entropy to Life and Wealth
    sid8 = "08-cause-effect-entropy-to-life-and-wealth"
    if sid8 in durations:
        t8 = round(durations[sid8] + 1.8, 2)
        ts8 = ts_paths[sid8]
        t_ent = word_time(ts8, "entropy", 10.5)
        t_rem = word_time(ts8, "Remove entropy", 12.5)
        t_res = word_time(ts8, "Restore it", 17.5)
        t_gibbs = word_time(ts8, "Gibbs free energy", 22.5)
        t_bio = word_time(ts8, "Zoom into the biosphere", 31.0)
        t_econ = word_time(ts8, "modern economy", 39.5)
        t_wage = word_time(ts8, "wage path", 45.0)
        t_climb = word_time(ts8, "wealth climb", 51.5)

        dur_a = round(t_bio + xf, 2)
        dur_b = round(t_econ - t_bio + xf, 2)
        dur_c = round(t8 - t_econ, 2)

        cues8a = seg_cues(0.0, dur_a, [
            (0.3, "gfly=1"),
            (t_ent - 0.6, "gfocus=entropy,0.34,14"),
            (t_ent, "glow=Entropy,6.0"),
            (t_rem, "gwithout=1"),
            (t_res, "gwithout=0"),
            (t_gibbs - 0.5, "gfocus=gibbs,0.32,-14"),
            (t_gibbs, "glow=Gibbs|Free_energy,7.0"),
        ])
        p8a = lists_dir / f"{sid8}-partA.txt"
        p8a.write_text("\n".join([
            "@1080x1920",
            "set view=overview arrive=0 cleanhud=1 cleanlabels=1 gcard=0 wait=2.5",
            f"s0 film={dur_a:.2f} {cues8a}",
        ]) + "\n", encoding="utf-8")

        cues8b = seg_cues(t_bio, dur_b, [
            (t_bio + 0.2, "glow=Animals|Vertebrates|Mammals|Predator,6.5"),
        ])
        p8b = lists_dir / f"{sid8}-partB.txt"
        p8b.write_text("\n".join([
            "@1080x1920",
            "set view=complex_life arrive=0 cleanhud=1 cleanlabels=1 wait=2.5",
            f"s0 film={dur_b:.2f} {cues8b}",
        ]) + "\n", encoding="utf-8")

        cues8c = seg_cues(t_econ, dur_c, [
            (t_econ + 0.3, "fearfly=1,2.0"),
            (t_econ + 0.6, "desirefly=1,2.0"),
            (t_wage - 1.0, "door=future"),
            (t_wage - 0.6, "pathsfly=1,2.4"),
            (t_wage, "glow=Wage|Company_hill,4.5"),
            (t_climb - 0.3, "output=made-once"),
            (t_climb, "glow=Wealth_climb|entrepreneurial,6.5"),
        ])
        p8c = lists_dir / f"{sid8}-partC.txt"
        p8c.write_text("\n".join([
            "@1080x1920",
            "set view=frontier wait=1",
            "set2 mode=why cleanhud=1 cleanlabels=1 drivesclean=1 drivesfocus=-0.10,4.55,-98,9 person=school-teacher wait=2.5",
            f"s0 film={dur_c:.2f} {cues8c}",
        ]) + "\n", encoding="utf-8")

        popups8 = [
            (t_ent, t_res - 0.3, "crab-nebula-hubble", "Entropy — Energy Runs Downhill", "top-right", (120, 380, 560, 1460)),
            (t_gibbs, t_gibbs + 3.8, "sun-planets-sun", "Solar Gradient Fuels Local Order", "top-left", (500, 440, 980, 1460)),
            (t_gibbs + 4.0, t_bio - 0.4, "paleoarchean-stromatolite", "Stromatolites Harvest Free Energy", "top-left", (500, 440, 980, 1460)),
            (t_bio + 0.5, t_econ - 0.5, "cheetah-impala", "Food Chain — 10% Caloric Shortcut", "top-right", (40, 740, 880, 1860)),
            (t_climb + 0.5, min(t8 - 1.0, t_climb + 5.5), "shenzhen-futian-skyline", "New Gradients Compound Wealth", "top-center", (40, 960, 1040, 1660)),
        ]
        jobs.append((sid8, [("why", p8a), ("why", p8b), ("why", p8c)], popups8))

    if only:
        jobs = [j for j in jobs if any(tok in j[0] for tok in only)]
    return jobs


def stitch_parts(part_mp4s, out_mp4: Path, xf=0.60):
    if len(part_mp4s) == 1:
        subprocess.run(["cp", str(part_mp4s[0]), str(out_mp4)], check=True)
        return
    # Chain ffmpeg xfade sequentially across 2 or 3 parts
    cur = part_mp4s[0]
    for i in range(1, len(part_mp4s)):
        nxt = part_mp4s[i]
        target = out_mp4 if i == len(part_mp4s) - 1 else out_mp4.with_name(f"{out_mp4.stem}_step{i}.mp4")
        dur = probe_duration(cur)
        offset = max(0.3, round(dur - xf, 2))
        subprocess.run([
            "ffmpeg", "-v", "error", "-y",
            "-i", str(cur), "-i", str(nxt),
            "-filter_complex", f"[0:v][1:v]xfade=transition=fade:duration={xf:.2f}:offset={offset}[v]",
            "-map", "[v]", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", "-r", str(RATE),
            str(target),
        ], check=True)
        cur = target


def composite_popups_and_mux(silent_mp4: Path, audio_mp3: Path, ts_json: Path, popups, cards_dir: Path, captions_dir: Path, final_mp4: Path):
    cmd = ["ffmpeg", "-v", "error", "-y", "-i", str(silent_mp4), "-i", str(audio_mp3)]
    valid_popups = []
    for idx, item in enumerate(popups):
        t0, t1, pic_id, caption, zone = item[:5]
        if t1 - t0 < 0.8:
            continue
        card_png = cards_dir / f"{final_mp4.stem}_card_{idx}_{pic_id}.png"
        make_popup_card(pic_id, caption, card_png)
        x, y, _, _ = popup_rect(zone)
        # Offset by shadow padding so the visible card body lands at exact (x, y)
        ox = max(0, x - CARD_SHADOW_PAD)
        oy = max(0, y - CARD_SHADOW_PAD)
        valid_popups.append((t0, t1, card_png, ox, oy))
        cmd.extend(["-loop", "1", "-t", f"{t1 + 0.5:.2f}", "-i", str(card_png)])

    ass_path = captions_dir / f"{final_mp4.stem}.ass"
    karaoke_captions.write_karaoke_ass(ts_json, ass_path, audio_delay=AUDIO_DELAY)

    filters = []
    v_cur = "[0:v]"
    for idx, (t0, t1, _, ox, oy) in enumerate(valid_popups):
        inp = idx + 2
        fade_d = 0.28
        fade_out_t = max(t0 + fade_d, t1 - fade_d)
        c_lbl = f"[c{idx}]"
        v_nxt = f"[v{idx}]"
        filters.append(
            f"[{inp}:v]format=rgba,"
            f"fade=t=in:st={t0:.2f}:d={fade_d:.2f}:alpha=1,"
            f"fade=t=out:st={fade_out_t:.2f}:d={fade_d:.2f}:alpha=1{c_lbl}"
        )
        filters.append(
            f"{v_cur}{c_lbl}overlay={ox}:{oy}:eof_action=pass:enable='between(t,{t0:.2f},{t1:.2f})'{v_nxt}"
        )
        v_cur = v_nxt

    # Burn karaoke-style active-word highlighted captions in the lower safe band
    v_cap = "[vcap]"
    filters.append(f"{v_cur}{karaoke_captions.ffmpeg_ass_filter(ass_path)}{v_cap}")
    v_cur = v_cap

    filters.append(
        f"[1:a]adelay={int(AUDIO_DELAY * 1000)}|{int(AUDIO_DELAY * 1000)},"
        f"loudnorm=I=-16:TP=-1.5:LRA=11,apad=pad_dur=3[aout]"
    )
    cmd.extend([
        "-filter_complex", ";".join(filters),
        "-map", v_cur, "-map", "[aout]",
        "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", "-r", str(RATE),
        "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart",
        str(final_mp4),
    ])
    subprocess.run(cmd, check=True)


def make_strip(mp4: Path, out_png: Path):
    dur = probe_duration(mp4)
    step = max(2.0, round(dur / 12.0, 2))
    subprocess.run([
        "ffmpeg", "-v", "error", "-y", "-i", str(mp4),
        "-vf", f"fps=1/{step:.2f},scale=360:-1,drawtext=fontsize=20:fontcolor=yellow:box=1:boxcolor=black@0.75:x=8:y=8:text='%{{pts\\:hms}}',tile=6x2",
        "-frames:v", "1", str(out_png),
    ], check=True)


def prepare_assets_only(jobs, ts_paths):
    """Generates compact non-overlapping pop-up cards + karaoke ASS captions without re-rendering any video."""
    cards_dir = OUT_DIR / "cards"
    cards_dir.mkdir(parents=True, exist_ok=True)
    captions_dir = OUT_DIR / "captions"
    captions_dir.mkdir(parents=True, exist_ok=True)
    for sid, _, popups in jobs:
        stats = karaoke_captions.write_karaoke_ass(ts_paths[sid], captions_dir / f"{sid}.ass", audio_delay=AUDIO_DELAY)
        for idx, item in enumerate(popups):
            t0, t1, pic_id, caption, zone = item[:5]
            if t1 - t0 < 0.8:
                continue
            make_popup_card(pic_id, caption, cards_dir / f"{sid}_card_{idx}_{pic_id}.png")
        print(f"DRY-RUN READY {sid}: {len(popups)} compact PiP cards + karaoke ASS ({stats['words']} words, {stats['chunks']} chunks)")


def render_all(durations, jobs, ts_paths, mux_only=False):
    silent_dir = OUT_DIR / "silent"
    silent_dir.mkdir(parents=True, exist_ok=True)
    cards_dir = OUT_DIR / "cards"
    cards_dir.mkdir(parents=True, exist_ok=True)
    captions_dir = OUT_DIR / "captions"
    captions_dir.mkdir(parents=True, exist_ok=True)
    audio_dir = OUT_DIR / "audio"
    preview_dir = OUT_DIR / "previews"
    preview_dir.mkdir(parents=True, exist_ok=True)

    if not mux_only:
        for scene in ("why", "economy"):
            scene_lists = [str(p) for _, parts, _ in jobs for sc, p in parts if sc == scene]
            if not scene_lists:
                continue
            cmd = [sys.executable, str(HERE / "film.py")] + scene_lists + ["--scene", scene, "--out", str(silent_dir)]
            print(f"Rendering {len(scene_lists)} vertical 1080x1920 film part(s) in scene '{scene}'...")
            subprocess.run(cmd, check=True)

    for sid, parts, popups in jobs:
        part_mp4s = [silent_dir / f"{p.stem}.mp4" for _, p in parts]
        stitched = silent_dir / f"{sid}_stitched.mp4"
        if not mux_only or not stitched.exists():
            stitch_parts(part_mp4s, stitched, xf=0.60)
        final_mp4 = OUT_DIR / f"{sid}.mp4"
        composite_popups_and_mux(stitched, audio_dir / f"{sid}.mp3", ts_paths[sid], popups, cards_dir, captions_dir, final_mp4)
        make_strip(final_mp4, preview_dir / f"{sid}-strip.png")
        mb = final_mp4.stat().st_size / (1024 * 1024)
        print(f"FINAL: {final_mp4.name} | {probe_duration(final_mp4):.2f} s | {mb:.1f} MB | {len(popups)} pop-ups + karaoke captions")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--voice-only", action="store_true")
    ap.add_argument("--dry-run-assets", action="store_true", help="Build compact PiP cards + karaoke ASS files without re-recording video")
    ap.add_argument("--render", action="store_true")
    ap.add_argument("--mux-only", action="store_true")
    ap.add_argument("--only", nargs="*", default=None)
    args = ap.parse_args()

    durations, ts_paths = voice_all(args.only)
    jobs = build_jobs(durations, ts_paths, args.only)
    if args.dry_run_assets:
        prepare_assets_only(jobs, ts_paths)
        return
    if args.voice_only or (not args.render and not args.mux_only):
        print("Voicing complete. Run with --render or --mux-only to render and mux vertical stories.")
        return
    render_all(durations, jobs, ts_paths, mux_only=args.mux_only)


if __name__ == "__main__":
    main()
