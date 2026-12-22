#!/usr/bin/env python3
"""The air over the lands: Assets/Resources/Data/frontier/sky.json.

Owners: the 3,428 billionaires of March 2026 (research/summit.json: how many each land has and what they own together). Those known by name stand
at their fortune over their company's seat; the others follow a power law fitted so that their land's count and total are met, and swarm over its
high cities. The famous: the most followed people alive (social/people.json), each over their own land (people-judged.json), more followed is
higher and stands further back, so it is also higher on the screen. Everyone else who is watched: how many accounts have a thousand, ten thousand
... followers (research/mobility.json).

    python3 Tools/frontier/build_sky.py
"""
import json
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import build  # noqa: E402

NOW = build.YEARS.index(2025)
STEP = .16                                 # FrontierLaw.StepHeight
STAR = .0023                               # world units: radius of a star of a million followers; its area grows with their number

# People on both lists: handle, $bn on Forbes' World's Billionaires List 2026 (the list data named in research/summit.json). Those of the 40 richest
# are in world.json already.
BOTH = {"elonmusk": "Elon Musk", "jeffbezos": "Jeff Bezos", "zuck": "Mark Zuckerberg", "thisisbillgates": "Bill Gates", "realdonaldtrump": (6.5, "real estate"),
        "oprah": (3.2, "television"), "tim_cook": (2.8, "Apple"), "jayz": (2.8, "music, champagne, art"), "taylorswift": (2.0, "music, concerts"), "kimkardashian": (1.9, "shapewear, cosmetics"),
        "magicjohnson": (1.6, "sports teams, insurance"), "kingjames": (1.4, "basketball, investments"), "schwarzenegger": (1.2, "film, investments"), "rogerfederer": (1.1, "tennis, shoes"),
        "badgalriri": (1.0, "cosmetics"), "beyonce": (1.0, "music")}

# The richest of the lands without anyone among the 40 richest; they stand over their land's first city.
SHORT = {"Prince Alwaleed Bin Talal Alsaud": "Prince Alwaleed"}

# Pages, clubs and second accounts: not a person alive. (Accounts of the dead and under a million followers are left out by rule.)
NOT_PEOPLE = {"realmadrid", "psg", "liverpoolfc", "fcbayern", "galatasaray", "houseofhighlights", "dagelan", "choquei", "ginaindelicada", "jhope_bighitentertainment",
              "khaby00", "addisonraee", "nastyaivleeva", "nikita"}

