"""Trade and markets."""
from core import *


# supply and demand
@law("supply-demand")
def price_ratio(s, es=0.10, ed=0.14):
    """New price over old when a share s of supply is lost. es, ed: short-run slopes of supply and demand (size, not sign).
    Defaults are for crude oil, fitted by Caldara, Cavallo and Iacoviello (2019) to shocks before 2016."""
    return (1 - s) ** (-1 / (es + ed))


@check("supply-demand")
def oil_2026():
    shut_in, world = 6.674, 80.91           # million barrels of crude a day, EIA STEO December 2026: tables 1 and 3d (late 2025)
    return 100 * (price_ratio(shut_in / world) - 1)


@curve("supply-demand", turn=dict(name="what other suppliers add when the price rises by 10%", unit="per cent", values=(0.3, 0.5, 1, 2, 4), start=1,
                                  tell=lambda more: ("rise of the price when a tenth of the oil is lost",
                                                     100 * (price_ratio(0.1, es=more / 10) - 1), "per cent")))
def oil_curve(more=1):
    lost = linspace(0, 12, 40)
    return dict(x="share of world crude lost", xunit="%", y="rise of the price", yunit="%",
                names=("supply and demand give way", "only demand gives way"),
                line=[(s, 100 * (price_ratio(s / 100, es=more / 10) - 1)) for s in lost],
                second=[(s, 100 * (price_ratio(s / 100, es=0) - 1)) for s in lost],
                points=[(8.25, 45.6)], source="EIA Short-Term Energy Outlook, December 2026; FRED, Brent monthly")


# Nash: the 2 x 2 mix
@law("nash")
def mix(a=0.699, b=0.929, c=0.950, d=0.583):
    """How often the kicker takes his natural side so that the keeper gains nothing by guessing.
    a, b: chance to score on the natural side (keeper guesses it, keeper goes wrong); c, d: other side (keeper goes wrong, guesses it).
    Defaults: Palacios-Huerta (2003), professional penalty kicks (0.58, 0.95, 0.93, 0.70 in Easley and Kleinberg, chapter 6;
    Tuyls and others print a as 0.670, which does not give the mix he published, 61.5 of 100)."""
    return (c - d) / ((c - d) + (b - a))


def keepers_mix(a=0.699, b=0.929, c=0.950, d=0.583):
    """The same for the keeper: how often he dives to the kicker's natural side so that neither side is the better one to kick to."""
    return (b - d) / ((b - d) + (c - a))


@check("nash")
def later_kicks():
    return 100 * mix()


@curve("nash", turn=dict(name="goals on the kicker's natural side when it is guessed", unit="of 100", values=(50, 60, 69.9, 80, 90), start=69.9,
                         tell=lambda a: ("the keeper is hardest to beat if he dives there in", 100 * keepers_mix(a / 100), "of 100 kicks")))
def keeper_share(a=69.9):
    a, b, c_, d = round(a / 100, 3), 0.929, 0.950, 0.583
    dives = linspace(0, 100, 101)
    return dict(x="how often the keeper dives to the kicker's natural side", xunit="of 100 kicks", y="chance to score", yunit="%",
                names=("to his natural side", "to the other side"),
                line=[(q, 100 * (q / 100 * a + (1 - q / 100) * b)) for q in dives], second=[(q, 100 * (q / 100 * c_ + (1 - q / 100) * d)) for q in dives])


# Akerlof
@law("hidden-knowledge")
def lemons(gamma=0.0, delta=4.0, beta=3.0):
    """Share of goods sold when buyers name the price and quality is spread evenly from 0 to 1.
    Seller's own use is worth beta*Q, buyer's gamma + delta*Q (the laboratory market of Kirstein and Kirstein)."""
    if delta >= 2 * beta:
        price = beta
    else:
        price = min(beta, gamma * beta / (2 * beta - delta))
    return price / beta


@check("hidden-knowledge")
def lab_lemons():
    return 100 * lemons()


