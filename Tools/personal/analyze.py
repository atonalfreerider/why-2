#!/usr/bin/env python3
"""
Standardized Personal Life-Story Analyzer for why-2 (Assets/Scenes/Personal.unity). Nothing leaves this computer unless you say --ask-jev.

Any individual can point this script at a local folder containing:
  - Narrated life-story transcripts (*.txt, *.md) — punctuation errors from voice transcription are cleaned automatically
  - Optional Google Calendar export (*.ics)
  - Optional Instagram network analysis folder (ig-analysis/{summary.json, first_degree.csv, second_degree.csv, threads.csv})
  - Optional structured seed/blueprint JSON (--blueprint PATH)

Only with --ask-jev does anything leave this computer: the life chapters, the projects and the decisions as they are written, with age,
place, skills, finances, reach and motives, go to TypeSafe Jev (System One, via Tools/jev.py), an AI service, which scores:
  1. Life chapters (economic impact, agency/autonomy, fulfillment, causal role)
  2. Candidate economic rivers / projects (2026-2027 cash viability, Pareto upside, autonomy fit, friction, verdict)
  3. 2026-2027 strategic decisions (priority score, value-capture vs. happiness balance)
  4. Overall motive archetype & fame-vs-happiness calibration

PRIVACY:
  Sends nothing anywhere unless --ask-jev is given. By default writes ONLY to ~/.why-personal/profile.json (outside Git) and optionally
  copies to gitignored LocalPersonal/profile.json. Never writes personal data into Assets/Resources/.
  Use --sample to regenerate the purely fictional tracked demo profile (Assets/Resources/Data/personal/sample-profile.json).

Usage:
  python3 Tools/personal/analyze.py --input /path/to/my-folder --out ~/.why-personal/profile.json
  python3 Tools/personal/analyze.py --input /path/to/my-folder --ask-jev      (sends what is named above)
  python3 Tools/personal/analyze.py --sample
"""
import argparse
import collections
import csv
import datetime
import glob
import json
import math
import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
SOCIAL_PEOPLE = os.path.join(ROOT, "Assets", "Resources", "Data", "social", "people.json")
ACTOR_PRIORS = os.path.join(ROOT, "Assets", "Resources", "Data", "economy", "actor-priors.json")
SAMPLE_OUT = os.path.join(ROOT, "Assets", "Resources", "Data", "personal", "sample-profile.json")

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import jev  # noqa: E402

SCHEMA_VERSION = "1.0"

# --------------------------------------------------------------------------------------------------- Jev questions

CHAPTER_QUESTIONS = {
    "causal_role": {
        "type": "choice",
        "instructions": "Classify the primary causal role of `chapter` in this individual's life trajectory toward economic mobility, agency, and fulfillment.",
        "criteria": {
            "foundation": "Builds durable skills, credentials, identity, or worldview that later chapters depend on.",
            "breakthrough": "Creates major upward leverage, capital, recognition, or a uniquely valuable asset.",
            "network_asset": "Primarily expands high-trust relationships, collaborators, or social reach.",
            "pivot": "Redirects the actor from one industry, geography, or life model toward another.",
            "trap_or_drag": "Consumes years, capital, or autonomy with poor risk-adjusted return or entangling obligation."
        }
    },
    "economic_leverage": {
        "type": "score",
        "instructions": "How much durable upward economic leverage (wealth, marketable skill, or reusable IP) did `chapter` generate?",
        "criteria": [
            "Negative or zero: drained resources or created lingering debt/obligation.",
            "Low: modest subsistence or experience without durable economic moat.",
            "Moderate: meaningful skill or network gain, not yet monetized.",
            "High: created substantial capital, elite capability, or a strong revenue asset.",
            "Transformative: major wealth creation or breakout career inflection."
        ]
    },
    "fulfillment_signal": {
        "type": "score",
        "instructions": "Based on `chapter`, how strongly did this chapter support intrinsic happiness, autonomy, and personal meaning?",
        "criteria": [
            "Severely draining: chronic stress, conflict, or loss of autonomy.",
            "Strained: notable frustration or misalignment despite effort.",
            "Mixed: clear positives offset by heavy trade-offs.",
            "Fulfilling: meaningful work, creative flow, or strong personal alignment.",
            "Peak fulfillment: deep purpose, freedom, and high vitality."
        ]
    }
}