# Names as people know them, where the account spells something else.
NAMES = {
    "chrisbrownofficial": "Chris Brown", "priyankachopra": "Priyanka Chopra", "shraddhakapoor": "Shraddha Kapoor", "aliaabhatt": "Alia Bhatt", "ronaldinho": "Ronaldinho", "marcelotwelve": "Marcelo",
    "roses_are_rosie": "Rosé", "sooyaaa__": "Jisoo", "lalalalisa_m": "Lisa", "nehakakkar": "Neha Kakkar", "raffinagita1717": "Raffi and Nagita", "urvashirautela": "Urvashi Rautela", "anushkasharma": "Anushka Sharma",
    "andresiniesta8": "Andrés Iniesta", "paulpogba": "Paul Pogba", "maluma": "Maluma", "luissuarez9": "Luis Suárez", "dishapatani": "Disha Patani", "kritisanon": "Kriti Sanon", "blackpinkofficial": "Blackpink",
    "uarmyhope": "J-Hope", "virginia": "Virginia Fonseca", "jin": "Jin", "cznburak": "Burak Özdemir", "nusr_et": "Nusret Gökçe", "kartikaaryan": "Kartik Aaryan", "tyga": "Tyga", "dovecameron": "Dove Cameron",
    "thenotoriousmma": "Conor McGregor", "varundvn": "Varun Dhawan", "hardikpandya93": "Hardik Pandya", "khabib_nurmagomedov": "Khabib Nurmagomedov", "zidane": "Zinedine Zidane", "nickyjam": "Nicky Jam",
    "shreyaghoshal": "Shreya Ghoshal", "lukamodric10": "Luka Modrić", "chrissyteigen": "Chrissy Teigen", "theshilpashetty": "Shilpa Shetty", "samantharuthprabhuoffl": "Samantha Ruth Prabhu", "anuel": "Anuel AA",
    "kimberly.loaiza": "Kimberly Loaiza", "riaricis1795": "Ria Ricis", "raisa6690": "Raisa", "kiaraaliaadvani": "Kiara Advani", "aurelie.hermansyah": "Aurelie Hermansyah", "nattinatasha": "Natti Natasha",
    "sarwendah29": "Sarwendah", "mr_faisu_07": "Faisal Shaikh", "sonamkapoor": "Sonam Kapoor", "imouniroy": "Mouni Roy", "luisitocomunica": "Luisito Comunica", "iansomerhalder": "Ian Somerhalder",
    "gusein.gasanov": "Gusein Gasanov", "avneetkaur_13": "Avneet Kaur", "jojotodynho": "Jojo Todynho", "iamhalsey": "Halsey", "salmahayek": "Salma Hayek", "luisasonza": "Luísa Sonza", "arishfakhan138": "Arishfa Khan",
    "bigsean": "Big Sean", "iscoalarcon": "Isco", "miakhalifa": "Mia Khalifa", "camilo": "Camilo", "rohittt_09_": "Rohit Zinjurke", "rosalia.vt": "Rosalía", "emilia_clarke": "Emilia Clarke", "kunaguero": "Sergio Agüero",
    "dwyanewade": "Dwyane Wade", "diljitdosanjh": "Diljit Dosanjh", "ananyapanday": "Ananya Panday", "kajalaggarwalofficial": "Kajal Aggarwal", "lucasranngel": "Lucas Rangel", "future": "Future", "angelrai07": "Angel Rai",
    "divyankatripathidahiya": "Divyanka Tripathi", "kevinho": "Kevinho", "ester_exposito": "Ester Expósito", "jaspritb1": "Jasprit Bumrah", "rakulpreet": "Rakul Preet Singh", "buzova86": "Olga Buzova", "irinashayk": "Irina Shayk",
    "cocielo": "Júlio Cocielo", "ozuna": "Ozuna", "cvillaloboss": "Carmen Villalobos", "offsetyrn": "Offset", "lilbaby": "Lil Baby", "real__pcy": "Chanyeol", "troyesivan": "Troye Sivan", "alexandradaddario": "Alexandra Daddario",
    "camimendes": "Camila Mendes", "o.dembele7": "Ousmane Dembélé", "juandediospantoja": "Juan de Dios Pantoja", "domelipa": "Domelipa", "marcusrashford": "Marcus Rashford", "bellathorne": "Bella Thorne", "enhypen": "Enhypen",
    "quavohuncho": "Quavo", "nicki.nicole": "Nicki Nicole", "oohsehun": "Sehun", "loren": "Loren Gray", "tinistoessel": "Tini", "tarajiphenson": "Taraji P. Henson", "melissamelmaia": "Mel Maia", "rafakalimann": "Rafa Kalimann",
    "jadepicon": "Jade Picon", "rauwalejandro": "Rauw Alejandro", "evaluna": "Evaluna Montaner", "iza": "Iza", "haileesteinfeld": "Hailee Steinfeld", "gabunion": "Gabrielle Union", "asaprocky": "A$AP Rocky", "yamigautam": "Yami Gautam",
    "kyrieirving": "Kyrie Irving", "charlieputh": "Charlie Puth", "21savage": "21 Savage", "dababy": "DaBaby", "hassan_reyvandi": "Hasan Reyvandi", "francinyehlke": "Franciny Ehlke", "itzy.all.in.us": "Itzy", "realhinakhan": "Hina Khan",
    "borodylia": "Ksenia Borodina", "bretmanrock": "Bretman Rock", "canelo": "Canelo Álvarez", "kajol": "Kajol", "bianca": "Boca Rosa", "yoona__lim": "Yoona", "cazzu": "Cazzu", "teyanataylor": "Teyana Taylor", "belindapop": "Belinda",
    "somsomi0309": "Jeon Somi", "arcangel": "Arcángel", "darshanravaldz": "Darshan Raval", "alvxaro": "Álvaro", "wizkidayo": "Wizkid", "davikah": "Davika Hoorne", "kyo1122": "Song Hye-kyo", "taeyeon_ss": "Taeyeon",
    "supercarblondie": "Supercar Blondie", "elrubiuswtf": "El Rubius", "faz3": "Sheikh Hamdan (Fazza)", "sadiomaneofficiel": "Sadio Mané", "amandamanopo": "Amanda Manopo", "_agentgirl_": "Nastya Ivleeva", "aespa_official": "aespa",
    "jheneaiko": "Jhené Aiko", "karolsevillaofc": "Karol Sevilla", "madelyncline": "Madelyn Cline", "joaoguilherme": "João Guilherme", "ibaillanos": "Ibai Llanos", "alexis_officia1": "Alexis Sánchez", "nct": "NCT",
    "ana_d_armas": "Ana de Armas", "for_everyoung10": "Jang Won-young", "ncentineo": "Noah Centineo", "lala": "La La Anthony", "samoylovaoxana": "Oksana Samoilova", "michaelclifford": "Michael Clifford", "nianaguerrero": "Niana Guerrero",
    "_jeongjaehyun": "Jaehyun", "hyunah_aa": "Hyuna", "nct127": "NCT 127", "gildovigor": "Gil do Vigor", "tiffanyyoungofficial": "Tiffany Young", "bhadbhabie": "Bhad Bhabie", "armaanmalik": "Armaan Malik", "avani": "Avani Gregg",
    "iqbaal.e": "Iqbaal Ramadhan", "aishwaryaraibachchan_arb": "Aishwarya Rai Bachchan", "lildurk": "Lil Durk", "winmetawin": "Win Metawin", "zkdlin": "Kai", "egorkreed": "Egor Kreed", "paulolondra": "Paulo Londra",
    "joannagaines": "Joanna Gaines", "kenzie": "Mackenzie Ziegler", "m_kayoung": "Mun Ka-young", "rizkybillar": "Rizky Billar", "baifernbah": "Baifern Pimchanok", "pocah": "Pocah", "auba": "Pierre-Emerick Aubameyang",
    "hitocaesar": "Caesar Hito", "dava_m": "Dava", "fedez": "Fedez", "nct_dream": "NCT Dream", "briandadeyanara": "Brianda Deyanara", "maddieziegler": "Maddie Ziegler", "riyadmahrez26.7": "Riyad Mahrez", "sandrinna_11": "Sandrinna",
    "onyourm__ark": "Mark Lee", "aislinnderbez": "Aislinn Derbez", "yefersoncossio": "Yeferson Cossio", "hi_sseulgi": "Seulgi", "becaa_barreto": "Rebeca Barreto", "willevy": "William Levy", "saweetie": "Saweetie",
    "7_luhan_m": "Lu Han", "yugyeom": "Yugyeom", "redvelvet.smtown": "Red Velvet", "jordynwoods": "Jordyn Woods", "lilyachty": "Lil Yachty", "romanreigns": "Roman Reigns", "mont.pantoja": "Mont Pantoja", "anyageraldine": "Anya Geraldine",
    "gabigol": "Gabigol", "olamide": "Olamide", "kevinroldankr": "Kevin Roldán", "actorsuriya": "Suriya", "weareone.exo": "EXO", "arigameplays": "AriGameplays", "lanacondor": "Lana Condor", "ler_chek": "Valeria Chekalina",
    "jaimelorentelo": "Jaime Lorente", "sthefanematos": "Sthe Matos", "taeoxo_nct": "Taeyong", "arminzareeiofficial": "Armin Zareei", "elrodrigocontreras": "Rod Contreras", "mejiwoo103": "Mejiwoo", "la_segura": "La Segura",
    "djsnake": "DJ Snake", "aron.piper": "Arón Piper", "tenlee_1001": "Ten", "karinakross": "Karina Kross", "leaelui": "Léa Elui", "malutrevejo": "Malu Trevejo", "vousmevoyez": "Krystal", "lunay": "Lunay", "jesselingard": "Jesse Lingard",
    "bypamella": "By Pamella", "kawtarbamo": "Kawtar Bamo", "joshu_acoustic": "Joshua Hong", "emiliamernes": "Emilia Mernes", "nabilla": "Nabilla", "_mariahwasa": "Hwasa", "jinyoung_0922jy": "Jinyoung", "trueno": "Trueno",
    "sound_of_coups": "S.Coups", "polo.capalot": "Polo G", "skaijackson": "Skai Jackson", "rachelvennya": "Rachel Vennya", "dntlrdl": "Choi Woo-shik", "manurios": "Manu Ríos", "julesleblanc": "Jules LeBlanc", "bumkeyk": "Key",
    "queennaija": "Queen Naija", "thefatjewish": "The Fat Jewish", "sahilkhan": "Sahil Khan", "xsqueezie": "Squeezie", "louispartridge_": "Louis Partridge", "litkillah": "Lit Killah", "madisonbaileybabe": "Madison Bailey",
    "navidmohammadzadeh": "Navid Mohammadzadeh", "jaydacheaves": "Jayda Cheaves", "annemarie": "Anne-Marie", "kaliuchis": "Kali Uchis", "zhanabylov_e": "Yerbolat Zhanabylov", "yellow_3to3": "Renjun", "euxama": "Xamã",
    "wwiinn_7": "Winwin", "ladivaza": "La Divaza", "morgen_shtern": "Morgenshtern", "sofiaalcastro": "Sofía Castro", "hichasestokes": "Chase Stokes", "chloebailey": "Chlöe Bailey", "mathildtantot": "Mathilde Tantot",
    "nikitadragun": "Nikita Dragun", "todayis_wendy": "Wendy", "its.michhh": "A La Mich", "karna.val": "Valya Karnaval", "djxiao_888": "Xiaojun", "dudewithsign": "Dude with Sign", "pokrov90": "Anya Pokrov", "miyayeah": "Sunmi",
    "amadorat": "Nicole Amado", "hunterschafer": "Hunter Schafer", "ggonekim": "Ggone Kim", "amybethmcnulty": "Amybeth McNulty", "from_jjlee": "Lee Jung-jae", "i_m_hendery": "Hendery", "kun11xd": "Kun", "katiavlogss": "Soy Katia",
    "yangyang_x2": "Yangyang", "lomon991111": "Lomon", "ewsbdi": "Rowoon", "darianrojasc": "Darian Rojas", "vegetta777": "Vegetta777", "roddyricch": "Roddy Ricch", "wos.ds3": "Wos", "yungmiami305": "Yung Miami", "larray": "Larray",
    "pooorblack": "Pooorblack", "333cyj333": "Ars", "nicolegarcia": "Nicole García", "jashlem": "Jashlem", "kaylanicolejones": "Kayla Nicole Jones", "veradijkmans": "Vera Dijkmans", "brianmaps": "Brian Maps", "corinnakopf": "Corinna Kopf",
    "dbook": "Devin Booker", "d_a___m_i": "Kim Da-mi", "instasamka": "Instasamka", "sssniperwolf": "SSSniperWolf", "elliotpage": "Elliot Page", "jimena.jimenezr": "Jimena Jiménez", "barbieferreira": "Barbie Ferreira",
    "itzan.escamilla": "Itzan Escamilla", "amarantavp": "Amaranta", "dear.zia": "Song Ji-a", "naileadevora": "Nailea Devora", "mo.on_air": "Taeil", "vicdeangelis": "Victoria De Angelis", "karrrambaby": "Karina Karrambaby",
    "rice": "RiceGum", "bobbyindaeyo": "Bobby", "nozeworld": "No:ze", "neymarjr": "Neymar", "emiliovmartinez": "Emilio Martínez"}

