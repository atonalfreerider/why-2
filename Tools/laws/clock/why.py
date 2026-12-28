"""Why the winner won: written on 27 December 2026 after the scores, from the second readers' work on each case. Not part of the plan, and no proof.

For each clock: `moment` (the scene; it must hold for every year this clock can be set to), `why` (one sentence for the screen), `more` (what stayed true and what broke), `turned` (what decided):

    known    a number that decides was known from somewhere else than from the curve itself
    form     the winner has the right form: it knows how the thing behaves
    drift    the numbers themselves changed; whoever kept closest to the newest number won
    chance   there was next to nothing to be told beforehand

and `held`: whether the reason given in the plan held (yes, half, no).
"""
WHY = {
    "helium": dict(turned="known", held="yes", moment="One second after the start. All matter is a hot soup of loose particles.",
                   why="It knows when the balance between two particles breaks, and how fast one of them decays.",
                   more="Both speeds were measured in the laboratory. Of 100 heavy particles 24 are neutrons after a second, 12 when helium forms. Those make 24 in 100 by weight; 24.6 were found."),
    "sky-warmth": dict(turned="known", held="yes", moment="Light sets out from galaxies far away, up to almost twelve billion years ago.",
                       why="Space stretches the light on its way, and nothing else happens to it.",
                       more="It needs two numbers: how warm the sky is here, and how far each light was stretched. Both are read off elsewhere."),
    "galaxy-ring": dict(turned="known", held="yes", moment="380,000 years after the start. The soup clears, and the last sound wave stops where it is.",
                        why="The distance was fixed in that one moment and has only been stretched since.",
                        more="Take the dark matter out and the same law misses by a third. A small rest of 2.5 in 100 is not explained."),
    "elements": dict(turned="form", held="half", moment="1871. Mendeleev lays out his cards; some places stay empty.",
                     why="Weight climbs step by step, so the two next in weight tell more than the table.",
                     more="The table wins only where a property comes round again: the warmth at which an element melts. I had thought that it would win everywhere."),
    "comet": dict(turned="known", held="half", moment="1986. The comet has just passed. We run the pull of the Sun and the planets backward.",
                  why="Its year swings between 74 and 79 years with the pull of the planets, and only this law knows where they stood.",
                  more="It misses by 65 days on average over 2,200 years. Most of that is the push of the comet's own gas, which it leaves out."),
    "tides": dict(turned="known", held="yes", moment="San Francisco. One year of water levels is known.",
                  why="The beats of its waves come from the sky, not from the harbour.",
                  more="A hundred years on it misses by 19 cm, by 8 without the rise of the sea itself. A wave read off the water alone is half a turn wrong after fifty years."),
    "weather": dict(turned="form", held="half", moment="Twelve towns, any day from 1990 to 2024.",
                    why="It joins two true things: the seasons come back, and today's odd warmth lives on for a while.",
                    more="It helps for about three days, not a week as I had said. From the fifth day on nothing beats the usual for the date."),
    "sunspots": dict(turned="form", held="half", moment="Some year since 1800. We know how many spots the Sun has had since 1700.",
                     why="The spots come and go in rounds of about eleven years; nine remembered years tell where in the round we stand.",
                     more="That holds for five years. Farther on, 'the same as eleven years ago' is better. The rounds keep no strict time, so a fixed wave fails."),
    "quakes": dict(turned="chance", held="half", moment="New Year in any year since 1930. How often will the Earth shake?",
                   why="A draw. Great quakes come nearly by chance; only their usual number drifts a little.",
                   more="Nothing is owed: after quiet years there are not more quakes. The last ten years are as good a guide as all years together."),
    "ice-ages": dict(turned="known", held="yes", moment="Up to 800,000 years ago. The ice comes and goes.",
                     why="One thing about the future is known: how high the summer Sun will stand.",
                     more="Take that away and the law loses. It leads ten and twenty thousand years ahead. How the ice answers the Sun is only half known."),
    "warming": dict(turned="known", held="half", moment="1940 to 2010. How warm will the Earth be?",
                    why="How much a doubling of the gas warms was reckoned from physics, before the warming could be seen.",
                    more="What it had wrong was how fast the gas would rise. With the gas that really came the miss is a third of the simple guess's; without it, half."),
    "amino": dict(turned="known", held="yes", moment="2023. A capsule brings home dust from the small planet Bennu.",
                  why="Bennu is a stone like others, so older stones are the best guide.",
                  more="A law of what each building block costs gets the order right but says too much of the heavy ones. With the amounts counted another way it would win."),
    "yeast": dict(turned="form", held="half", moment="1913. Yeast grows in a flask of sugar water.",
                  why="The slowing down is in the curve early, and the ceiling it points to held.",
                  more="At a quarter of the way it already saw the ceiling. Doubling went on and on: 8,700 where 660 came. The numbers were smoothed before they were printed."),
    "reindeer": dict(turned="drift", held="half", moment="An island in the Bering Sea. Twenty-five reindeer were set down here in 1911.",
                     why="Nobody won. The herd stood still, leapt to 2,046 and starved, and none of it could be read in the counts.",
                     more="What decided was the lichen they ate. It is not in the curve, so no curve could know."),
    "flu-school": dict(turned="form", held="half", moment="January 1978. The flu goes round a school of 763 boys.",
                       why="It is the only law that can turn round: whoever has had it does not get it again.",
                       more="The number of boys tells it that the fever must end, not when. On the fourth and fifth day it was wrong; after the top it was the nearest, though still 1.4 to 2.2 times off."),
    "measles": dict(turned="form", held="half", moment="England, 1953 to 1965. Every other winter is a bad one.",
                    why="A draw of two: 'the same as two years ago', and a law of how children are used up and born again.",
                    more="A great year uses up the children, the next one is quiet. The law that reckons this saw the first years better, the copy the later ones."),
    "lynx": dict(turned="form", held="yes", moment="Canada, 1850 to 1930. Trappers bring in the skins of the lynx.",
                 why="The numbers go up and down in rounds of ten years, and the line itself shows where we stand.",
                 more="Remembering two years is best for two years ahead, the steady wave is best after that. The height of the next peak nobody knew."),
    "wolves": dict(turned="chance", held="half", moment="An island in Lake Superior with wolves and moose, counted since 1959.",
                   why="Nobody really won. The great swings came from outside: a sickness, a hard winter, wolves brought in by people.",
                   more="Knowing the moose helps a little to foretell the wolves, not the other way round."),
    "bacteria": dict(turned="form", held="yes", moment="A flask in a laboratory. Every day the bacteria get fresh food and breed on.",
                     why="Better can always be bettered a little: each gain makes the next one smaller, but there is no last one.",
                     more="The rival law named a best form four times, and four times the bacteria went past it. At two clocks it had fitted the past better."),
    "finches": dict(turned="known", held="half", moment="Two islands in the Galápagos, after a drought. Only some finches are left.",
                    why="How much the survivors differed, and how much of it is passed on, was known before the young hatched.",
                    more="It shows in the great changes only. Leave one drought out, and it is a draw."),
    "moths": dict(turned="drift", held="half", moment="England. The air grows clean, the dark moth stands out.",
                  why="The last few years were the best guide, because the force itself was growing.",
                  more="The law of selection has the right form. But the yearly loss went from 4 to 19 in 100, and a fit over fifteen years mixes the old force with the new."),
    "sea-life": dict(turned="drift", held="half", moment="Some moment in the last 450 million years. The seas are full of shells.",
                     why="For ages the number hardly moved, and every curve through the whole past was off on the first day.",
                     more="Growth that feeds itself fits the whole past best and foretells worst. Great deaths hit all laws alike."),
    "genera": dict(turned="known", held="no", moment="1,500 kinds of shells and ammonites. Which will still be there in ten million years?",
                   why="Those that are old mostly belong to groups that last long.",
                   more="Not age protects, but the family. I had said that the widely spread last; the way 'still there' has to be counted hides whether that is true."),
    "farming": dict(turned="chance", held="half", moment="The first fields lie in the Near East, and they spread.",
                    why="A draw. One kilometre a year is right while the fields are on the move, and wrong before and after.",
                    more="The wave needs new land. When it reached the sea it had nowhere to go, and nobody had told the law."),
    "people-long": dict(turned="drift", held="no", moment="1700 to 1950. There are more people every year.",
                        why="Growth changed slowly, so the last pace was the best guide.",
                        more="The famous curves were held back by a thousand slow years: for 1950 they said 1.3 billion, 2.5 billion came."),
    "people-now": dict(turned="drift", held="half", moment="1960 to 2010. The United Nations count by age.",
                       why="The last pace wins the count, because the reckoning by age is silent twice.",
                       more="Where the reckoning by age speaks it is three times nearer after twenty years and seven times after thirty: whoever will be grown up is born already."),
    "empires": dict(turned="chance", held="yes", moment="600 BCE to 1500. 168 empires.",
                    why="A draw. Age says nothing; about 34 of 100 end in any hundred years.",
                    more="Ends come in bunches. Of the 26 empires of 1200 both laws expected 20 to last a hundred years; 12 did. The Mongols came."),
    "incomes": dict(turned="chance", held="half", moment="1900 to 2010. What will people earn in twenty years?",
                    why="Close to a draw. A country's own lead mostly fades, so the pace of all is as good as its own.",
                    more="Of a lead held for twenty years about a tenth lasted. Catching up was the best law at twenty years, and one wrong clock, 2010, sank it."),
    "democracies": dict(turned="known", held="half", moment="1920 to 2010. Which democracies will last?",
                        why="Rich ones last: of 100 rich ones 96 were still there ten years on, of 100 poor ones 61.",
                        more="How old a democracy is adds almost nothing once its income is known."),
    "leaders": dict(turned="known", held="half", moment="New Year, 1900 to 2010. Who will still be in office?",
                    why="It asks which office it is, not who holds it.",
                    more="Whoever is not voted out and has lasted five years is there five years later in 65 of 100 cases. In democracies it is 20 to 26 of 100, whatever they did."),
    "chiefs": dict(turned="chance", held="no", moment="2000 to 2016. Who will still lead the firm?",
                   why="Nobody won. Up to the tenth year the chance is nearly the same, however long somebody has been there.",
                   more="Three of four are said to be there after five years, but many ends were never noted. These data are too weak for more."),
    "firms": dict(turned="chance", held="half", moment="2012 to 2020. 724 American firms.",
                  why="A firm's own last growth says little; all firms together say a bit more.",
                  more="The fastest fifth grew by 37 in 100 in one year, by 18 the next, by 9 the year after. The middle firm grows by 5."),
    "margins": dict(turned="drift", held="no", moment="2012 to 2020. What does a firm keep of a dollar?",
                    why="Every firm keeps to a level of its own.",
                    more="The best fifth kept 26 cents, and 21 five years later. I had thought that rivals would take it back to the usual. They hardly did."),
    "homes": dict(turned="form", held="half", moment="Radio, fridge, telephone, internet: 45 new things spread through America.",
                  why="Close to a draw. 'In the end all have it' is right far ahead, wrong near by.",
                  more="A ceiling read off the beginning of a curve comes out too low. A ceiling of 100 comes out too high for one in three things."),
    "learning": dict(turned="form", held="no", moment="Solar panels, wind power, hard disks: what is made more often gets cheaper.",
                     why="Prices keep better time with how much was made than with the calendar.",
                     more="Solar grew faster after 2000, and only the law that counts what is made could know it. Without solar it is a draw."),
    "chips": dict(turned="known", held="yes", moment="1976 to 2015. How many switches will fit on a chip?",
                  why="A number set down in 1975, 'twice as many every two years', stayed true for forty-five years.",
                  more="A whole trade worked to keep it. The S-curve saw an end in every pause: in 2000 it said 69 million for 2010, and 2.3 billion came."),
    "thinking": dict(turned="drift", held="half", moment="2023 to 2026. How long a task can a machine do alone?",
                     why="The pace itself quickened, so the newest number with the newest pace came closest.",
                     more="The steady doublings were too slow at first and mostly too slow again in 2024. Only eleven truths: this decides nothing yet."),
    "prices": dict(turned="chance", held="half", moment="1980 to 2020. What will copper, wheat and oil cost?",
                   why="What everybody can know is in the price already.",
                   more="The usual level itself moves: the middle price fell by 34 in 100 in the ten years after 1980 and rose by 82 after 2000. Who bet on 'back to normal' lost."),
    "elections": dict(turned="known", held="yes", moment="1950 to 2023. The governing parties stand again.",
                      why="Whoever governs loses a little, nearly everywhere.",
                      more="71 of 100 lost votes, 4.4 points on average. The rule says 2.25, which is too little by now."),
}


if __name__ == "__main__":
    import collections
    import json
    import pathlib
    import sys
    here = pathlib.Path(__file__).resolve().parent
    sys.path.insert(0, str(here))
    from plan import CASES
    ids = [c["id"] for c in CASES]
    assert set(WHY) <= set(ids), set(WHY) - set(ids)
    print("without a why:", [i for i in ids if i not in WHY])
    print("what decided:", dict(collections.Counter(w["turned"] for w in WHY.values())), " the plan's reason held:", dict(collections.Counter(w["held"] for w in WHY.values())))
    r = json.loads((here / "results.json").read_text())
    for t in ("known", "form", "drift", "chance"):
        print(t, [(i, round(min(v["ratio"] for k, v in r[i]["laws"].items() if v.get("ratio")), 2)) for i in WHY if WHY[i]["turned"] == t])