RIVER_QUESTIONS = {
    "verdict": {
        "type": "choice",
        "instructions": "Given `actor` and the 2026-2027 US/global AI economy (`macro`), what strategic verdict should apply to candidate economic river `river`?",
        "criteria": {
            "prioritize_now": "Top near-term cashflow + asymmetric upside channel; commit primary focus immediately.",
            "build_as_option": "Keep alive as a low-burn asymmetric option or secondary funnel while another river funds runway.",
            "monetize_with_partner": "Viable mainly by pairing with an aligned distributor, co-founder, or domain anchor.",
            "cap_downside_exit": "Do not sink fresh uncompensated time/capital; negotiate an exit, cap obligation, or protect floor.",
            "defer_or_hobby": "Enjoy for personal fulfillment or defer until independent cashflow is secured."
        }
    },
    "cash_viability_2026_2027": {
        "type": "score",
        "instructions": "How likely is `river` to produce reliable recurring monthly cashflow for `actor` within 3 to 12 months in the 2026-2027 economy?",
        "criteria": [
            "Very unlikely: speculative, binary, or requires years of unpaid buildup.",
            "Low: small or sporadic revenue unlikely to cover core living expenses.",
            "Moderate: realistic partial income stream ($1K-$4K/mo) with focused execution.",
            "High: strong product-market fit capable of funding full monthly autonomy ($5K-$15K+/mo).",
            "Very high: immediate, high-margin demand with proven buyer willingness to pay."
        ]
    },
    "pareto_upside": {
        "type": "score",
        "instructions": "How large is the multi-year asymmetric wealth / Pareto value-capture ceiling of `river` in 2026-2027?",
        "criteria": [
            "Capped linear: strictly tied to hours worked or small niche ceiling.",
            "Modest: comfortable lifestyle income, low equity multiple.",
            "Solid: meaningful business equity or six-figure annual profit potential.",
            "High: scalable software, media, or IP with multi-million dollar equity upside.",
            "Breakout Pareto: global category-defining technology or platform scale."
        ]
    },
    "autonomy_fit": {
        "type": "score",
        "instructions": "How well does `river` support `actor`'s desire for geographic freedom, time sovereignty, and low entangling obligation?",
        "criteria": [
            "Trapping: heavy investor/boss/location obligations and high stress.",
            "Restrictive: demands fixed location or constant high-friction coordination.",
            "Manageable: some client/partner commitments, mostly flexible.",
            "High autonomy: digital/portable revenue supporting global travel and self-direction.",
            "Peak sovereignty: automated/scalable income with full location and schedule freedom."
        ]
    }
}

DECISION_QUESTIONS = {
    "priority_score": {
        "type": "score",
        "instructions": "In the late-2026 / 2027 macro environment (`macro`), how high-leverage is `decision` for maximizing `actor`'s combined value capture, happiness, and autonomy?",
        "criteria": [
            "Low priority or counterproductive.",
            "Minor incremental benefit.",
            "Useful supporting move once core runway is secured.",
            "High-impact move that directly unlocks cashflow, freedom, or wellbeing.",
            "Critical bottleneck breaker: highest-leverage action to execute immediately."
        ]
    },
    "happiness_alignment": {
        "type": "score",
        "instructions": "How strongly does `decision` improve `actor`'s long-term personal happiness, health, and freedom (not just money)?",
        "criteria": [
            "Erodes wellbeing or autonomy.",
            "Neutral to slightly stressful short-term trade-off.",
            "Balanced: modest wellbeing lift alongside financial pragmatism.",
            "Strongly positive: reduces fear/obligation and expands life enjoyment.",
            "Transformative: aligns daily craft, vitality, social circle, and financial independence."
        ]
    }
}

# --------------------------------------------------------------------------------------------------- Parsers

def clean_transcript(text):
    """Normalizes voice-transcribed notes with broken punctuation into clean readable prose."""
    text = re.sub(r"^\d{2}:\d{2}\s*[•\-].*$", "", text, flags=re.M)
    text = re.sub(r"\s+", " ", text).strip()
    # Collapse spurious '? ' or '. ' inserted mid-clause by voice STT before lowercase continuations
    text = re.sub(r"([.?])\s+([a-z])", r", \2", text)
    return text


