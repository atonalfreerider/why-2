"""Machines that think.

Every constant that stands as a default says who fitted it to what. Every check uses a number the constant was not fitted to;
where that is not so, the entry in machines.json says it."""
from core import *


# ----------------------------------------------------------------------------------------------------------------- moore

@law("moore")
def transistors(t, n0=2300, t0=1971.0, T=2.0):
    """Parts on one chip in the year t.
    T: doubling every two years, G. Moore 1975, from chips of 1959 to 1975. n0, t0: Intel 4004."""
    return n0 * 2 ** ((t - t0) / T)


@check("moore")
def rubin():
    return transistors(2026.0) / 1e9                       # NVIDIA Rubin, announced January 2026


@curve("moore", turn=dict(name="time for one doubling", unit="years", values=(1.5, 1.75, 2, 2.5, 3), start=2,
                          tell=lambda T: ("parts on the largest chip of 2026 (in truth: 336 billion)", transistors(2026.0, T=T) / 1e9, "billion")))
def transistors_curve(T=2):
    return dict(x="year", xunit="year", y="parts on the largest chips", yunit="transistors", logy=True,
                line=[(t, transistors(t, T=T)) for t in linspace(1971, 2028, 30)],
                points=[(1971, 2300), (1978, 29000), (1985, 275000), (1993, 3.1e6), (2000, 4.2e7), (2006, 2.91e8),
                        (2024, 2.08e11), (2026, 3.36e11)],
                source="Intel 4004 to Core 2: Wikipedia, Transistor count; Blackwell and Rubin: NVIDIA (each two dies in one package)")


# ---------------------------------------------------------------------------------------------------------- scaling-laws

@law("scaling-laws")
def loss(N, D, E=1.82, A=482.01, alpha=0.35, B=2085.43, beta=0.37):
    """Error of a language model (nats per token) with N parameters after D tokens of text.
    Constants: Besiroglu et al. 2024, refitted to 240 points read off Hoffmann et al. 2022 (DeepMind's runs)."""
    return E + A / N ** alpha + B / D ** beta


def best_split(flops, E=1.82, A=482.01, alpha=0.35, B=2085.43, beta=0.37):
    """The N and D that give the least loss for a budget of flops = 6 N D (Hoffmann's count)."""
    N = (alpha * A / (beta * B) * (flops / 6) ** beta) ** (1 / (alpha + beta))
    return N, flops / (6 * N)


@check("scaling-laws")
def llama3_tokens():
    # Meta's budget for Llama 3 405B. Very sensitive: alpha and beta are rounded to two places, which alone allows 7 to 14
    return best_split(3.8e25)[1] / 1e12


@curve("scaling-laws")
def loss_curve():
    return dict(x="computing spent", xunit="FLOP", y="error of the model", yunit="nats per token", logx=True,
                line=[(c, loss(*best_split(c))) for c in logspace(1e20, 1e27, 40)])


# ------------------------------------------------------------------------------------------------------------ task-length

@law("task-length")
def horizon(months, now=60.4, doubling=7.0):
    """Length of task (minutes of skilled human work) that the best model gets right half of the time, `months` after `now`.
    doubling: METR, March 2025, fitted to models of 2019 to early 2025. now: Claude 3.7 Sonnet on METR's ruler TH1.1.
    Newer fits: 4.3 months (TH1.1, from 2023, January 2026), 3.6 months (November 2026)."""
    return now * 2 ** (months / doubling)


@check("task-length")
def opus_4_6():
    return horizon(11.37)                                  # 24 February 2025 to 5 February 2026


@curve("task-length", turn=dict(name="time for one doubling", unit="months", values=(3, 4, 5, 7, 10), start=7,
                                tell=lambda doubling: ("task done half of the time in February 2026 (in truth: 12 hours)",
                                                       horizon(11.37, doubling=doubling) / 60, "hours of human work")))
def horizon_curve(doubling=7):
    start = 2025.15                                        # Claude 3.7 Sonnet
    return dict(x="year the model came out", xunit="year", y="task done half of the time", yunit="minutes of human work", logy=True,
                line=[(t, horizon(12 * (t - start), doubling=doubling)) for t in linspace(2023.0, 2027.0, 40)],
                points=[(2023.2, 3.99), (2023.85, 4.04), (2024.37, 7.0), (2024.47, 11.4), (2024.70, 20.3), (2024.81, 20.5), (2024.93, 38.8), (2025.15, 60.4),
                        (2025.29, 119.7), (2025.60, 203.0), (2025.88, 223.7), (2025.90, 293.0), (2025.94, 352.2), (2026.10, 718.8),
                        (2026.27, 1044.8)],
                source="METR, benchmark_results_1_1.yaml, each model that was the best when it came out")


