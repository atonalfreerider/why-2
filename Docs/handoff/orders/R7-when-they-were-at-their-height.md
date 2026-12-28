# R7: when were the 240 famous at their height?
From track 1, 22 December 2026, written out anew on 28 December · for track 4, then track 2 · done, 28 December 2026

**Question.** For each of the 240 people in `Assets/Resources/Data/figures.json`: from which year to which year did this person decide, teach, make or win most of what they are remembered for?

**What hangs on it.** The road of a famous life on the clock rises and falls with a model of age and sex. So Oprah Winfrey stands highest in 1977. The card says that it is the model's curve; it is still the wrong picture of the actors this clock is about.

**The rule, written before anybody looked.**
- `from`, `to`: whole years of the person's life (BCE as minus). Whoever ruled: the years in which they ruled in their own right in the highest office they ever held, all of them, not the "good" ones. Commanders who never ruled: from the first to the last of their great campaigns. Those who taught a faith: the years of public teaching.
  Scientists, thinkers, writers, artists, inventors, economists, reformers, explorers: from the first to the last of the works, voyages or acts that the first paragraphs of an encyclopedia name. Athletes and entertainers: the years at the top of the list that counts in their field.
- `rise`: the first year in which many people who had never met them knew or obeyed them: the first office, the first known work, the first title. Never later than `from`; if nobody knows, the same as `from`.
- What came after death does not count. `to` is never later than the year of death, or 2026.
- `basis`: `reported` where a page gives the dates, `study` where a study does, `estimate` where you had to decide which works count or where nobody knows, with the reason in `how`. Nobody is left out; for legends an estimate with `disputed: true`.

**What exactly.** One row each: `id, rise, from, to, on (reign, office, campaigns, teaching, works, voyages, top of a list), basis, source, url, read, how, disputed`.

**Good enough.** One page opened for each person. The twenty most disputed are marked.

**Check.** A second reader opens every link of the disputed ones and one in five of the others. A script: 240 rows, born <= rise <= from <= to <= died, nobody at the height below the age of 5, and the ten earliest and ten latest ages looked at one by one.

**Then, in the app** (track 2): the road of a famous life keeps the model's curve for the age as its base, and what lifts it above others comes with the person's own years: it grows from `rise` to `from`, stays until `to`, and goes down slowly after. The card says "At the height: 1986 to 2011" and, where it is an estimate, "≈".

## Answer
Done on 28 December 2026. All 240 rows with page and reason: [R7.json](../../../Tools/frontier/research/orders/R7.json); `Tools/frontier/heights.py` puts the years into `figures.json` and checks them.

**Came out.** 154 rows are *reported*, 86 *estimate*; 45 are marked as disputed (the order asked for twenty; the readers found more). 99 heights are reigns, 95 the years of works, 20 of teaching. Donald Trump 2017 to 2026, Elon Musk 1995 to today, Oprah Winfrey 1986 to 2011.

**Three readings the rule needed.** Whoever came to a throne as a child is at the height from the year in which nobody else ruled in their name (Akbar 1560, Louis XIV 1661, Mehmed II 1451, Emperor Wu of Han 135 BCE; of Tutankhamun no regent is named). A new title on the same throne is no new office (Charlemagne, Napoleon). A gap in office lies inside the span (Churchill, Trump).

**What looks odd and is the rule's doing.** Famous acts can lie before the height: Jefferson's Declaration, Caesar's war in Gaul, Bismarck's three wars, Newton's year of 1665. "First to last work named" stretches some far: Rosa Parks 1943 to 1987, Einstein 1905 to 1939.

**Second reader.** Opened 84 of the 240 (all 45 disputed, 39 others) and mended five: Einstein, Locke, Freud, Sagan, Wilbur Wright.

**Thin.** One page of the English Wikipedia for each person, mostly its first paragraphs. For much of antiquity nobody knows the years.

**In the app.** A famous life begins like any other of its sex and age, is lifted from `rise` on, stands highest from `from` to `to` (by prominence, woman and man alike), and keeps less than half of that lift 25 years after.