def parse_ics(ics_path):
    """Extracts yearly event density, top themes, and locations from a Google Calendar .ics export."""
    if not ics_path or not os.path.exists(ics_path):
        return []
    raw = open(ics_path, encoding="utf-8", errors="replace").read()
    raw = re.sub(r"\r?\n[ \t]", "", raw)
    events = re.findall(r"BEGIN:VEVENT(.*?)END:VEVENT", raw, re.S)

    theme_patterns = {
        "Education": r"\b(university|college|class|lecture|exam|course|study|seminar|workshop|degree)\b",
        "Career & Tech": r"\b(startup|investor|pitch|demo|software|product|engineering|ai|code|meeting|client|office|founder)\b",
        "Media & Creative": r"\b(film|movie|video|shoot|script|edit|studio|media|podcast|design|press|stage)\b",
        "Travel & Global": r"\b(flight|airport|hotel|airbnb|travel|trip|train|conference|abroad|international)\b",
        "Social & Community": r"\b(dance|social|party|dinner|meetup|festival|club|friends|community|date)\b",
        "Music & Arts": r"\b(piano|music|concert|rehearse|song|gallery|theater|art|practice)\b",
        "Health & Fitness": r"\b(gym|run|workout|doctor|dentist|health|lab|fitness|yoga|sport|therapy)\b",
    }

    by_year = collections.defaultdict(lambda: {"count": 0, "themes": collections.Counter(), "locs": collections.Counter(), "travel": 0})
    for ev in events:
        m_dt = re.search(r"DTSTART[^:]*:(\d{4})(\d{2})(\d{2})", ev)
        if not m_dt:
            continue
        yr = int(m_dt.group(1))
        if not (1980 <= yr <= 2030):
            continue
        m_sum = re.search(r"SUMMARY[^:]*:(.*)", ev)
        m_loc = re.search(r"LOCATION[^:]*:(.*)", ev)
        s = m_sum.group(1).strip() if m_sum else ""
        loc = m_loc.group(1).strip() if m_loc else ""
        blob = (s + " " + loc).lower()
        row = by_year[yr]
        row["count"] += 1
        for tname, pat in theme_patterns.items():
            if re.search(pat, blob, re.I):
                row["themes"][tname] += 1
                if tname == "Travel & Global":
                    row["travel"] += 1
        if loc and not loc.startswith("http") and len(loc) < 60:
            city = loc.split(",")[0].strip()
            if len(city) >= 3 and not re.match(r"^[A-Z]\d{3}$", city):
                row["locs"][city] += 1

    out = []
    for yr in sorted(by_year):
        r = by_year[yr]
        if r["count"] < 3:
            continue
        out.append({
            "year": yr,
            "eventCount": r["count"],
            "topThemes": [k for k, _ in r["themes"].most_common(3)],
            "topLocations": [k for k, _ in r["locs"].most_common(3)],
            "travelIntensity": round(min(1.0, r["travel"] / max(10.0, r["count"] * 0.25)), 2),
        })
    return out


def parse_instagram(ig_dir):
    """Parses ig-analysis/{summary.json, first_degree.csv, second_degree.csv, threads.csv} and cross-matches global fame cloud."""
    if not ig_dir or not os.path.isdir(ig_dir):
        return None
    summary_p = os.path.join(ig_dir, "summary.json")
    summary = json.load(open(summary_p, encoding="utf-8")) if os.path.exists(summary_p) else {}
    followers = int(summary.get("followers_known", 0))

    # Load global fame cloud (Assets/Resources/Data/social/people.json) for exact relative percentile & bridge matching
    cloud_handles = {}
    cloud_fols = []
    if os.path.exists(SOCIAL_PEOPLE):
        sp = json.load(open(SOCIAL_PEOPLE, encoding="utf-8"))
        for idx, p in enumerate(sp.get("people", [])):
            fol = float(p.get("fol") or 0)
            cloud_fols.append(fol)
            h = (p.get("handle") or "").lower().lstrip("@")
            if h:
                cloud_handles[h] = (idx, p.get("name", h), fol, p.get("region", ""))

    # Relative fame percentile vs global social cloud (and general population)
    cloud_fols.sort()
    below = sum(1 for v in cloud_fols if v <= followers)
    cloud_pct = round(below / max(1, len(cloud_fols)), 4)

    bridges = []
    top_ties = []
    f1_path = os.path.join(ig_dir, "first_degree.csv")
    if os.path.exists(f1_path):
        with open(f1_path, encoding="utf-8-sig", errors="replace") as f:
            for row in csv.DictReader(f):
                u = (row.get("username") or "").strip().lower()
                fol = int(float(row.get("followers") or 0))
                mut = row.get("mutual") == "1"
                tie = float(row.get("tie_strength") or 0)
                ver = row.get("verified") == "1"
                if u in cloud_handles:
                    cidx, cname, cfol, creg = cloud_handles[u]
                    bridges.append({
                        "handle": u,
                        "name": cname,
                        "degree": 1,
                        "cloudFollowers": int(cfol),
                        "sharedNetworkCount": 1,
                        "mutual": mut,
                        "cloudIndex": cidx,
                    })
                if mut and (fol >= 25000 or tie >= 10.0):
                    top_ties.append({
                        "handle": u,
                        "name": (row.get("full_name") or u).strip(),
                        "followers": fol,
                        "tieStrength": round(tie, 2),
                        "verified": ver,
                        "dms": int(float(row.get("dms_sent") or 0)) + int(float(row.get("dms_received") or 0)),
                    })

    f2_path = os.path.join(ig_dir, "second_degree.csv")
    if os.path.exists(f2_path):
        with open(f2_path, encoding="utf-8-sig", errors="replace") as f:
            for row in csv.DictReader(f):
                u = (row.get("username") or "").strip().lower()
                n_shared = int(float(row.get("followed_by_n_of_your_network") or 0))
                if u in cloud_handles:
                    cidx, cname, cfol, creg = cloud_handles[u]
                    bridges.append({
                        "handle": u,
                        "name": cname,
                        "degree": 2,
                        "cloudFollowers": int(cfol),
                        "sharedNetworkCount": n_shared,
                        "mutual": False,
                        "cloudIndex": cidx,
                    })

    bridges.sort(key=lambda b: (b["degree"], -b["sharedNetworkCount"], -b["cloudFollowers"]))
    top_ties.sort(key=lambda t: (-t["tieStrength"], -t["followers"]))

    fame_tier = (
        "global_icon" if followers >= 20_000_000 else
        "major_figure" if followers >= 500_000 else
        "niche_creator" if followers >= 25_000 else
        "domain_specialist" if followers >= 1_000 else
        "private"
    )

    return {
        "handle": summary.get("me", ""),
        "followers": followers,
        "following": int(summary.get("following", 0)),
        "mutuals": int(summary.get("mutuals", 0)),
        "secondDegreeReach": int(summary.get("second_degree_accounts", 0)),
        "communities": int(summary.get("communities", 0)),
        "dmThreads": int(summary.get("dm_threads", 0)),
        "interactionEvents": int(summary.get("interaction_events", 0)),
        "fameTierId": fame_tier,
        "famePercentileInCloud": cloud_pct,
        "cloudOverlapCount": len(bridges),
        "cloudBridges": bridges[:14],
        "topTies": top_ties[:10],
    }