# Lands Jev was unsure of (below 0.6) or that a second look settles: put right by hand.
LANDS = {"riaricis1795": "SEA", "luisafernandaw": "LAC", "loreimprota": "BRA", "francinyehlke": "BRA", "deiveleonardo": "BRA", "alvxaro": "BRA", "la_segura": "LAC", "paulwesley": "USA", "alexcooper": "USA", "tati": "USA"}

FIELDS = {"film_and_television": "film and TV", "music": "music", "internet_creator": "online creators", "sport": "sport", "fashion_and_modelling": "fashion", "politics": "politics", "business": "business",
          "ideas_and_letters": "ideas", "royalty_or_family": "family and royalty", "religion": "religion"}
ORDER = list(FIELDS)

# Lands of several parts: which part, by what the description says.
PARTS = {"LAC": [("LAC.north", ("Barbad", "Puerto Ric", "Dominic", "Jamaic", "Trinidad", "Cuba", "Salvador", "Panam"))], "REU": [("REU.turkey", ("Turk", "Azerb", "Georgia")), ("REU.asia", ("Kazakh", "Uzbek"))], "SAS": [("SAS.lanka", ("Lanka",))]}
MAIN = {"LAC": "LAC.south", "REU": "REU.east", "SAS": "SAS.east"}