# ------------------------------------------------------------------------------------------------------- price-of-thought

@law("price-of-thought")
def price(years, p0=1.0, fall=13.0):
    """Price of the same level of answer `years` after it cost p0.
    fall: times cheaper each year; Epoch AI, September 2026, five tests, data from 2023 to 2026. It ranges widely by test."""
    return p0 / fall ** years


@check("price-of-thought")
def gpqa_18_months():
    return price(0) / price(1.5, fall=40)                  # 40 a year: Epoch's GPQA figure of March 2025


@curve("price-of-thought", turn=dict(name="how much cheaper each year", unit="times", values=(9, 13, 40, 200, 900), start=13,
                                     tell=lambda fall: ("an answer that cost a dollar, 18 months later",
                                                        100 * price(1.5, fall=fall), "cents")))
def price_curve(fall=13):
    return dict(x="years after a level is first reached", xunit="years", y="price of that level", yunit="share of the first price", logy=True,
                line=[(t, price(t, fall=fall)) for t in linspace(0, 4, 30)],
                points=[(0.0, 1.0), (1.5, 0.0004 / 0.30)],
                source="Epoch AI, The plunging price of thought: GPQA Diamond 75, o3 at $0.30 a question, GPT-5.6 Luna at $0.0004")


# -------------------------------------------------------------------------------------------------------------- landauer

@law("landauer")
def heat_to_erase(T=300.0, bits=1.0):
    """Least heat (J) that must be given off to erase `bits` bits at temperature T (K)."""
    return bits * kB * T * log(2)


@check("landauer")
def feedback_trap():
    return heat_to_erase(300) / (kB * 300)                 # in units of kT


@curve("landauer")
def heat_curve():
    return dict(x="temperature", xunit="K", y="least heat to erase one bit", yunit="J", logx=True, logy=True,
                line=[(T, heat_to_erase(T)) for T in logspace(0.01, 1000, 30)])


# --------------------------------------------------------------------------------------------------------------- rebound

@law("rebound")
def use_after(price_ratio, elasticity=1.1):
    """How many times more is used when the price becomes price_ratio times what it was.
    elasticity: 1.1 is our reading of "just above one", Demirer, Fradkin, Tadelis, Peng 2025, short run, single models sold
    through OpenRouter and Azure."""
    return price_ratio ** (-elasticity)


def resource_after(efficiency_gain, elasticity=1.1):
    """How many times more of the resource (power, coal) is used when each use needs efficiency_gain times less of it
    and the price falls with the need. Above 1: Jevons' case."""
    return use_after(1 / efficiency_gain, elasticity) / efficiency_gain


@check("rebound")
def half_price():
    return use_after(0.5)


@curve("rebound", turn=dict(name="how strongly use answers the price (elasticity)", unit="", values=(0.3, 0.5, 0.8, 1.1, 1.5), start=1.1,
                            tell=lambda e: ("spent on it once the price is a tenth", 100 * 0.1 * use_after(0.1, e), "for each 100 before")))
def rebound_curve(e=1.1):
    return dict(x="price, as a share of the old one", xunit="share", y="use", yunit="times the old use", logx=True, logy=True,
                line=[(p, use_after(p, e)) for p in logspace(0.01, 1, 30)],
                points=[(0.5, 2 ** 0.32)], source="token-weighted elasticity 0.32, arXiv 2612.22049, OpenRouter 2024 to 2026")


# ------------------------------------------------------------------------------------------------------------- weak-link

@law("weak-link")
def speedup(part, factor):
    """How many times faster the whole is when a share `part` of its time is made `factor` times faster (Amdahl)."""
    return 1 / ((1 - part) + part / factor)


@check("weak-link")
def releases():
    # part: developers at Microsoft said 11% of their week was coding (Kumar et al., 2025 survey)
    # factor: commits up 240% with coding agents (Demirer, Musolff, Yang 2026)
    return 100 * (speedup(0.11, 3.4) - 1)