def extract_basic_from_transcripts(folder):
    """Generic fallback extractor when a user supplies raw transcripts without a structured blueprint."""
    txts = sorted(glob.glob(os.path.join(folder, "*.txt")) + glob.glob(os.path.join(folder, "*.md")))
    combined = []
    for p in txts:
        combined.append(clean_transcript(open(p, encoding="utf-8", errors="replace").read()))
    full = "\n\n".join(combined)
    years = sorted({int(y) for y in re.findall(r"\b(19[5-9]\d|20[0-2]\d)\b", full)})
    birth = years[0] if years and years[0] < 2005 else 1990
    timeline = []
    for yr in years:
        if yr < birth + 14 or yr > 2026:
            continue
        m = re.search(rf"[^.]*\b{yr}\b[^.]*\.?", full)
        snippet = m.group(0).strip()[:220] if m else f"Milestone in {yr}"
        timeline.append({
            "year": yr,
            "endYear": yr,
            "title": f"Chapter ({yr})",
            "category": "milestone",
            "economicLevel": 0.45,
            "happiness": 0.55,
            "agency": 0.50,
            "fameSignal": 0.15,
            "industryId": "software",
            "location": "United States",
            "summary": snippet,
            "causalEffects": [],
        })
    return {
        "identity": {
            "displayName": "Personal Profile",
            "birthYear": birth,
            "birthMonth": 1,
            "birthDay": 1,
            "age": 2026 - birth,
            "location": "United States",
            "homeRegion": "us",
            "bio": full[:380] if full else "Offline personal narrative profile.",
            "skills": ["Generalist"],
            "networkAnchors": [],
            "healthNotes": "",
            "isSample": False,
        },
        "financialState": {
            "year": 2026,
            "annualIncome": 65000,
            "netWorth": 25000,
            "liquidAssets": 15000,
            "debt": 10000,
            "monthlyTargetBurn": 4500,
            "monthlySocialBudget": 1000,
            "livingSituation": "Self-reported",
            "primaryIndustry": "software",
            "secondaryIndustries": ["media_telecom"],
            "incomePercentile": 0.45,
            "wealthPercentile": 0.35,
            "financialAutonomy": 0.25,
            "runwayMonths": 3.3,
        },
        "motives": {
            "fearShare": 0.48,
            "desireShare": 0.52,
            "reason": 0.72,
            "agency": 0.55,
            "cooperation": 0.68,
            "autonomyDesire": 0.85,
            "dominantFears": ["financial dependence", "wasted time"],
            "dominantDesires": ["autonomy", "wealth creation", "meaningful craft"],
            "coreTension": "Balancing near-term cashflow reliability with long-term autonomy and asymmetric upside.",
        },
        "timeline": timeline[:12],
        "projectsAndRivers": [],
        "decisionsSeed": [],
        "scenarioPaths": [],
    }


# --------------------------------------------------------------------------------------------------- Jev enrichment