def fortunes(n, total, top):
    """n fortunes from $1bn up that add up to a total, none above `top`: the middles of n equal shares of a power law cut off there."""
    if n == 0: return np.zeros(0), float("nan")
    q = (np.arange(n) + .5) / n
    at = lambda a: top ** q if abs(a) < 1e-6 else (1 - q * (1 - top ** -a)) ** (-1 / a)
    lo, hi = -6., 40.
    for _ in range(90):
        a = .5 * (lo + hi)
        if at(a).sum() > total: lo = a
        else: hi = a
    return at(a)[::-1], a


def steps(dollars): return np.log10(1 + np.asarray(dollars, float) / 1000)


def follow(n): return np.log10(1 + np.asarray(n, float))


class Plan:
    """The lands from above, 2025: how far inside a land's coast a place is, and how far from every other land."""
    X0, X1, Z0, Z1, S = -7.6, 8.4, -3.6, 3.6, 60

    def __init__(self, T):
        self.T = T
        self.x = (np.arange(int((self.X1 - self.X0) * self.S)) + .5) / self.S + self.X0
        self.z = (np.arange(int((self.Z1 - self.Z0) * self.S)) + .5) / self.S + self.Z0
        X, Z = np.meshgrid(self.x, self.z)
        self.tile = np.stack([self.coast(i, X, Z) for i in range(len(T))])
        self.X, self.Z = X, Z

    def coast(self, i, x, z):
        q = self.T[i]
        cx, cz = q["at"][NOW]
        h, n = q["half"], q["sdf"].shape[0]
        u, v = x - cx, z - cz
        cu, cv = np.clip(u, -h + 1e-4, h - 1e-4), np.clip(v, -h + 1e-4, h - 1e-4)
        a, b = ((cu / h * .5 + .5) * n).astype(int), ((cv / h * .5 + .5) * n).astype(int)
        return q["sdf"][b, a] - np.hypot(u - cu, v - cv)

    def of(self, zone):
        """(inside own land, inside any other land), both negative at sea."""
        own = [i for i, q in enumerate(self.T) if q["zone"] == zone]
        other = [i for i in range(len(self.T)) if i not in own]
        return self.tile[own].max(0), self.tile[other].max(0)


class View:
    """Where a place of the air lands on a screen of 1920 by 1080 (the world's view: view=frontier)."""

    def __init__(self, focus, pitch, distance):
        p = np.radians(pitch)
        self.f = np.array([0, -np.sin(p), np.cos(p)])
        self.u = np.array([0, np.cos(p), np.sin(p)])
        self.eye = np.array(focus) - self.f * distance
        self.k = 1080 / (2 * np.tan(np.radians(22.5)))

    def __call__(self, x, y, z):
        d = np.stack([np.asarray(x, float) - self.eye[0], np.asarray(y, float) - self.eye[1], np.asarray(z, float) - self.eye[2]], -1)
        w = d @ self.f
        return 960 + self.k * d[..., 0] / w, 540 - self.k * (d @ self.u) / w, self.k / w


WORLD, LIFT = View((.35, .1, .1), 46, 10.4), 1.3           # and how much the heights are stretched there (FrontierRoot: lift)


# ---------------------------------------------------------------- owners