@curve("weak-link", turn=dict(name="share of all the time that this part takes", unit="of 100", values=(5, 8, 11, 20, 31), start=11,
                              tell=lambda part: ("the most the whole can gain, however fast that part gets",
                                                 100 * (speedup(part / 100, inf) - 1), "per cent")))
def amdahl_curve(part=11):
    return dict(x="how much faster the one part gets", xunit="times", y="how much faster the whole gets", yunit="times", logx=True,
                line=[(s, speedup(part / 100, s)) for s in logspace(1, 1000, 40)],
                points=[(3.4, 1.3)], source="commits 3.4 times, releases 1.3 times: Demirer, Musolff, Yang, NBER 35275")


# -------------------------------------------------------------------------------------------------------- task-automation

@law("task-automation")
def employment_points(robots_per_thousand, cheaper=0.0, taken=0.2, new=0.0):
    """Change of the employment rate (percentage points) when there are robots_per_thousand more robots for each
    thousand workers: the work made by lower costs, less the work taken over, plus the new tasks, each per robot.
    Only the sum was measured, so it stands whole in `taken`: -0.2, Acemoglu and Restrepo 2020, US commuting zones
    1990 to 2007. It is an estimate for one place and time."""
    return robots_per_thousand * (cheaper - taken + new)


def output_gain(task_share, cost_saving):
    """Hulten: per cent of output gained = per cent of output in the tasks taken over x per cent of cost saved on them."""
    return task_share * cost_saving / 100


@check("task-automation")
def germany():
    return employment_points(1)


@curve("task-automation")
def robots_curve():
    return dict(x="more robots per thousand workers", xunit="robots", y="change of the employment rate", yunit="points",
                line=[(r, employment_points(r)) for r in linspace(0, 8, 17)],
                points=[(1, 0.008)], source="Germany 1994 to 2014, effect of one robot per thousand: Dauth and others, JEEA 2021, Table 4")


# ---------------------------------------------------------------------------------------------------------- agent-bargain

@law("agent-bargain")
def first_share(d_first, d_second):
    """Share of the gain that goes to whoever offers first, when offers go to and fro and each round of waiting leaves
    the first d_first and the second d_second of what there was (Rubinstein 1982)."""
    return (1 - d_second) / (1 - d_first * d_second)


def buyer_share(d_buyer, d_seller):
    """The buyer's share, averaged over who speaks first."""
    return (first_share(d_buyer, d_seller) + (1 - first_share(d_seller, d_buyer))) / 2


@check("agent-bargain")
def patient_buyer():
    return 100 * buyer_share(0.9, 0.4)


@curve("agent-bargain", turn=dict(name="what the seller keeps after a round of waiting", unit="of 1", values=(0.5, 0.7, 0.8, 0.9, 0.95), start=0.9,
                                  tell=lambda seller: ("share of a buyer who keeps 0.9 each round",
                                                       100 * buyer_share(0.9, seller), "per cent of the gain")))
def bargain_curve(seller=0.9):
    return dict(x="what the buyer keeps after a round of waiting", xunit="share", y="buyer's share of the gain", yunit="share",
                line=[(d, buyer_share(d, seller)) for d in linspace(0.3, 0.98, 30)],
                points=[(0.4, 0.402), (0.7, 0.513), (0.9, 0.515)],
                source="Liang and Xu, arXiv 2608.07538: nine language models bargaining with each other")


# ------------------------------------------------------------------------------------------------------------ power-queue

@law("power-queue")
def wait(in_line, served_per_year):
    """Mean years in a line that neither grows nor shrinks: how much stands in it over how much leaves it in a year (Little).
    For a line that grows, it is the wait of whoever joins last, if the yearly output stays as it is; more output shortens it."""
    return in_line / served_per_year


@check("power-queue")
def turbines():
    return wait(122, 4 * 5)                                # GE Vernova Q3 2026: 122 GW under contract, 5 GW shipped in the quarter


@curve("power-queue", turn=dict(name="how much is shipped", unit="GW a year", values=(10, 15, 20, 30, 40), start=20,
                                tell=lambda shipped: ("wait of who orders now, with 122 GW in line", wait(122, shipped), "years")))
def queue_curve(shipped=20):
    return dict(x="what stands in line", xunit="GW", y="wait for the last in line", yunit="years",
                line=[(q, wait(q, shipped)) for q in linspace(10, 200, 30)],
                points=[(122, 5.0)], source="line: GE Vernova Q3 2026; wait: Wood Mackenzie, 2025, market average")


