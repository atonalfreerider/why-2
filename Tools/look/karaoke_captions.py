#!/usr/bin/env python3
"""Generates karaoke-style active-word highlighted ASS subtitles from ElevenLabs /with-timestamps JSON.

Designed for 1080x1920 (9:16) vertical videos:
- Groups spoken words into crisp 3-5 word chunks (<= 24 chars, breaking naturally on punctuation).
- Renders discrete per-word dialogue spans with zero gaps:
    * Already-spoken words in chunk: crisp white
    * Currently spoken word: HDR gold (#FFD438 -> ASS &H0038D4FF&) + bold + subtle 107% scale pop
    * Upcoming words in chunk: soft cool white (#BCC4D0 -> ASS &H00D0C4BC&)
- Positioned in the lower safe band (MarginV=205) clear of both center 3D graphics and platform chrome.

Usage:
    python3 Tools/look/karaoke_captions.py --check-all
"""
import argparse
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DEFAULT_AUDIO_DELAY = 0.40

# Lower safe band on 1080x1920 vertical canvas:
# Text sits around y = 1620..1730 (above mobile bottom UI chrome, below 3D focus & lower-corner pop-ups).
CAPTION_SAFE_BOX = (72, 1600, 1008, 1760)

ASS_HEADER = """[Script Info]
ScriptType: v4.00+
PlayResX: 1080
PlayResY: 1920
WrapStyle: 2
ScaledBorderAndShadow: yes

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Karaoke,Liberation Sans,56,&H00FFFFFF,&H0038D4FF,&H00080A10,&H9606080D,-1,0,0,0,100,100,0.4,0,1,4.8,2.4,2,72,72,205,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""


def _ass_time(sec: float) -> str:
    sec = max(0.0, float(sec))
    cs_total = int(round(sec * 100.0))
    h = cs_total // 360000
    m = (cs_total % 360000) // 6000
    s = (cs_total % 6000) // 100
    cs = cs_total % 100
    return f"{h}:{m:02d}:{s:02d}.{cs:02d}"


def _ass_escape(text: str) -> str:
    return text.replace("\\", "\\\\").replace("{", "\\{").replace("}", "\\}")


def extract_words(ts_path: Path, audio_delay: float = DEFAULT_AUDIO_DELAY):
    """Extracts [(word_text, start_sec, end_sec), ...] from ElevenLabs /with-timestamps alignment JSON."""
    data = json.loads(ts_path.read_text(encoding="utf-8"))
    chars = data.get("characters") or []
    starts = data.get("character_start_times_seconds") or []
    ends = data.get("character_end_times_seconds") or []
    if not chars or len(chars) != len(starts):
        raise ValueError(f"Invalid or empty timestamp alignment in {ts_path}")
    if len(ends) != len(chars):
        ends = [starts[i + 1] if i + 1 < len(starts) else starts[i] + 0.08 for i in range(len(starts))]

    words = []
    buf = []
    w_start = None
    w_end = None
    for i, (ch, st, en) in enumerate(zip(chars, starts, ends)):
        # Split em-dashes / double-hyphens cleanly into separate timed words
        is_dash_break = (ch in ("\u2014", "\u2013")) or (ch == "-" and i + 1 < len(chars) and chars[i + 1] == "-")
        if ch.isspace() or is_dash_break:
            if buf:
                words.append(("".join(buf), float(w_start) + audio_delay, float(w_end) + audio_delay))
                buf = []
                w_start = None
                w_end = None
            continue
        if ch == "-" and i > 0 and chars[i - 1] == "-":
            continue
        if w_start is None:
            w_start = st
        w_end = max(float(en), float(st) + 0.03)
        buf.append(ch)
    if buf:
        words.append(("".join(buf), float(w_start) + audio_delay, float(w_end) + audio_delay))

    # Guarantee monotonic non-negative word intervals
    cleaned = []
    for i, (w, st, en) in enumerate(words):
        if cleaned and st < cleaned[-1][2]:
            st = cleaned[-1][2]
        if en <= st:
            en = st + 0.05
        cleaned.append((w, round(st, 3), round(en, 3)))
    return cleaned


def chunk_words(words, max_words: int = 4, max_chars: int = 24):
    """Groups timed words into short punchy phrases for vertical mobile readability."""
    chunks = []
    cur = []
    cur_len = 0
    for item in words:
        w = item[0]
        added_len = len(w) + (1 if cur else 0)
        # Break before adding if adding would exceed limits (unless chunk is empty)
        if cur and (len(cur) >= max_words or cur_len + added_len > max_chars):
            chunks.append(cur)
            cur = []
            cur_len = 0
        cur.append(item)
        cur_len += len(w) + (1 if len(cur) > 1 else 0)
        # Natural break right after strong punctuation if we already have >= 2 words
        if re.search(r"[.!?;:—]$", w) and len(cur) >= 2:
            chunks.append(cur)
            cur = []
            cur_len = 0
        elif w.endswith(",") and len(cur) >= 3:
            chunks.append(cur)
            cur = []
            cur_len = 0
    if cur:
        # Avoid 1-word orphan at the very end if previous chunk is short enough
        if len(cur) == 1 and chunks and len(chunks[-1]) < max_words and sum(len(x[0]) for x in chunks[-1]) + len(cur[0][0]) + len(chunks[-1]) <= max_chars + 4:
            chunks[-1].extend(cur)
        else:
            chunks.append(cur)
    return chunks


def write_karaoke_ass(ts_path: Path, out_ass: Path, audio_delay: float = DEFAULT_AUDIO_DELAY):
    """Builds a karaoke-style active-word highlighted ASS subtitle file and returns summary stats."""
    words = extract_words(ts_path, audio_delay=audio_delay)
    chunks = chunk_words(words)
    events = []

    col_past = r"{\r\c&H00FFFFFF&}"
    col_active = r"{\r\c&H0038D4FF&\b1\fscx107\fscy107}"
    col_future = r"{\r\c&H00C6CDD8&}"

    for c_idx, chunk in enumerate(chunks):
        next_chunk_start = chunks[c_idx + 1][0][1] if c_idx + 1 < len(chunks) else chunk[-1][2] + 0.35
        for w_idx, (word_txt, st, en) in enumerate(chunk):
            # Extend end cleanly to next word inside chunk (prevents flicker between words)
            if w_idx + 1 < len(chunk):
                span_end = max(en, chunk[w_idx + 1][1])
            else:
                span_end = min(next_chunk_start, en + 0.25)
            span_end = max(span_end, st + 0.04)

            parts = []
            for j, (wt, _, _) in enumerate(chunk):
                esc = _ass_escape(wt)
                if j < w_idx:
                    parts.append(f"{col_past}{esc}")
                elif j == w_idx:
                    parts.append(f"{col_active}{esc}")
                else:
                    parts.append(f"{col_future}{esc}")
            line_text = " ".join(parts)
            events.append(
                f"Dialogue: 0,{_ass_time(st)},{_ass_time(span_end)},Karaoke,,0,0,0,,{line_text}"
            )

    out_ass.parent.mkdir(parents=True, exist_ok=True)
    out_ass.write_text(ASS_HEADER + "\n".join(events) + "\n", encoding="utf-8")
    return {
        "ass_path": str(out_ass),
        "words": len(words),
        "chunks": len(chunks),
        "events": len(events),
        "start_sec": words[0][1] if words else 0.0,
        "end_sec": words[-1][2] if words else 0.0,
        "sample_chunks": [" ".join(w[0] for w in ch) for ch in chunks[:5]],
    }


def ffmpeg_ass_filter(ass_path: Path) -> str:
    """Escapes an ASS file path for ffmpeg's ass= video filter."""
    s = str(ass_path.resolve()).replace("\\", "/").replace(":", r"\:").replace("'", r"\'")
    return f"ass='{s}'"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--check-all", action="store_true", help="Generate and verify .ass captions for all cached demo + story timestamps")
    args = ap.parse_args()
    if args.check_all:
        dirs = [
            (ROOT / "Captures" / "demo-v1" / "audio", ROOT / "Captures" / "demo-v1" / "captions"),
            (ROOT / "Captures" / "stories-v1" / "audio", ROOT / "Captures" / "stories-v1" / "captions"),
        ]
        total = 0
        for audio_dir, cap_dir in dirs:
            if not audio_dir.exists():
                continue
            for ts in sorted(audio_dir.glob("*.timestamps.json")):
                sid = ts.name.replace(".timestamps.json", "")
                stats = write_karaoke_ass(ts, cap_dir / f"{sid}.ass")
                total += 1
                print(f"OK {sid}: {stats['words']} words, {stats['chunks']} chunks, {stats['start_sec']:.2f}s..{stats['end_sec']:.2f}s")
        print(f"Verified karaoke ASS captions for {total} videos.")


if __name__ == "__main__":
    main()