MACRO_2026_2027 = {
    "asOf": "2026-11-25",
    "usNominalGdpSaarBillions": 33010.0,
    "q3RealGdpGrowthPct": 4.3,
    "fedFundsTargetRange": "3.75%-4.00%",
    "mortgage30YrPct": 7.28,
    "treasury10YrPct": 4.88,
    "effectiveTariffPct": 8.83,
    "politicalShift": "2026 midterms created divided government (Democratic House & Senate, Republican White House) entering 2027.",
    "dominantFrontier": "Rapid US AI agent & hyperscaler capex boom ($449B-$805B/yr), high Gini wealth stratification, crowded generic AI content, strong premium for specialized distribution + real product utility."
}


def enrich_with_jev(profile):
    """Calls TypeSafe Jev in parallel to score chapters, candidate economic rivers, and 2026-2027 decisions. A request that fails
    loses only its own scores: the others are kept, and what was not judged is named."""
    if not jev.available():
        profile["jevMeta"] = {"used": False, "note": "Jev key unavailable; heuristic defaults kept."}
        return profile

    actor_brief = {
        "age": profile["identity"]["age"],
        "location": profile["identity"]["location"],
        "skills": profile["identity"].get("skills", []),
        "financial": profile["financialState"],
        "fame": {k: profile["fameProfile"][k] for k in ("followers", "mutuals", "fameTierId", "cloudOverlapCount") if k in profile["fameProfile"]},
        "motives": profile["motives"],
    }

    jobs = []
    for idx, ch in enumerate(profile.get("timeline", [])):
        jobs.append(("chapter", idx, {"chapter": ch, "actor": actor_brief}, CHAPTER_QUESTIONS))
    for idx, rv in enumerate(profile.get("projectsAndRivers", [])):
        jobs.append(("river", idx, {"river": rv, "actor": actor_brief, "macro": MACRO_2026_2027}, RIVER_QUESTIONS))
    for idx, dc in enumerate(profile.get("strategicIntelligence2026_2027", {}).get("decisions", [])):
        jobs.append(("decision", idx, {"decision": dc, "actor": actor_brief, "macro": MACRO_2026_2027}, DECISION_QUESTIONS))

    tokens = 0
    model_name = "jev-latest"

    def run_one(job):
        kind, idx, state, qs = job
        resp = jev.call(state, qs)
        return kind, idx, resp

    failed = []
    for kind, idx, resp in jev.ask_each(run_one, jobs, 4, lambda job: f"{job[0]} {job[1] + 1}", failed):
        ans = resp["answers"]
        model_name = resp.get("model") or model_name
        u = resp.get("usage") or {}
        tokens += int(u.get("total_tokens", 0) or (u.get("input_tokens", 0) + u.get("output_tokens", 0)))

        if kind == "chapter":
            ch = profile["timeline"][idx]
            ch["jevCausalRole"] = ans["causal_role"]["choice"]
            ch["jevRoleConfidence"] = round(float(ans["causal_role"].get("confidence", 0.0)), 3)
            ch["jevEconomicLeverage"] = round(float(ans["economic_leverage"]["score"]), 2)
            ch["jevFulfillment"] = round(float(ans["fulfillment_signal"]["score"]), 2)
        elif kind == "river":
            rv = profile["projectsAndRivers"][idx]
            rv["jevVerdict"] = ans["verdict"]["choice"]
            rv["jevConfidence"] = round(float(ans["verdict"].get("confidence", 0.0)), 3)
            rv["jevCashViability"] = round(float(ans["cash_viability_2026_2027"]["score"]), 2)
            rv["jevParetoUpside"] = round(float(ans["pareto_upside"]["score"]), 2)
            rv["jevAutonomyFit"] = round(float(ans["autonomy_fit"]["score"]), 2)
            rv["jevCompositeScore"] = round(
                0.45 * rv["jevCashViability"] + 0.30 * rv["jevParetoUpside"] + 0.25 * rv["jevAutonomyFit"], 2
            )
        elif kind == "decision":
            dc = profile["strategicIntelligence2026_2027"]["decisions"][idx]
            dc["jevPriorityScore"] = round(float(ans["priority_score"]["score"]), 2)
            dc["jevPriorityConfidence"] = round(float(ans["priority_score"].get("confidence", 0.0)), 3)
            dc["jevHappinessAlignment"] = round(float(ans["happiness_alignment"]["score"]), 2)

    # Sort rivers by Jev composite score descending and decisions by Jev priority score descending
    profile.get("projectsAndRivers", []).sort(key=lambda r: (-r.get("jevCompositeScore", 0), -r.get("jevCashViability", 0)))
    decs = profile.get("strategicIntelligence2026_2027", {}).get("decisions", [])
    decs.sort(key=lambda d: (-d.get("jevPriorityScore", 0), -d.get("jevHappinessAlignment", 0)))
    for i, d in enumerate(decs, 1):
        d["rank"] = i

    profile["jevMeta"] = {
        "used": True,
        "model": model_name,
        "tokens": tokens,
        "judgedAt": datetime.date.today().isoformat(),
    }
    if failed:
        profile["jevMeta"]["notJudged"] = failed
        print("Jev did not answer for: " + "; ".join(failed))
    return profile


