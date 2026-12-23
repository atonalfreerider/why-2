#!/usr/bin/env python3
"""What is said when one person's mind sends agents out (PersonAgents.cs) -> Data/frontier/agents.json.

Every sentence with a number has its source here, as it was opened and checked for Docs/theory/THEORY-3.md (sources-3.md, lines A6, A23,
C1, C17, C21, M30). "says" stands on the stage, "card" opens when it is pressed.

  python3 Tools/frontier/build_agents.py
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "agents.json")

ADOBE = "https://news.adobe.com/news/2026/12/us-cyber-monday-hits-record"
DEAL = "https://www.anthropic.com/features/project-deal"
ADYEN = "https://www.adyen.com/knowledge-hub/retail-trends-bfcm-2026"
SWAP = "https://www.anthropic.com/research/project-swap"
SUPPORT = "https://arxiv.org/pdf/2304.11771v2"
# Luminate's count of songs; sources-3.md C21 has it from musicbusinessworldwide.com and gives no address of the article
MUSIC = "https://www.musicbusinessworldwide.com/"

# the outputs an agent can do a good part of the work of: judged, from Docs/handoff/orders/S7-agents.md
CARRIES = ["made-once", "business", "content", "craft", "teaching"]

# in the order in which they are said; who does what a sentence tells of is in PersonAgents.cs
WORDS = [
    ("find", "Finding and comparing:\na machine's work now",
     "On Cyber Monday 2026 AI tools sent US shops\n91% more visitors than a year before (Adobe).\nThat finding goes before paying is our rule,\nto be settled at the end of 2027.", ADOBE),
    ("bargain", "Bargaining: the stronger agent gets more,\nand nobody notices",
     "One trial with 69 staff of one firm: the stronger seller\ngot $2.68 more where the middle price was $12.\nBy Anthropic, whose model wrote this.\nNot repeated by others.", DEAL),
    ("pay", "Paying: still yours.\nUnder 1 of 200 payments comes from an agent",
     "Adyen, a payment firm, on the payments it handled\nfrom Black Friday to Cyber Monday 2026.\nIt is one firm's count.", ADYEN),
    ("know", "It must know what you want",
     "201 staff let agents swap books for them. 85 of 100\nof what was lost was lost because the agent did not\nknow what its owner wanted. By Anthropic,\nwhose model wrote this. Not repeated by others.", SWAP),
]

OTHER = {
    "life": ("In set tasks 15 of 100 more, most for beginners.\nOver a life: nobody has counted yet.",
             "5,172 support workers of one firm with an AI helper\nsolved 15% more cases an hour, the least skilled 36%\nmore, the most skilled no more (Brynjolfsson and others).", SUPPORT),
    "seen": ("More is made than ever:\nattention stays scarce",
             "Of 253 million songs, 88 of 100 were played\n1,000 times or less in 2025 (Luminate).", MUSIC),
}


# the names of what is seen: no number in any, so no source of its own
NAMES = {"helpers": "Helpers", "helpersAre": "programs that work for them", "other": "somebody else", "together": "What they make together"}
WEB = os.path.join(ROOT, "Assets", "Resources", "Data", "frontier", "web.json")


def made():
    """The thing made once, in the words the network of work calls this output by."""
    name = next(o["name"] for o in json.load(open(WEB, encoding="utf-8"))["outputs"] if o["id"] == "made-once")
    assert "made once and sold many times" in name and "(an app, a book, a song)" in name, "made-once is called otherwise now: " + name
    return {"madeOne": "one app, book or song", "madeMany": "sold many times"}


def main():
    data = {"asOf": "2026-12-22", "carries": CARRIES, "carried": "agents can carry this",
            "words": [dict(id=i, says=s, card=c, source=u) for i, s, c, u in WORDS]}
    data.update(NAMES)
    data.update(made())
    for k, (s, c, u) in OTHER.items():
        data[k] = {"id": k, "says": s, "card": c, "source": u}
    for w in data["words"] + [data["life"], data["seen"]]:
        for text in (w["says"], w["card"]):
            assert "—" not in text and "–" not in text, "no dashes: " + text
    json.dump(data, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(OUT, os.path.getsize(OUT), "bytes")


if __name__ == "__main__":
    main()