@curve("hidden-knowledge", turn=dict(name="what the worst one is worth, against the best", unit="of 100",
                                     values=(0, 10, 20, 30, 50), start=0,
                                     tell=lambda worst: ("goods sold where quality is worth a third more to buyers",
                                                         100 * lemons(3 * worst / 100), "per cent")))
def lemons_curve(worst=0):
    return dict(x="what a buyer gets for each unit the seller's own use is worth", xunit="times", y="share of goods sold", yunit="%",
                line=[(r, 100 * lemons(3 * worst / 100, 3 * r, 3)) for r in linspace(1, 3, 81)],
                points=[(4 / 3, 31)], source="Kirstein and Kirstein 2007, repeated treatment")


# Spence
@law("signalling")
def wage_gap(high=50, low=10, cost_high=9, cost_low=45):
    """Gap in pay that a sign can carry: the difference in worth, if the sign is cheap enough for the able and too dear for the rest.
    Defaults: the laboratory market of Kubler, Muller and Normann."""
    gap = high - low
    return gap if cost_high < gap < cost_low else 0.0


@check("signalling")
def lab_gap():
    return wage_gap()


@curve("signalling")
def signal_curve():
    return dict(x="cost of the sign to the less able", xunit="points", y="gap in pay the sign can carry", yunit="points",
                line=[(c_, wage_gap(cost_low=c_)) for c_ in linspace(10, 70, 121)],
                points=[(45, 18.4)], source="Kubler, Muller and Normann, IZA DP 1794, table 1")


# owner and agent
@law("agent-owner")
def best_share(noise, r=1.0, c_=1.0):
    """Holmstrom-Milgrom: the share of each extra unit of output that should ride on the measure."""
    return 1 / (1 + r * c_ * noise)


@check("agent-owner")
def piece_rates(total_gain=44.0, from_effort=0.5):
    """Per cent more output from piece rates, same people: Lazear (2000) found 44% in all at a windscreen firm, about half of it effort."""
    return total_gain * from_effort


@curve("agent-owner")
def share_curve():
    return dict(x="noise in measuring the work, times dislike of risk", xunit="", y="share of extra output to pay the worker", yunit="",
                line=[(s, best_share(s)) for s in linspace(0, 6, 61)])


# Coase
@law("firm-boundary")
def make_inside(cost_inside, price, dealing_cost):
    """1 if the firm does it itself, 0 if it buys."""
    return 1.0 if cost_inside < price + dealing_cost else 0.0


@check("firm-boundary")
def owned_suppliers_that_send_nothing():
    """A plant owned to spare buying supplies its owner: the share with no shipments inside is nought."""
    return 100 * (1 - make_inside(cost_inside=1.0, price=1.0, dealing_cost=0.1))


@curve("firm-boundary")
def boundary_curve():
    """Tasks whose cost inside lies evenly between half and one and a half times the price outside."""
    return dict(x="cost of dealing outside", xunit="% of the price", y="share of tasks bought outside", yunit="%",
                line=[(t, 100 * min(1, max(0, 1.5 - 1 - t / 100))) for t in linspace(0, 60, 31)])


# Cournot
@law("few-sellers")
def cournot_total(n, a=100.0, c_=1.0):
    """Total brought to market by n like sellers when buyers take a minus the price and a unit costs c."""
    return n * (a - c_) / (n + 1)


@check("few-sellers")
def duopoly():
    return cournot_total(2)


@curve("few-sellers", turn=dict(name="cost of making one (nobody pays above 100)", unit="", values=(1, 10, 20, 40, 60), start=1,
                                tell=lambda cost: ("the price with two sellers", 100 - cournot_total(2, c_=cost), "")))