def owners(T, W, famous, rng):
    S = build.load("research/summit.json")
    now = {z["id"]: z for z in W["zones"]}
    named, both = [], {}
    for r in W["summit"]:
        named.append({"n": r["name"], "zone": r["zone"], "bn": r["bn"], "from": r["from"], "seat": r["seat"], "t": r["tile"], "u": r["u"], "v": r["v"], "star": -1})
    fortieth = min(o["bn"] for o in named)
    first = {}
    for c in W["cities"]: first.setdefault(c["zone"], c)
    for z, q in S["zones"].items():
        if any(o["zone"] == z for o in named): continue
        for r in q["richest"]:
            c = first[z]
            name = SHORT.get(r["name"], r["name"].replace(" & family", ""))
            named.append({"n": name, "zone": z, "bn": r["netWorth"]["value"], "from": r["sourceOfWealth"], "seat": "", "t": c["tile"], "u": c["u"], "v": c["v"], "star": -1})
    for o in named: o["n"] = o["n"].replace(" & family", "")
    for i, s in enumerate(famous):
        b = BOTH.get(s["handle"])
        if b is None: continue
        if isinstance(b, str):
            k = next(k for k, o in enumerate(named) if o["n"] == b)
        else:
            k = len(named)
            named.append({"n": s["n"], "zone": s["zone"], "bn": b[0], "from": b[1], "seat": "", "t": -1, "u": 0, "v": 0, "star": i})
        named[k]["star"] = i
        s["owner"] = k
    assert sum(o["star"] >= 0 for o in named) == len(BOTH)

    swarm, lands, laws = [], [], {}
    for z in now:
        q = S["zones"][z]
        n, total, top = q["billionaires"]["value"], q["billionaireWealth"]["value"], q["richest"][0]["netWorth"]["value"]
        mine = [o for o in named if o["zone"] == z]
        rest, a = fortunes(n - len(mine), total - sum(o["bn"] for o in mine), min(top, fortieth))
        laws[z] = a
        got = rest.sum() + sum(o["bn"] for o in mine)
        assert abs(got - total) < .004 * total, (z, got, total)
        lands.append({"zone": z, "count": n, "bn": total})
        # over the high ground round the land's cities: a swarm follows the ridges, no circle and no column
        cells = []
        for i, t in enumerate(T):
            if t["zone"] != z: continue
            w = np.zeros_like(t["t"])
            for c in W["cities"]:
                if c["tile"] != i: continue
                d = np.hypot(t["U"] - c["u"], t["V"] - c["v"])
                reach = .042 + .03 * min(1, n / 500)
                w += c["weight"] ** 2.2 * (np.exp(-.5 * (d / reach) ** 2) + .035 * np.exp(-.5 * (d / (3.2 * reach)) ** 2))
            w *= 10 ** (.55 * np.minimum(t["t"], 3.6)) * (t["sdf"] > .012)
            cells.append((i, w))
        weight = np.concatenate([w.ravel() for _, w in cells])
        where = np.concatenate([np.full(w.size, i) for i, w in cells])
        inside = np.concatenate([np.arange(w.size) for _, w in cells])
        weight = weight / weight.sum()
        placed = np.zeros((0, 3))
        for bn in rest:
            y = float(steps(bn * 1e9))
            best, at = -1, None
            for k in rng.choice(len(weight), 4, p=weight):
                t = T[where[k]]
                u = t["U"].ravel()[inside[k]] + rng.uniform(-.5, .5) * t["cell"]
                v = t["V"].ravel()[inside[k]] + rng.uniform(-.5, .5) * t["cell"]
                p = np.array([u + t["at"][NOW][0], y * STEP * 1.6, v + t["at"][NOW][1]])
                d = np.min(np.linalg.norm(placed - p, axis=1)) if len(placed) else 1
                if d > best: best, at = d, (int(where[k]), u, v, p)
            placed = np.vstack([placed, at[3]])
            swarm += [at[0], round(at[1] * 2000), round(at[2] * 2000), round(y * 2000)]
    aside(T, [o for o in named if o["t"] >= 0])
    return named, swarm, lands, laws


def aside(T, named, rounds=600):
    """Lights that would run into each other stand side by side round the seat they share: the smaller gives way."""
    at = np.array([T[o["t"]]["at"][NOW] for o in named])
    seat = at + np.array([(o["u"], o["v"]) for o in named])
    r = STAR * np.sqrt([o["bn"] for o in named])
    P = seat + 1e-3 * np.array([(np.cos(2.4 * k), np.sin(2.4 * k)) for k in range(len(named))])
    for n in range(rounds):
        d = P[:, None] - P[None]
        far = np.hypot(d[..., 0], d[..., 1]) + 9 * np.eye(len(P))
        push = np.maximum(0, 1.12 * (r[:, None] + r[None]) + .010 - far)[..., None] * d / far[..., None]
        P += .5 * (push * (r[None] / (r[:, None] + r[None]))[..., None]).sum(1) + .02 * (1 - n / rounds) * (seat - P)
    for o, p in zip(named, P - at): o["u"], o["v"] = p
    return np.hypot(*(P - seat).T).max()


# ---------------------------------------------------------------- the famous