# --------------------------------------------------------------------------------------------------- Sample generator

def build_sample_profile():
    """Creates a 100% fictional, generic sample profile tracked in Assets/Resources/Data/personal/sample-profile.json."""
    return {
        "schemaVersion": SCHEMA_VERSION,
        "generatedAt": datetime.date.today().isoformat(),
        "isSample": True,
        "privacyNote": "Fictional sample profile for demonstration. Place your own offline profile at ~/.why-personal/profile.json or LocalPersonal/profile.json (gitignored).",
        "identity": {
            "displayName": "Alex Mercer (Sample)",
            "birthYear": 1991,
            "birthMonth": 5,
            "birthDay": 14,
            "age": 35,
            "location": "Austin, Texas",
            "homeRegion": "us",
            "bio": "Fictional software engineer and indie creator mapping a 15-year career across engineering, a bootstrapped SaaS product, and a niche technical YouTube/Instagram channel.",
            "skills": ["Systems Engineering", "AI Workflows", "Product Design", "Technical Education"],
            "networkAnchors": ["University Alumni", "Indie Founders", "Tech Creators"],
            "healthNotes": "Active runner; balancing screen fatigue with endurance training.",
            "isSample": True
        },
        "financialState": {
            "year": 2026,
            "annualIncome": 115000,
            "netWorth": 140000,
            "liquidAssets": 55000,
            "debt": 18000,
            "monthlyTargetBurn": 5200,
            "monthlySocialBudget": 800,
            "livingSituation": "Renting apartment (saving for flexibility)",
            "primaryIndustry": "software",
            "secondaryIndustries": ["internet", "education"],
            "incomePercentile": 0.68,
            "wealthPercentile": 0.52,
            "financialAutonomy": 0.42,
            "runwayMonths": 10.5
        },
        "fameProfile": {
            "handle": "alex.builds.demo",
            "followers": 14200,
            "following": 310,
            "mutuals": 95,
            "secondDegreeReach": 28400,
            "communities": 12,
            "dmThreads": 140,
            "interactionEvents": 980,
            "fameTierId": "domain_specialist",
            "famePercentileInCloud": 0.015,
            "cloudOverlapCount": 4,
            "cloudBridges": [
                {"handle": "elonmusk", "name": "Elon Musk", "degree": 2, "cloudFollowers": 220000000, "sharedNetworkCount": 6, "mutual": False, "cloudIndex": 1},
                {"handle": "mkbhd", "name": "Marques Brownlee", "degree": 2, "cloudFollowers": 24000000, "sharedNetworkCount": 4, "mutual": False, "cloudIndex": 42}
            ],
            "topTies": [
                {"handle": "indie.peer", "name": "Samira Chen", "followers": 85000, "tieStrength": 18.4, "verified": True, "dms": 64}
            ]
        },
        "motives": {
            "fearShare": 0.42,
            "desireShare": 0.58,
            "reason": 0.76,
            "agency": 0.64,
            "cooperation": 0.74,
            "autonomyDesire": 0.88,
            "dominantFears": ["career stagnation under AI automation", "losing creative autonomy"],
            "dominantDesires": ["independent recurring product revenue", "location freedom", "respected domain mastery"],
            "coreTension": "Transitioning from salaried engineering to independent software + education rivers without sacrificing financial cushion."
        },
        "timeline": [
            {"year": 2013, "endYear": 2013, "title": "Computer Science Degree", "category": "education", "economicLevel": 0.22, "happiness": 0.68, "agency": 0.40, "fameSignal": 0.05, "industryId": "education", "location": "Boston", "summary": "Completed B.S. in Computer Science with a focus on graphics and distributed systems.", "causalEffects": ["Unlocked high-margin software industry entry"], "jevCausalRole": "foundation", "jevRoleConfidence": 0.92, "jevEconomicLeverage": 3.1, "jevFulfillment": 3.0},
            {"year": 2014, "endYear": 2019, "title": "Enterprise Software Engineer", "category": "venture", "economicLevel": 0.56, "happiness": 0.58, "agency": 0.48, "fameSignal": 0.08, "industryId": "software", "location": "San Francisco", "summary": "Built cloud tooling and saved initial investment capital while learning enterprise sales.", "causalEffects": ["Built $80K seed cushion and industry reputation"], "jevCausalRole": "foundation", "jevRoleConfidence": 0.85, "jevEconomicLeverage": 2.9, "jevFulfillment": 2.4},
            {"year": 2020, "endYear": 2022, "title": "First Bootstrapped SaaS Attempt", "category": "setback", "economicLevel": 0.42, "happiness": 0.46, "agency": 0.62, "fameSignal": 0.14, "industryId": "software", "location": "Austin", "summary": "Left salary to build a developer analytics product; strong engineering but weak distribution.", "causalEffects": ["Learned distribution-first lesson", "Sparked technical content channel"], "jevCausalRole": "pivot", "jevRoleConfidence": 0.81, "jevEconomicLeverage": 1.8, "jevFulfillment": 2.1},
            {"year": 2023, "endYear": 2026, "title": "AI Workflow Consulting & Niche Audience", "category": "breakthrough", "economicLevel": 0.68, "happiness": 0.78, "agency": 0.72, "fameSignal": 0.34, "industryId": "software", "location": "Austin", "summary": "Combined agentic coding expertise with a 14K-follower technical channel generating consulting and course income.", "causalEffects": ["Positioned inside 2026 AI productivity river", "Reached peak domain-specialist happiness zone"], "jevCausalRole": "breakthrough", "jevRoleConfidence": 0.88, "jevEconomicLeverage": 3.4, "jevFulfillment": 3.5}
        ],
        "calendarActivity": [
            {"year": 2021, "eventCount": 140, "topThemes": ["Venture & AI", "Health & Fitness"], "topLocations": ["Austin"], "travelIntensity": 0.25},
            {"year": 2023, "eventCount": 210, "topThemes": ["Venture & AI", "Travel & Global"], "topLocations": ["Austin", "San Francisco"], "travelIntensity": 0.45},
            {"year": 2026, "eventCount": 245, "topThemes": ["Venture & AI", "Dance & Social", "Health & Fitness"], "topLocations": ["Austin", "New York"], "travelIntensity": 0.55}
        ],
        "projectsAndRivers": [
            {"id": "ai_cohort", "name": "B2B AI Agent Implementation Studio", "industryId": "software", "channelId": "operating_business", "stage": "active", "monthlyPotentialLow": 8000, "monthlyPotentialHigh": 22000, "timeToCashMonths": 2, "capitalRequired": 2000, "autonomyFit": 0.82, "jevVerdict": "prioritize_now", "jevConfidence": 0.86, "jevCashViability": 3.7, "jevParetoUpside": 3.1, "jevAutonomyFit": 3.2, "jevCompositeScore": 3.40, "why": "Immediate enterprise willingness to pay in 2026 AI buildout with minimal capital barrier."},
            {"id": "micro_saas", "name": "Developer Workflow Micro-SaaS", "industryId": "software", "channelId": "innovation_ip", "stage": "prototype", "monthlyPotentialLow": 2000, "monthlyPotentialHigh": 18000, "timeToCashMonths": 6, "capitalRequired": 3000, "autonomyFit": 0.94, "jevVerdict": "build_as_option", "jevConfidence": 0.78, "jevCashViability": 2.4, "jevParetoUpside": 3.8, "jevAutonomyFit": 3.8, "jevCompositeScore": 3.17, "why": "High Pareto software multiple fed directly by consulting client pain points."}
        ],
        "strategicIntelligence2026_2027": {
            "archetype": "river_builder",
            "macroContext": MACRO_2026_2027,
            "valueCaptureScore": 72,
            "happinessScore": 79,
            "prosperityScore": 75,
            "autonomyScore": 74,
            "fameVsHappinessNote": "At 14.2K followers (Domain Specialist tier), Jev scores peak happiness (2.98/4) and high autonomy (2.94/4): monetize niche trust rather than chasing mass celebrity.",
            "decisions": [
                {"rank": 1, "horizon": "Now (Q4 2026)", "title": "Productize AI workflow consulting into $4K/mo retainers", "action": "Convert 3 inbound leads from the technical channel into standardized implementation retainers.", "riverSiphoned": "Enterprise AI capex wave", "expectedMonthlyImpact": "$8K-$12K/mo", "valueCaptureGain": 0.85, "happinessGain": 0.72, "autonomyGain": 0.80, "jevPriorityScore": 3.8, "jevPriorityConfidence": 0.88, "jevHappinessAlignment": 3.4, "tradeoff": "Requires disciplined scope boundaries.", "avoidPitfall": "Avoid custom unrepeatable agency work."},
                {"rank": 2, "horizon": "H1 2027", "title": "Convert recurring consulting patterns into micro-SaaS equity", "action": "Ship the top recurring automation workflow from retainer clients as a $99/mo self-serve SaaS product while keeping runway above 12 months.", "riverSiphoned": "Scalable AI software equity", "expectedMonthlyImpact": "$3K-$12K/mo recurring equity", "valueCaptureGain": 0.88, "happinessGain": 0.82, "autonomyGain": 0.90, "jevPriorityScore": 3.5, "jevPriorityConfidence": 0.84, "jevHappinessAlignment": 3.6, "tradeoff": "Requires protecting 15 hrs/week from client delivery.", "avoidPitfall": "Do not build features without pre-paid pilot commitments."}
            ],
            "scenarioPaths": [
                {"id": "sovereign_builder", "name": "Sovereign River Builder (Recommended)", "probability": 0.52, "endEconomicLevel": 0.84, "endHappiness": 0.86, "endFame": 0.45, "colorRole": "gold", "summary": "Retainers fund runway while micro-SaaS compounds recurring equity and location freedom.", "keyDriver": "High-margin B2B cashflow + scalable IP"},
                {"id": "steady_salary", "name": "Senior Salaried Track", "probability": 0.33, "endEconomicLevel": 0.74, "endHappiness": 0.68, "endFame": 0.25, "colorRole": "blue", "summary": "High cash certainty and index compounding with lower schedule autonomy.", "keyDriver": "Stable tech wages + index equity"},
                {"id": "audience_gamble", "name": "Pure Content / Fame Chase", "probability": 0.15, "endEconomicLevel": 0.54, "endHappiness": 0.52, "endFame": 0.72, "colorRole": "rose", "summary": "Higher visibility but unstable ad revenue and rising platform fear pressure.", "keyDriver": "Algorithmic attention volatility"}
            ]
        },
        "jevMeta": {"used": False, "model": "sample", "tokens": 0, "judgedAt": datetime.date.today().isoformat()}
    }


