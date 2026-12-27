"""Halley's comet and the planets from JPL: the returns (Horizons, one record each), the orbit of 1986, the planets' ellipses, their GM."""
import html
import json
import pathlib
import re
import time

import requests

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/comet"
RAW.mkdir(parents=True, exist_ok=True)
HORIZONS = "https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='{}%3B'&MAKE_EPHEM=NO&OBJ_DATA=YES"


def get(name, url):
    f = RAW / name
    if not f.exists() or not f.stat().st_size:
        f.write_text(requests.get(url, timeout=60).text, encoding="utf-8")
        time.sleep(0.3)
    return f.read_text(encoding="utf-8")


def text(name, url):
    s = re.sub(r"<script.*?</script>|<style.*?</style>", "", get(name, url), flags=re.S)
    s = html.unescape(re.sub(r"<[^>]+>", " ", re.sub(r"</tr>|</p>|<br ?/?>|</h\d>|</pre>", "\n", s)))
    return re.sub(r"[ \t]+", " ", re.sub(r"\n\s*\n+", "\n", s))


def field(record, key):
    return float(re.search(rf"(?<![A-Z]){key}=\s*(-?[\d.]+(?:E-?\d+)?)", record)[1])


# the returns before 1986: JPL's records 90000001 (240 BC) to 90000029 (1910), newest first
returns = []
for n in range(29, 0, -1):
    r = get(f"r{90000000 + n}.txt", HORIZONS.format(90000000 + n))
    returns.append(dict(tp=field(r, "TP"), date=re.findall(r"TP=\s*(-?\d+-\w{3}-[\d.]+)", r)[-1], ref=re.search(r"soln ref\.=\s*([^\s,]+)", r)[1]))
# the orbit of the return of 1986 (JPL solution 75, epoch January 1968)
r = get("r90000030.txt", HORIZONS.format(90000030))
start = {k: field(r, k) for k in ("EPOCH", "EC", "QR", "TP", "OM", "W", "IN")}
# the day on which it really passed the Sun in 1986, by the same solution. The TP above is another day (8.47 February): it belongs to the ellipse of
# January 1968, before the planets had pulled for 18 years more
r = get("passage1986.txt", "https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='90000030%3B'&OBJ_DATA=NO&MAKE_EPHEM=YES&EPHEM_TYPE=ELEMENTS"
        "&CENTER='500%4010'&START_TIME='1986-Feb-09'&STOP_TIME='1986-Feb-10'&STEP_SIZE='1d'")
passage = round(float(re.search(r"\$\$SOE.*?Tp=\s*([\d.]+)", r, re.S)[1]), 3)
# the planets: Tables 2a and 2b of "Approximate positions of the planets" (3000 BC to 3000 AD)
page = text("approx_pos.html", "https://ssd.jpl.nasa.gov/planets/approx_pos.html")
two = page[page.index("Table 2a", page.index("Keplerian Elements and Rates")):]
cut = re.search(r"^\s*Table 2b", two, re.M).start()     # the note above the table names Table 2b too
a2, b2 = two[:cut], two[cut:]
num = r"(-?\d+\.\d+)"
planets = {}
for p in ("Venus", "EM Bary", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune"):
    m = re.search(rf"^\s*{p} +" + r"\s+".join([num] * 12), a2, re.M)
    v = [float(x) for x in m.groups()]
    extra = re.search(rf"^\s*{p} +" + r"\s+".join([num] * 4), b2, re.M)
    planets[p] = dict(at=v[:6], rate=v[6:], extra=[float(x) for x in extra.groups()] if extra else [0, 0, 0, 0])
# GM in km^3/s^2 (DE440), the Sun's in m^3/s^2
par = text("astro_par.html", "https://ssd.jpl.nasa.gov/astro_par.html")
gm = {k: float(re.search(rf"^\s*{label}\s*\n?\s*{num}", par, re.M)[1]) for k, label in
      (("Venus", "Venus"), ("Earth", "Earth"), ("Moon", "Moon"), ("Mars", "Mars system"), ("Jupiter", "Jupiter system"), ("Saturn", "Saturn system"),
       ("Uranus", "Uranus system"), ("Neptune", "Neptune system"))}
m = re.search(r"GM sun\s+([\d.]+) x 10 (\d+)", par)
gm["EM Bary"] = round(gm.pop("Earth") + gm.pop("Moon"), 6)
gm["Sun"] = float(m[1]) * 10 ** int(m[2]) / 1e9
out = dict(passage=passage, returns=returns, start=start, planets=planets, gm=gm)
(pathlib.Path(__file__).resolve().parents[1] / "data/comet.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
print(passage, len(returns), returns[0], returns[-1], start, gm, planets["Jupiter"], planets["Venus"])