def stars():
    judged = build.load("people-judged.json")
    data = json.load(open(os.path.join(build.ROOT, "Assets/Resources/Data/social/people.json"), encoding="utf-8"))
    keep, back = [], {}
    for i, p in enumerate(data["people"]):
        if p["died"] is not None or p["fol"] < 1e6 or p["handle"] in NOT_PEOPLE: continue
        if p["kind"] == "p" and p["born"] and p["born"] > 2007: continue          # not surely of age at the start of 2026
        j = judged[p["handle"]]
        zone, sure = (LANDS[p["handle"]], 1) if p["handle"] in LANDS else (j["land"], j["landP"])
        keep.append({"i": i, "handle": p["handle"], "n": NAMES.get(p["handle"], p["name"]), "fol": p["fol"], "zone": zone, "zp": sure, "f": ORDER.index(j["field"]), "fp": j["fieldP"], "group": p["kind"] == "g",
                     "born": p["born"] or 0, "est": bool(p["est"]), "about": p["desc"] or "", "owner": -1})
    keep.sort(key=lambda s: -s["fol"])
    for k, s in enumerate(keep): back[s["i"]] = k
    ties = [(back[a], back[b]) for a, b, mutual in data["edges"] if mutual and a in back and b in back]
    return keep, ties


def region(plan, zone):
    """Where a land's stars may stand, from above: over it and the sea beside it, never over another land."""
    own, other = plan.of(zone)
    return (own > -.20) & (other < -.06) & (own > other + .06), own


def part_of(s, T):
    """The part of a land of several parts a star belongs to, by what is said about the person: (tile, how far north in it -1..1)."""
    part = MAIN.get(s["zone"])
    if part is None: return None
    for name, words in PARTS[s["zone"]]:
        if any(w in s["about"] for w in words): part = name
    north = -.6 if any(w in s["about"] for w in ("Argentin", "Urugu", "Chile")) else .75 if part == "LAC.south" else 0
    return next(t for t in T if t["id"] == part), north


def constellations(T, S, plan, rng):
    """A round patch of each land's sky for each field, as large as it has people, the largest nearest the land's middle: (x, z, radius)."""
    home = {}
    for zone in sorted({s["zone"] for s in S}):
        ok, own = region(plan, zone)
        mine = [s for s in S if s["zone"] == zone]
        cells = np.flatnonzero((ok & (own > -.02)).ravel())
        X, Z = plan.X.ravel()[cells], plan.Z.ravel()[cells]
        if zone in MAIN:                       # by country instead: their parts lie far apart
            for s in mine:
                t, north = part_of(s, T)
                land = t["sdf"] > 0
                home[zone, s["f"], t["id"], north] = t["at"][NOW][0] + np.average(t["U"][land]), t["at"][NOW][1] + np.average(t["V"][land]) + north * np.std(t["V"][land]), .5 * np.sqrt(land.sum()) * t["cell"]
            continue
        room = min(.62 * len(cells) / plan.S ** 2, .013 * len(mine) + .08)       # few people do not fill a wide sky
        count = {f: sum(s["f"] == f for s in mine) for f in {s["f"] for s in mine}}
        mx, mz = np.average(X), np.percentile(Z, 56)
        done = []
        for f in sorted(count, key=lambda f: (-count[f], f)):
            rad = np.sqrt(room * count[f] / len(mine) / np.pi)
            cost = (X - mx) ** 2 + 1.6 * (Z - mz) ** 2 + 8 * np.maximum(0, .55 * rad - own.ravel()[cells]) ** 2
            for x, z, r in done: cost += 9 * np.maximum(0, .96 * (rad + r) - np.hypot(X - x, Z - z))
            k = int(np.argmin(cost))
            done.append((X[k], Z[k], rad))
            home[zone, f] = done[-1]
    return home


def place_stars(T, S, pos, r, y, plan, home, rng, boxes=()):
    """Places every star that has no place yet, the most followed first, each in the best of many spots: in its field's constellation, clear
    of its neighbours and of the names of the world's view."""
    pos = pos.copy()
    for zone in sorted({s["zone"] for s in S}):
        ok, own = region(plan, zone)
        cells = np.flatnonzero(ok.ravel())
        X, Z = plan.X.ravel()[cells], plan.Z.ravel()[cells]
        here = np.array([s["zone"] == zone for s in S])
        for k in np.flatnonzero(here & np.isnan(pos[:, 0])):
            s = S[k]
            if zone in MAIN:
                t, north = part_of(s, T)
                x, z, wide = home[zone, s["f"], t["id"], north]
            else: x, z, wide = home[zone, s["f"]]
            q = np.clip((np.log10(s["fol"]) - 7.3) / 1.6, 0, 1)
            z += .8 * wide * q                                 # the most followed of a field stand at its back
            near = np.flatnonzero(np.hypot(X - x, Z - z) < 2.2 * wide + .15)
            pick = rng.choice(near if len(near) > 40 else len(cells), 420)
            px, pz = X[pick] + rng.uniform(-.5, .5, len(pick)) / plan.S, Z[pick] + rng.uniform(-.5, .5, len(pick)) / plan.S
            cost = 1.3 * (np.hypot(px - x, pz - z) / wide) ** 3
            done = here & ~np.isnan(pos[:, 0])
            if done.any():
                d = np.hypot(px[:, None] - pos[done, 0], pz[:, None] - pos[done, 1])
                cost += 30 * np.maximum(0, 1 - d / (1.25 * (r[k] + r[done]) + .014)).sum(1) + .02 * (.03 / np.maximum(d, .004)).sum(1)
            if len(boxes):
                sx, sy, u = WORLD(px, np.full(len(px), y[k]), pz)
                # a gentle hill of cost, no wall: the small ones would line up along it
                for b in boxes: cost += 4 * q * np.exp(-(((sx - (b[0] + b[2]) / 2) / (.55 * (b[2] - b[0]) + 6)) ** 4 + ((sy - (b[1] + b[3]) / 2) / 15) ** 2))
            pos[k] = px[(b := np.argmin(cost))], pz[b]
    return pos