def main():
    ap = argparse.ArgumentParser(description="Analyze a personal life-story folder into a standardized why-2 PersonalProfile JSON.")
    ap.add_argument("--input", help="Folder containing transcripts (.txt/.md), optional .ics calendar, and optional ig-analysis/")
    ap.add_argument("--blueprint", help="Optional structured JSON seed (timeline, rivers, decisions) to combine with .ics + IG + live Jev")
    ap.add_argument("--out", default=os.path.expanduser("~/.why-personal/profile.json"), help="Output JSON path (default: ~/.why-personal/profile.json, outside Git)")
    ap.add_argument("--also-copy", help="Optional second local gitignored path (e.g. LocalPersonal/profile.json)")
    ap.add_argument("--sample", action="store_true", help="Write the fictional tracked sample profile to Assets/Resources/Data/personal/sample-profile.json")
    ap.add_argument("--ask-jev", action="store_true", help="Send the chapters, projects and decisions with age, place, skills, finances, reach and motives to Jev, an AI service, for scores")
    ap.add_argument("--no-jev", action="store_true", help=argparse.SUPPRESS)        # what it asked for is now so by itself
    args = ap.parse_args()

    if args.sample:
        profile = build_sample_profile()
        os.makedirs(os.path.dirname(SAMPLE_OUT), exist_ok=True)
        with open(SAMPLE_OUT, "w", encoding="utf-8") as f:
            json.dump(profile, f, indent=1)
            f.write("\n")
        print(f"Wrote fictional sample profile to {SAMPLE_OUT}")
        return

    if not args.input and not args.blueprint:
        ap.error("Provide --input <folder> and/or --blueprint <json>, or use --sample")

    if args.blueprint:
        profile = json.load(open(args.blueprint, encoding="utf-8"))
    else:
        profile = extract_basic_from_transcripts(args.input)

    profile["schemaVersion"] = SCHEMA_VERSION
    profile["generatedAt"] = datetime.date.today().isoformat()
    profile["isSample"] = False
    profile["privacyNote"] = "Private offline personal profile. Stored outside Git; never commit."

    if args.input:
        ics_files = sorted(glob.glob(os.path.join(args.input, "*.ics")))
        if ics_files:
            profile["calendarActivity"] = parse_ics(ics_files[0])
        ig_dir = os.path.join(args.input, "ig-analysis")
        ig = parse_instagram(ig_dir)
        if ig:
            # Merge with any blueprint fame notes while preserving measured Instagram graph numbers
            existing = profile.get("fameProfile") or {}
            existing.update(ig)
            profile["fameProfile"] = existing

    if args.ask_jev and not args.no_jev:
        profile = enrich_with_jev(profile)
    else:
        profile.setdefault("jevMeta", {"used": False, "note": "Nothing was sent anywhere; --ask-jev asks for scores."})   # a blueprint may bring its own

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as f:
        json.dump(profile, f, indent=1)
        f.write("\n")
    print(f"Wrote offline personal profile -> {args.out} (chapters={len(profile.get('timeline', []))}, calendar_years={len(profile.get('calendarActivity', []))}, rivers={len(profile.get('projectsAndRivers', []))}, jev={profile.get('jevMeta')})")

    if args.also_copy:
        os.makedirs(os.path.dirname(os.path.abspath(args.also_copy)), exist_ok=True)
        shutil.copyfile(args.out, args.also_copy)
        print(f"Copied to gitignored local path -> {args.also_copy}")


if __name__ == "__main__":
    main()