# --------------------------------------------------------------------------------------------------------------- goodhart

@law("goodhart")
def true_value(score, mean, reliability):
    """What to expect of the thing itself, or of a second measurement, for one that was picked for its score.
    reliability: the share of the spread of scores that is real difference, 0 to 1."""
    return mean + reliability * (score - mean)


@check("goodhart")
def four_best_batters():
    # first 45 times at bat, 1970: mean of 18 players .265, the four best .367; reliability .209 worked out by
    # Efron and Morris from those first 45 alone (on their arcsine scale; used here on the plain averages)
    four = (0.400 + 0.378 + 0.356 + 0.333) / 4
    return true_value(four, 0.2654, 0.209)


@curve("goodhart", turn=dict(name="part of the spread that is real difference", unit="of 100", values=(0, 20.9, 50, 80, 100), start=20.9,
                             tell=lambda real: ("rest of the season for the one who began with .400 (he made .346)",
                                                true_value(0.4, 0.2654, real / 100), "")))
def batters(real=20.9):
    first = [.400, .378, .356, .333, .311, .311, .289, .267, .244, .244, .222, .222, .222, .222, .222, .200, .178, .156]
    rest = [.346, .298, .276, .222, .273, .270, .263, .210, .269, .230, .264, .256, .303, .264, .226, .285, .316, .200]
    return dict(x="batting average over the first 45 tries", xunit="average", y="over the rest of the season", yunit="average",
                line=[(u, true_value(u, 0.2654, real / 100)) for u in linspace(0.15, 0.41, 20)],
                points=list(zip(first, rest)), source="Efron and Morris 1975, Table 1, 18 players, season 1970")


# ----------------------------------------------------------------------------------------------------------------- koomey

@law("koomey")
def per_joule(years, e0, doubling=1.57):
    """Computing done per joule, `years` after it was e0.
    doubling: Koomey, Berard, Sanchez, Wong 2011, fitted to computers of 1946 to 2009."""
    return e0 * 2 ** (years / doubling)


@check("koomey")
def green500_2026():
    return per_joule(16, 1.684)                            # GFlop/s per watt: first of the Green500, November 2010 to November 2026


@curve("koomey", turn=dict(name="time for one doubling", unit="years", values=(1.57, 2, 2.6, 3, 4), start=1.57,
                           tell=lambda T: ("the most frugal large computer of November 2026 (in truth: 73 billion)",
                                           per_joule(16, 1.684, T), "billion operations a second per watt")))
def green_curve(T=1.57):
    return dict(x="year", xunit="year", y="most frugal large computer", yunit="GFlop/s per W", logy=True,
                line=[(t, per_joule(t - 2010.87, 1.684, T)) for t in linspace(2010.87, 2026.87, 33)],
                points=[(2010.87, 1.684), (2011.46, 2.097), (2026.87, 73.28)], source="Green500 lists, November 2010, June 2011, November 2026")


# --------------------------------------------------------------------------------------------------------- compute-growth

@law("compute-growth")
def training_compute(years, c0, factor=4.5):
    """Computing spent on the largest training run, `years` after it was c0.
    factor: Epoch AI, May 2024, notable models 2010 to 2024, "4-5x per year" (frontier language models: about 5)."""
    return c0 * factor ** years


@check("compute-growth")
def gpt_6_astra():
    return training_compute(2.74, 5e25) / 1e26             # Gemini Ultra, 6 December 2023, to GPT-6 Astra, 3 September 2026


@curve("compute-growth", turn=dict(name="growth of the largest run", unit="times a year", values=(2, 3, 4.5, 7, 10), start=4.5,
                                   tell=lambda factor: ("the largest run of September 2026, against December 2023 (in truth: 19 times)",
                                                        training_compute(2.74, 1, factor), "times")))
def compute_curve(factor=4.5):
    return dict(x="year", xunit="year", y="largest training run", yunit="FLOP", logy=True,
                line=[(t, training_compute(t - 2023.93, 5e25, factor)) for t in linspace(2020.0, 2028.0, 33)],
                points=[(2023.2, 2e25), (2023.93, 5e25), (2025.52, 5e26), (2026.67, 9.4e26)],
                guess=True, source="Epoch AI estimates: GPT-4, Gemini Ultra, Grok 4, GPT-6 Astra")