def sellers_curve(cost=1):
    return dict(x="number of sellers", xunit="", y="amount and price", yunit="of 100", names=("brought to market", "price"),
                line=[(n, cournot_total(n, c_=cost)) for n in linspace(1, 8, 36)],
                second=[(n, 100 - cournot_total(n, c_=cost)) for n in linspace(1, 8, 36)],
                points=[(2, 59.36), (3, 73.47), (4, 77.26), (5, 86.21)], source="Huck, Normann and Oechssler, rounds 1 to 25")


# Solow
@law("production-growth")
def growth_per_hour(g_A=1.81 ** (1 / 40) - 1, share_capital=1 / 3):
    """Long-run growth of output per hour (per year). Defaults from Solow (1957), US 1909-1949:
    output from the same inputs rose about 81%, capital's share of income about a third."""
    return g_A / (1 - share_capital)


@check("production-growth")
def since_1947():
    return 100 * growth_per_hour()


KNOW_HOW = 100 * (1.81 ** (1 / 40) - 1)                                # per cent a year, Solow 1957


@curve("production-growth", turn=dict(name="growth of know-how", unit="per cent a year", values=(0.5, 1, KNOW_HOW, 2, 2.5), start=KNOW_HOW,
                                      tell=lambda g: ("time in which output per hour doubles",
                                                      log(2) / log(1 + growth_per_hour(g / 100)), "years")))
def output_per_hour(g=KNOW_HOW):
    pts, level, last = [(1947, 1.0)], 1.0, 1947
    for end, rate in ((1973, 2.7), (1980, 1.4), (1990, 1.6), (2001, 2.1), (2007, 2.8), (2019, 1.5), (2026, 2.3)):
        level *= (1 + rate / 100) ** (end - last)
        last = end
        pts.append((end, level))
    return dict(x="year", xunit="", y="output per hour, 1947 = 1", yunit="times", logy=True,
                line=[(t, (1 + growth_per_hour(g / 100)) ** (t - 1947)) for t in linspace(1947, 2026, 80)],
                points=pts, source="US Bureau of Labor Statistics, average rates between business-cycle peaks, chained")


# Wright
@law("learning-curve")
def unit_cost(x, x0, c0, rate=0.20):
    """Cost of one unit after x in all have been made, from c0 at x0. rate: share saved per doubling.
    0.20 is Swanson's long-quoted figure for solar modules (Our World in Data gets 0.193 on 1976 to 2019)."""
    return c0 * (x / x0) ** log2(1 - rate)


@check("learning-curve")
def solar_2025():
    return unit_cost(3100, 46, 2.05)


@curve("learning-curve", turn=dict(name="saved each time the total ever made doubles", unit="per cent", values=(10, 15, 20, 30, 40), start=20,
                                   tell=lambda saved: ("price of a watt after 3,100 GW (in truth: 0.09 euros)",
                                                       unit_cost(3100, 46, 2.05, saved / 100), "euros")))
def solar_curve(saved=20):
    return dict(x="solar modules ever made", xunit="GW", y="price of a watt", yunit="euros of 2025", logx=True, logy=True,
                line=[(x, unit_cost(x, 46, 2.05, saved / 100)) for x in logspace(0.01, 4000, 50)],
                points=[(0.0065, 31), (46, 2.05), (260, 0.65), (820, 0.23), (3100, 0.09)],
                source="Fraunhofer ISE, Photovoltaics Report, read off the chart")


# Bass
@law("adoption-curve")
def bass_sales(t, p=0.018, q=0.67, m=37.4):
    """Sales per year t years after the start (same unit as m). Defaults: Bass's fit to US colour television, 1963 to 1965."""
    e = exp(-(p + q) * t)
    return m * (p + q) ** 2 / p * e / (1 + q / p * e) ** 2


@check("adoption-curve")
def colour_tv_1968():
    return bass_sales(1968 - 1963)


@curve("adoption-curve", turn=dict(name="how strongly owners draw in others (q)", unit="", values=(0.3, 0.5, 0.67, 0.8, 1), start=0.67,
                                   tell=lambda q: ("time until sales are highest", log(q / 0.018) / (0.018 + q), "years")))