def named_first(S):
    """Whose names the world's view carries: the most watched of all, and the first of every land."""
    count = {"USA": 7, "EU27": 3, "IND": 3, "LAC": 3}
    show = [k for k, s in enumerate(S) if s["handle"] == "elonmusk"]
    for zone in {s["zone"] for s in S}:
        mine = [k for k, s in enumerate(S) if s["zone"] == zone]
        if S[mine[0]]["fol"] > 4e7: show += mine[:count.get(zone, 1)]
    return sorted(set(show))


SIDES = np.array([(1, 0), (-1, 0), (0, 1), (0, -1)])        # a name stands right, left, above or below its star


def boxes_of(px, py, rad, side, wide, high=18):
    """The box a name takes beside its star: left, top, right, bottom."""
    dx, dy = SIDES[side].T
    x = np.where(dx > 0, px + rad + 6, np.where(dx < 0, px - rad - 6 - wide, px - wide / 2))
    top = np.where(dy == 0, py - high / 2, np.where(dy > 0, py - rad - 4 - high, py + rad + 4))
    return np.stack([x, top, x + wide, top + high], -1)


def arrange(S, pos, y, r, fixed, show, plan, rng, side=None, only=None, rounds=16000):
    """Moves the stars whose names the world's view carries until every name has room on its screen and, within a land, higher on it is more
    followed. With `only` some of them, close to where they are, all others being settled."""
    show = np.array(show)
    n = len(show)
    area = {z: region(plan, z) for z in {S[k]["zone"] for k in show}}
    zone = np.array([S[k]["zone"] for k in show])
    fol = np.array([S[k]["fol"] for k in show])
    wide = np.array([7.0 * (len(S[k]["n"]) + 5) for k in show])
    P, home, Y, R, still = pos[show].copy(), pos[show].copy(), y[show], r[show], fixed[show]
    side = np.zeros(n, int) if side is None else side.copy()
    px, py, u = WORLD(P[:, 0], Y, P[:, 1])
    rad = np.maximum(3, R * u)
    box = boxes_of(px, py, rad, side, wide)

    def cost(i, p, s):
        good, own = area[zone[i]]
        a, b = int((p[0] - plan.X0) * plan.S), int((p[1] - plan.Z0) * plan.S)
        if not (0 <= a < good.shape[1] and 0 <= b < good.shape[0]) or not good[b, a]: return 1e6, None
        x, t, k = WORLD(p[0], Y[i], p[1])
        q = max(3, R[i] * k)
        me = boxes_of(np.array([x]), np.array([t]), np.array([q]), np.array([s]), wide[i:i + 1])[0]
        c = (0, .5, 2, 4)[s] + 30 * max(0, -own[b, a] - .02) + (7 if only is None else 60) * ((p - home[i]) ** 2).sum()
        c += 60 * (me[0] < 178 or me[2] > 1900) + 60 * (me[0] < 640 and me[1] < 130)
        o = np.arange(n) != i
        ox, oy = np.minimum(me[2], box[:, 2]) - np.maximum(me[0], box[:, 0]) + 10, np.minimum(me[3], box[:, 3]) - np.maximum(me[1], box[:, 1]) + 4
        c += ((ox > 0) & (oy > 0) & o) @ (14 + .05 * np.minimum(ox, 60) * oy)
        c += 16 * ((px + rad + 4 > me[0]) & (px - rad - 4 < me[2]) & (py + rad + 3 > me[1]) & (py - rad - 3 < me[3]) & o).sum()
        c += 16 * ((x + q + 4 > box[:, 0]) & (x - q - 4 < box[:, 2]) & (t + q + 3 > box[:, 1]) & (t - q - 3 < box[:, 3]) & o).sum()
        c += (np.maximum(0, rad + q + 7 - np.hypot(px - x, py - t)) * o).sum() * 1.5
        up = np.where(fol[i] > fol, py - t, t - py)
        if only is None: c += ((zone == zone[i]) & o & (up < 4)) @ (3 + .4 * np.clip(4 - up, 0, 40))
        return c, (x, t, q, me)

    for m in range(rounds):
        left = 1 - m / rounds
        i = rng.integers(n) if only is None else rng.choice(only)
        s = side[i] if rng.random() < .6 else int(rng.choice(4, p=[.42, .38, .12, .08]))
        p = P[i] if still[i] else P[i] + rng.normal(0, .40 * left ** 1.5 + .015, 2)
        before, _ = cost(i, P[i], side[i])
        after, at = cost(i, p, s)
        if at is not None and (after < before or rng.random() < np.exp((before - after) / (7 * left ** 2 + .02))):
            P[i], side[i] = p, s
            px[i], py[i], rad[i], box[i] = at
    return P, side, box, sum(cost(i, P[i], side[i])[0] for i in range(n))


