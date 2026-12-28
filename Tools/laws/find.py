"""What does somebody find who types a word? The laws whose name, title, author or search words hold it.

    python3 Tools/laws/find.py cephalization "light cone" pH      what each finds
    python3 Tools/laws/find.py --owner                            the words of the owner's message of 27 December 2026: none may find nothing
"""
import re
import sys
import unicodedata

import check

OWNER = """E8 · holofractal · light cone · future cone · equations before the Big Bang · strong force · charge of the ion · atom · expansion of space · gravity · galaxy · star collapse ·
solar system · replicating molecules · deep ocean vent · sexual selection · sexual diversity · population growth · cell growth · pH · acid · homeostasis · multicellular · shared walls ·
resource intensity · predator · prey · food chain · cephalization · neurons · brain · perception · eye · light-sensitive · sensory organs · fossil · Dawkins · game theory · Pareto ·
Pareto frontier · kinship · kin selection · division of labour · roles · insects · ants · bees · queen · drone · parental investment · alpha · beta · gamma · delta · tribe · mate value ·
social market value · Nash equilibrium · information asymmetry · government · moral code · supply and demand · organisations · states · choke point · prediction""".replace("\n", " ").split(" · ")


def fold(t):
    t = unicodedata.normalize("NFD", t.lower().replace("·", " "))
    return re.sub(r"\s+", " ", "".join(c for c in t if unicodedata.category(c) != "Mn"))


def find(word, laws):
    q = fold(word)
    return [x for x in laws if re.search(r"(?:^|[\s(\-])" + re.escape(q), fold(" ".join([x["name"], x["title"], x.get("who", ""), *x.get("words", [])])))]


if __name__ == "__main__":
    entries, _, _ = check.run([e for e, *_ in check.plan.ERAS if e not in check.plan.WAITING], quiet=True)
    laws = [x for rows in entries.values() for x in rows]
    asked = OWNER if "--owner" in sys.argv else [a for a in sys.argv[1:] if not a.startswith("--")]
    nothing = []
    for w in asked:
        got = find(w, laws)
        if not got:
            nothing.append(w)
        print(f"{w.strip():<28} {len(got):>3}  " + "; ".join(x["name"] for x in got[:5]))
    print(f"\n{len(asked) - len(nothing)} of {len(asked)} find a law" + (f"; nothing for: {', '.join(nothing)}" if nothing else ""))