def tv_curve(q=0.67):
    return dict(x="year", xunit="", y="colour sets sold", yunit="million a year",
                line=[(t, bass_sales(t - 1963, q=q)) for t in linspace(1963, 1972, 46)],
                points=[(1963, 0.7), (1964, 1.35), (1965, 2.5), (1967, 5.22), (1968, 5.83), (1969, 5.52), (1970, 4.82), (1971, 6.18)],
                source="Bass 1969 (1963 to 1965); Television Digest, February 1969 (1967, 1968) and January 1972 (1969 to 1971)")


# quantity theory
@law("money-prices")
def price_rise(money_ratio, output_ratio, speed_ratio=1.0):
    """New price level over old: M V = P Y."""
    return money_ratio * speed_ratio / output_ratio


@check("money-prices")
def us_2019_2026():
    return 100 * (price_rise(23297.5 / 15279.5, 24663.36 / 20985.448) - 1)


@curve("money-prices", turn=dict(name="new money, against what was really added", unit="times as much", values=(0.5, 0.75, 1, 1.5, 2), start=1,
                                 tell=lambda f: ("rise of prices from late 2019 to late 2026",
                                                 100 * (price_rise(1 - f + f * 23297.5 / 15279.5, 24663.36 / 20985.448) - 1), "per cent")))
def price_path(f=1):
    # year, M2 (billion dollars), real GDP (billion chained dollars): FRED quarterly means / months around the point
    rows = [(2019.9, 15279.5, 20985.448), (2022.1, 21706.0, 21945.682), (2026.7, 23297.5, 24663.36)]
    line = []
    for (t0, m0, y0), (t1, m1, y1) in zip(rows, rows[1:]):
        for t in linspace(t0, t1, 10):
            w = (t - t0) / (t1 - t0)
            line.append((t, 100 * (price_rise(1 - f + f * (m0 + w * (m1 - m0)) / rows[0][1], (y0 + w * (y1 - y0)) / rows[0][2]) - 1)))
    return dict(x="year", xunit="", y="prices above late 2019", yunit="%", line=line,
                points=[(2019.9, 0.0), (2022.1, 10.3), (2026.7, 29.7)], source="FRED: CPIAUCSL; the line from M2SL and GDPC1")


# Baumol
@law("cost-disease")
def price_factor(pay_factor, productivity_factor=1.0):
    """How many times dearer a service gets when pay rises pay_factor times and its output per hour productivity_factor times."""
    return pay_factor / productivity_factor


@check("cost-disease")
def personal_care():
    return price_factor(32.86 / 12.71)


PAY = 100 * ((32.86 / 12.71) ** (1 / 29) - 1)                           # per cent a year, as pay rose


def _pay(w):
    """How many times pay rises in 29 years at w per cent a year; at PAY just as it did."""
    return 32.86 / 12.71 * ((1 + w / 100) / (1 + PAY / 100)) ** 29


@curve("cost-disease", turn=dict(name="how fast pay rises elsewhere", unit="per cent a year", values=(1, 2, PAY, 4, 5), start=PAY,
                                 tell=lambda w: ("a haircut of 20 dollars, 29 years on", 20 * price_factor(_pay(w)), "dollars")))
def cost_curve(w=PAY):
    """Price after 29 years against the yearly gain of output per hour in the service, pay rising by w per cent a year."""
    return dict(x="yearly gain of output per hour in the service", xunit="%", y="price after 29 years", yunit="times",
                line=[(g, price_factor(_pay(w), (1 + g / 100) ** 29)) for g in linspace(0, 3, 31)])


# Zipf for firms
@law("firm-sizes")
def firms_at_least(s, known_number=135.0, known_size=100.0, zeta=1.059):
    """Number of firms with at least s employees, from the number at another size. zeta: Axtell (2001), US census of 1997.
    Default anchor: 135 thousand US private firms with 100 or more, first quarter 2026 (BLS)."""
    return known_number * (s / known_size) ** (-zeta)