def main():
    T = build.tiles()
    W = json.load(open(os.path.join(build.OUT, "world.json"), encoding="utf-8"))
    S, ties = stars()
    rng = np.random.default_rng(11)
    named, swarm, lands, laws = owners(T, W, S, rng)
    plan = Plan(T)
    y = follow([s["fol"] for s in S]) * STEP * LIFT
    r = STAR * np.sqrt([s["fol"] / 1e6 for s in S])
    # those on both lists stand where their fortune stands, when it has a seat
    pos = np.full((len(S), 2), np.nan)
    for o in named:
        if o["star"] >= 0 and o["t"] >= 0: pos[o["star"]] = T[o["t"]]["at"][NOW][0] + o["u"], T[o["t"]]["at"][NOW][1] + o["v"]
    fixed = ~np.isnan(pos[:, 0])
    show = named_first(S)
    home = constellations(T, S, plan, rng)
    first = place_stars(T, S, pos, r, y, plan, home, rng)
    P, side, box, left = min((arrange(S, first, y, r, fixed, show, plan, np.random.default_rng(40 + n)) for n in range(3)), key=lambda a: a[-1])
    for k, p in zip(show, P): pos[k] = p
    # in a land whose countries lie far apart the first of each stand over their own, whoever is then seen higher
    wide = [n for n, k in enumerate(show) if S[k]["zone"] in MAIN and not fixed[k]]
    for k in (show[n] for n in wide):
        t, north = part_of(S[k], T)
        pos[k] = home[S[k]["zone"], S[k]["f"], t["id"], north][:2]
    P, side, box, left = arrange(S, pos, y, r, fixed, show, plan, np.random.default_rng(43), side, wide)
    for k, p in zip(show, P): pos[k] = p
    pos = place_stars(T, S, pos, r, y, plan, home, rng, box)       # the others round those
    side = dict(zip(show, side.tolist()))

    out = []
    for k, s in enumerate(S):
        mine = [i for i, t in enumerate(T) if t["zone"] == s["zone"]]
        d = [plan.coast(i, pos[k][0], pos[k][1]) for i in mine]
        i = mine[int(np.argmax(d))]
        cx, cz = T[i]["at"][NOW]
        out.append({"n": s["n"], "z": s["zone"], "zp": round(s["zp"], 2), "f": s["f"], "fp": round(s["fp"], 2), "m": round(s["fol"] / 1e6, 2), "b": s["born"], "e": int(s["est"]), "g": int(s["group"]),
                    "t": i, "u": round(float(pos[k][0] - cx), 4), "v": round(float(pos[k][1] - cz), 4), "s": side.get(k, -1), "o": s["owner"]})
    # a fortune without a seat stands under its owner's star
    for o in named:
        if o["t"] < 0:
            q = out[o["star"]]
            o["t"], o["u"], o["v"] = q["t"], q["u"], q["v"]
        o["u"], o["v"] = round(float(o["u"]), 4), round(float(o["v"]), 4)
    V = build.load("research/mobility.json")["items"]["visibility"]["accountsByTier"]
    ladder = [sum(V[p][t]["value"] for p in ("instagram", "tiktok", "youtube")) for t in ("1k", "10k", "100k", "1M", "10M")]
    ladder[0], ladder[3] = V["allThree"]["ge1k"]["value"], V["allThree"]["ge1M"]["value"]        # counted once across the three
    names = {q["id"]: q["name"] for q in W["zones"]}
    sky = {"note": "The air over the lands. owners: Forbes, World's Billionaires List 2026 (fortunes of 1 March 2026), by citizenship; named ones exact, the others (swarm: tile, u, v, steps, each times 2000 but the tile) from a power law per land that meets its count and total. "
                   "stars: the most followed people alive, followers summed over Instagram, TikTok, YouTube and X in one snapshot of 2025, in millions; land (z) and field (f) judged by Jev with its probability (zp, fp). ties: pairs who follow each other on Instagram. "
                   "ladder: accounts with a thousand, ten thousand ... ten million followers on Instagram, TikTok and YouTube (research/mobility.json).",
           "asOf": "2026-03-01", "fields": [FIELDS[f] for f in ORDER], "lands": lands, "owners": named, "swarm": swarm, "stars": out, "ties": [n for t in ties for n in t], "ladder": ladder}
    with open(os.path.join(build.OUT, "sky.json"), "w", encoding="utf-8") as f:
        json.dump(sky, f, ensure_ascii=False, separators=(",", ":"))
    fol = np.array([s["fol"] for s in S])
    print(f"{sum(l['count'] for l in lands)} owners of ${sum(l['bn'] for l in lands):,.0f}bn, {len(named)} by name, {len(swarm) // 4} fitted; power laws {min(laws.values()):.2f} to {max(laws.values()):.2f} (USA {laws['USA']:.2f}, CHN {laws['CHN']:.2f})")
    print(f"{len(S)} stars, {fol.sum() / 1e9:.1f}bn followers, half of them follow the first {int(np.searchsorted(np.cumsum(fol), fol.sum() / 2)) + 1}; {len(ties)} ties; {len(show)} names in the world's view, {left:.0f} left of their crowding; both lists {sum(o['star'] >= 0 for o in named)}")
    print("ladder", ladder, "bytes", os.path.getsize(os.path.join(build.OUT, "sky.json")), "lands", len(names))


if __name__ == "__main__":
    main()
