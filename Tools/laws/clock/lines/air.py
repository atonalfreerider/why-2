"""Yearly mean temperature at weather stations, NOAA GHCN-Monthly v4, adjusted (qcf). Order R21, part 2; the rules of a stretch stand in sea.py.

    python3 Tools/laws/clock/lines/air.py
"""
import tarfile

import numpy as np

from sea import finish, raw, stretch

SHORTEST = 80
URL = "https://www.ncei.noaa.gov/pub/data/ghcn/v4/ghcnm.tavg.latest.qcf.tar.gz"
MEANS = {"UK000000000"}                                      # "central England": a mean worked out from several stations, not a station
CHANGES = [
    dict(what="The mean of central England is left out, and of lines that share more than a twentieth of their years only the longest stays.",
         why="The order leaves out lines that are worked out from others. The archive holds one thermometer under two names, and records whose gaps "
             "were filled from a neighbour. A twentieth is what the order allows for filling.", seen_score=False),
    dict(what="All lines that fit are kept, none are drawn.",
         why="The order draws 800 if there are thousands; about one thousand fit.", seen_score=False),
]


def doubles(months, spans):
    """Lines that repeat a longer one: one thermometer under two names, or years filled in from a neighbour (HISTALP did so for 5 of 100 months,
    Auer et al. 2007, table 1). A year is shared if all twelve months keep the distance to the other station that they had a year before, to a
    tenth of a degree; two thermometers never do that for long. From the longest line to the shortest, a line goes if it shares more than a
    twentieth of its years (what the order allows for filling) with the lines already kept."""
    first, last = min(a for a, _ in spans.values()), max(b for _, b in spans.values())
    kept, n, gone = np.empty((len(spans), last - first + 1, 12), np.float32), 0, set()
    for k in sorted(spans, key=lambda k: (spans[k][0] - spans[k][1], k)):
        a, b = spans[k]
        own = np.full(kept.shape[1:], np.nan, np.float32)
        for t in range(a, b + 1):
            if t in months[k]:
                own[t - first] = months[k][t]
        shared = np.abs(np.diff(kept[:n] - own, axis=1)).max(axis=2) <= 10        # hundredths of a degree; a missing year is never shared
        if 20 * shared.any(axis=0).sum() > b - a + 1:
            gone.add(k)
        else:
            kept[n], n = own, n + 1
    return gone


def fetch():
    months, names, version = {}, {}, ""
    with tarfile.open(raw("air", "ghcnm.tavg.latest.qcf.tar.gz", URL)) as tar:          # read in memory, nothing is unpacked
        for member in tar.getmembers():
            if not member.isfile():
                continue
            text = tar.extractfile(member).read().decode("latin1").splitlines()
            if member.name.endswith(".inv"):
                names = {s[:11]: s[38:].strip() for s in text}
            elif member.name.endswith(".dat"):
                version = member.name.split("/")[-2]
                for s in text:
                    # id, year, "TAVG", then twelve times: value in hundredths of a degree and three flags
                    month = [(int(s[19 + 8 * i:24 + 8 * i]), s[25 + 8 * i]) for i in range(12)]
                    if all(v != -9999 and quality == " " for v, quality in month) and s[:11] not in MEANS:
                        months.setdefault(s[:11], {})[int(s[11:15])] = [v for v, _ in month]
    lines = {k: {t: sum(m) / 1200 for t, m in v.items()} for k, v in months.items()}
    long = {k: got[0] for k, v in lines.items() if (got := stretch(v, SHORTEST))}
    gone = doubles(months, {k: (points[0][0], points[-1][0]) for k, points in long.items()})
    finish("air", "level", f"NOAA NCEI, GHCN-Monthly v4 ({version}), mean temperature, adjusted (qcf), degrees C", URL,
           "United States government data (NOAA NCEI), open without a login; observations from national weather services",
           "All stations; a year counts only with all twelve months; the longest stretch of each. Left out as worked out from others: the mean of "
           f"central England, and {len(gone)} lines that share over a twentieth of their years with a longer one (one thermometer under two names, "
           "or years filled in from a neighbour).",
           {f"{k} {names.get(k, '')}".strip(): v for k, v in lines.items() if k not in gone}, SHORTEST, 3)


if __name__ == "__main__":
    fetch()