@check("firm-sizes")
def giants():
    return firms_at_least(1000)


@curve("firm-sizes")
def size_curve():
    return dict(x="size of firm, at least", xunit="employees", y="number of US firms", yunit="thousand", logx=True, logy=True,
                line=[(s, firms_at_least(s)) for s in logspace(1, 3000, 40)],
                points=[(1, 5610), (5, 2373), (10, 1369), (20, 710), (50, 277), (100, 135), (250, 51), (500, 25), (1000, 12)],
                source="US Bureau of Labor Statistics, table G, first quarter 2026")


# Pareto
@law("wealth-tail")
def top_share(q, known_share=29.0, known_q=0.01, alpha_=1.49):
    """Share (per cent) of the richest fraction q, from that of another fraction. alpha: Klass and others, Forbes 400, 1988-2003."""
    return known_share * (q / known_q) ** (1 - 1 / alpha_)


@check("wealth-tail")
def top_tenth_of_one():
    return top_share(0.001)


@curve("wealth-tail", turn=dict(name="how fast fortunes thin out (Pareto's power)", unit="", values=(1.3, 1.4, 1.49, 1.7, 2), start=1.49,
                                tell=lambda a: ("share of the richest one in 1,000", top_share(0.001, alpha_=a), "per cent of all wealth")))
def tail_curve(a=1.49):
    return dict(x="richest part of households", xunit="%", y="share of all wealth", yunit="%", logx=True, logy=True,
                line=[(q, top_share(q / 100, alpha_=a)) for q in logspace(0.01, 10, 40)],
                points=[(0.1, 12.9), (1.0, 29.0)], source="Federal Reserve distributional financial accounts, third quarter 2026")


# Metcalfe
@law("network-value")
def network_value(n, n0=1.23, v0=7.87, power=2):
    """Value of a network of n members, from v0 at n0. Defaults: Facebook 2013, billions of members and dollars of revenue."""
    return v0 * (n / n0) ** power


@check("network-value")
def facebook_2023():
    return network_value(3.07)


@curve("network-value")
def network_curve():
    return dict(x="monthly users of Facebook", xunit="billion", y="revenue of its owner", yunit="billion dollars", logx=True, logy=True,
                line=[(n, network_value(n)) for n in logspace(1.0, 3.5, 30)],
                points=[(1.23, 7.87), (3.07, 134.9)], source="Facebook results for 2013; Meta results for 2023")


# ideas
@law("ideas-harder")
def research_productivity(t, k=0.053):
    """Research productivity t years on, as a share of today's. k: Bloom, Jones, Van Reenen and Webb (2020), US economy as a whole."""
    return exp(-k * t)


@check("ideas-harder")
def halving_years():
    return solve(lambda t: research_productivity(t) - 0.5, 0, 200)


@curve("ideas-harder", turn=dict(name="how fast ideas get harder to find", unit="per cent a year", values=(2, 3.5, 5.3, 7, 10), start=5.3,
                                 tell=lambda k: ("time in which research must double for steady growth", 100 * log(2) / k, "years")))
def ideas_curve(k=5.3):
    return dict(x="year", xunit="", y="what one unit of research effort buys, 1950 = 1", yunit="times", logy=True,
                line=[(t, research_productivity(t - 1950, k / 100)) for t in linspace(1950, 2030, 41)])


# gravity
@law("gravity-trade")
def trade_flow(y_i, y_j, distance, g=1.0, exponent=1.0):
    """Trade between two economies of output y_i and y_j at a distance. exponent: 1, the plain gravity form."""
    return g * y_i * y_j / distance ** exponent


@check("gravity-trade")
def suez():
    """Per cent fall of trade for one per cent longer route."""
    return 100 * (1 - trade_flow(1, 1, 1.0001) / trade_flow(1, 1, 1)) / 0.01


@curve("gravity-trade", turn=dict(name="how strongly distance counts (its power)", unit="", values=(0.5, 0.75, 1, 1.25, 1.5), start=1,
                                  tell=lambda e: ("trade with a like country twice as far away",       # not a longer way between the same two
                                                  100 * trade_flow(1, 1, 2, exponent=e), "for each 100 with the nearer one")))
def distance_curve(e=1):
    return dict(x="distance, compared with before", xunit="times", y="trade, compared with before", yunit="times", logx=True, logy=True,
                line=[(d, trade_flow(1, 1, d, exponent=e)) for d in logspace(0.25, 4, 30)])


# compounding
@law("compounding-luck")
def leveraged_year(index_return, swings, times=3, borrow=0.0168, fee=0.009):
    """Return over a year of a fund that holds `times` the daily move of an index with this yearly return and these swings (standard
    deviation). Defaults: borrowing at the federal funds rate of 2022, fees of about 0.9%."""
    lg = times * log(1 + index_return) - (times**2 - times) / 2 * swings**2 - (times - 1) * borrow - fee
    return exp(lg) - 1


@check("compounding-luck")
def fund_2022():
    return 100 * leveraged_year(-0.3238, 0.3243)


@curve("compounding-luck", turn=dict(name="how many times the index's daily move the fund makes", unit="", values=(2, 2.5, 3, 4, 5), start=3,
                                     tell=lambda f: ("100 dollars in it, after a year of 32% swings that led nowhere",
                                                     100 * (1 + leveraged_year(0, 0.3243, f)), "dollars")))
def swing_curve(f=3):
    return dict(x="size of the index's swings in the year", xunit="%", y="result of the fund when the index loses 32%", yunit="%",
                line=[(s, 100 * leveraged_year(-0.3238, s / 100, f)) for s in linspace(0, 60, 31)],
                points=[(32.43, -79.1)], source="Nasdaq, December 2022; Chartrow, TQQQ returns")


# narrow places
@law("choke-point")
def loss_of_whole(gone, share=1.0, theta=0.0):
    """Share of output lost when a share `gone` of one input is missing. share: the input's weight in costs; theta: how easily other
    things stand in (0: not at all, then the loss is the share gone; 1: the loss is about share times gone)."""
    if theta == 0:
        return gone
    if theta == 1:
        return 1 - (1 - gone) ** share
    rho = (theta - 1) / theta
    return 1 - (1 - share + share * (1 - gone) ** rho) ** (1 / rho)


@check("choke-point")
def japan_2011():
    gone = 0.5
    return loss_of_whole(gone, theta=0) / gone


@curve("choke-point", turn=dict(name="how easily something else stands in (0: never)", unit="", values=(0, 0.05, 0.1, 0.2, 0.5), start=0.1,
                                tell=lambda theta: ("world output lost when a quarter of the oil is gone",
                                                    100 * loss_of_whole(0.25, 0.025, theta), "per cent")))
def stop_curve(theta=0.1):
    """World output when oil is lost: oil about 2.5% of all spending, hard to replace (theta 0.1)."""
    return dict(x="share of the oil that is gone", xunit="%", y="share of world output lost", yunit="%",
                line=[(x, 100 * loss_of_whole(x / 100, share=0.025, theta=theta)) for x in linspace(0, 50, 51)])


# stars
@law("stars-and-luck")
def pay_factor(typical_size_factor, own_size_factor=None, spread=2 / 3, gamma_=1.0):
    """How many times pay rises when the typical large firm grows typical_size_factor times (and the own firm as much, unless said).
    spread (beta/alpha) and gamma: Gabaix and Landier (2008)."""
    own = typical_size_factor if own_size_factor is None else own_size_factor
    return typical_size_factor ** spread * own ** (gamma_ - spread)


@check("stars-and-luck")
def before_1970():
    return pay_factor(3.5)


@curve("stars-and-luck")
def pay_curve():
    return dict(x="growth of the typical large firm", xunit="times", y="growth of top pay", yunit="times",
                line=[(s, pay_factor(s)) for s in linspace(1, 7, 25)],
                points=[(3.5, 1.01), (6, 6)], source="Frydman and Saks, 1936 to 1970; Gabaix and Landier, 1980 to 2003")


# random walk
@law("random-walk-prices")
def stays_top_half(years):
    """Chance that one with no skill and no memory is in the top half `years` times running."""
    return 0.5 ** years


@check("random-walk-prices")
def four_years():
    return 100 * stays_top_half(4)


@curve("random-walk-prices", turn=dict(name="size of the top group", unit="of 100 funds", values=(10, 25, 33, 50, 75), start=50,
                                       tell=lambda top: ("of 10,000 funds, those in it four years running by luck alone",
                                                         round(10000 * (top / 100) ** 4), "")))
def persistence_curve(top=50):
    return dict(x="years running in the top group (counted: top half)", xunit="years", y="funds still there", yunit="%", logy=True,
                line=[(n, 100 * (top / 100) ** n) for n in linspace(1, 5, 17)],
                points=[(1, 58.7), (2, 6.9), (3, 5.1), (4, 4.5)], source="S&P US Persistence Scorecard 2025, as quoted by Genuine Impact")


# debt
@law("debt-spiral")
def debt_path(d0, years, growth=0.039, deficit=2.4):
    """Debt over output (per cent) after `years`, if output in money grows by `growth` a year and the deficit, interest included,
    stays at `deficit` per cent of output. Defaults: the United States in 2015."""
    d = d0
    for _ in range(int(years)):
        d = d / (1 + growth) + deficit
    return d


def debt_after(d0, growths, deficits):
    """The same sum, year by year, with growth of output in money and deficits (per cent) as they came."""
    d = d0
    for g, s in zip(growths, deficits):
        d = d / (1 + g / 100) + s
    return d


# the United States 2016 to 2025, FRED (A191RP1A027NBEA, FYFSGDA188S): debt_after(74.3, GROWTH_US, DEFICIT_US) gives 94.6
GROWTH_US = (2.8, 4.3, 5.3, 4.3, -0.8, 11.1, 9.7, 6.8, 5.6, 5.0)
DEFICIT_US = (3.12, 3.39, 3.77, 4.57, 14.65, 11.67, 5.28, 6.09, 6.24, 5.75)


@check("debt-spiral")
def from_2015():
    return debt_path(74.3, 10)


@curve("debt-spiral", turn=dict(name="deficit, interest included", unit="per cent of output", values=(0, 2.4, 4, 6, 8), start=2.4,
                                tell=lambda deficit: ("debt in 2025, reckoned from 2015 (in truth: 98 per cent)",
                                                      debt_path(74.3, 10, deficit=deficit), "per cent of output")))
def debt_curve(deficit=2.4):
    return dict(x="year", xunit="", y="US federal debt held by the public", yunit="% of output",
                line=[(2015 + n, debt_path(74.3, n, deficit=deficit)) for n in range(0, 16)],
                points=[(2015, 74.3), (2025, 98.1)], source="FRED, FYGFGDQ188S, fourth quarters")


# comparative advantage
@law("comparative-advantage")
def who_sells(cost_a1, cost_a2, cost_b1, cost_b2):
    """With costs of goods 1 and 2 at home and abroad: 'a' or 'b' sells good 1, whichever gives up less of good 2 to make it."""
    return "a" if cost_a1 / cost_a2 < cost_b1 / cost_b2 else "b"


@check("comparative-advantage")
def japan_years():
    """Years from 1868 to 1875 in which the law says Japan's imports are dearer at its old prices than its exports: every one in
    which it trades freely."""
    home_sells = who_sells(1, 2, 2, 1) == "a"
    return len(range(1868, 1876)) if home_sells else 0
