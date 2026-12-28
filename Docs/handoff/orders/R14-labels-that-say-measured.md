# R14: numbers in the Tree that say "measured" and are not
From track 1, 22 December 2026 · for track 4 · done, 28 December 2026 · small

**Question.** Which numbers in the Tree carry `basis: measured` though only the press, an outsider or the firm itself told them?

**What hangs on it.** The promise that "≈" stands before everything that is not counted. While looking for the sources of the register we met these; none was looked for on purpose, so there will be more:

- `chain.json`, sales of OpenAI (a newspaper), DeepSeek and Mistral (a page that estimates private firms): marked *measured*. xAI: a yearly pace worked out from one contract that starts in December.
- Shares that a firm claims for itself: ASML 100 of 100 of the finest light machines, Arm 99 of 100 of phones. True or not, nobody independent counted them.
- SMIC is worth $54bn by one way of counting its two kinds of shares and about 79 by another. Say which one we show, and use the same way for all firms with two listings.
- `build_future.py`, "US and China truce ends … ≈25% in January 2027": on 17 December 2026 China's ministry said that the truce would be extended. Find both statements, their dates, and the new end if there is one.
- That fewer of NVIDIA's chips go to China: is it the American rule, or did NVIDIA stop by itself? Our card says the first; we read the second.

**What exactly.** For every row of `chain.json` with `basis: measured`: who counted it? Office, audited accounts, or a listed firm's report stay *measured*. All others become *reported* or *estimate*, as defined in part 1 of [4-research.md](../4-research.md). Change the source files, not `chain.json`. Then list which cards change, for track 2.

**Good enough.** All rows with a private firm or a market share; of the others one in five.

**Check.** A second reader takes twenty at random.

## Answer
Done on 28 December 2026. Rows with source and date: [R14.json](../../../Tools/frontier/research/orders/R14.json).

**Came out.** Of the 152 things of `chain.json`, all marked *measured* before, 49 still are, 82 are *estimate*, 21 *reported*. Of the 21 links marked *measured* 3 are left. Market shares in `moats.json`: 7 *measured* (counted by an office), 51 *estimate*, 42 *reported*, 72 *derived*.

**The five points.**
- OpenAI *reported*; DeepSeek *reported* (its page quotes the press); Mistral *estimate*; xAI *estimate* (47 is a pace from a contract).
- Shares that firms claim for themselves (ASML, Arm, Tokyo Electron and others) are no longer *measured*.
- SMIC: `chain.json` showed $53.8bn (all shares at the Hong Kong price, by that site's own note), the list of firms $82.3bn. Both now show $82.3bn (21 December); that each class is priced in its own market there is inferred, not stated. The other firms with two listings already used this source.
- Truce: on 17 December China's ministry said it would be extended; on 23 December the United States announced six months, on 24 December China confirmed: to 10 July 2027. The card says so. The 25% was the old guess carried to July; track 1 judged it anew on the same day: the pause had four ends since May 2025 (12 August and 10 November 2025, 10 November 2026, 10 January 2027) and was made longer before each, so (0 + 1) of (4 + 2), 17%.
- NVIDIA: both. Licences are American law, China held purchases back, and NVIDIA says in its quarterly report that it announced in November 2026 that it ships H200 to China no longer.

**Cards that change, for track 2.** The app prints no label on a thing's card; only the law panel says "Measured by" or "Counted from". `shareIs` in `moats.json` is read and shown nowhere, so no "≈" appears before a share that is not counted. Visible changes: SMIC's value and what China's state and its chip fund hold in it; the sentence on NVIDIA under the United States; the truce card of the coming years.
- *reported*: telecoms, medical-devices, fertiliser, tractors, cargill, seeds-pesticides, openai, silicon-wafers, zeiss-smt, trumpf, deepseek, germanium, water, code, active-ingredients, glass, roads, drones, plastics, sea-cables, railways
- *estimate*: shops, builders, supermarkets, insurers, banks, hospitals, schools, restaurants, electricity, meat-dairy, carmakers, clothes, fuel, landlords, oil, health-insurers, medicines, universities, electronics, airlines, steel, furniture, drug-distributors, grain, natural-gas, arms-makers, coal, sun-and-wind, television, grid, servers, samsung, gold, copper, cement, chips-ordinary, phones-and-pcs, data-centres, grain-traders, aluminium, sk-hynix, social-media, games, bytedance, soy, clouds, memory, anthropic, batteries, cooling-and-power-gear, chip-tools, ai-models, cxmt, optical-links, cards, xai, chip-packing, phosphate, fabs, gas-turbines, search, transformers, chip-substrates, design-software, lithium, silicon-metal, uranium, chip-gases, photomasks, photoresist, tungsten, helium, rare-earths, tantalum, gallium, mistral, ai-researchers, farmland, ports, asset-managers, suez-canal, taiwan-strait

**Second reader, 28 December 2026.** Twenty rows at random (seed 14) and the rows of listed firms. One of the twenty was wrong (the phone maker's share is IDC's, not the company page's), so were six more among the shares: CXMT, Walmart's part in supermarkets, soy, Kyivstar and iFood are estimates of market researchers, Shopify's 14% is its own claim. All seven are mended. The cause: the label followed the row's main source where the share had another one.

**Thin.** Not opened: the two US Geological Survey pages in the twenty (quartz, germanium; refused), the WHO report (left to the first reader), and among listed firms several that refused, timed out, were too large or could not be read as text. No web search was left. Some links hold no share at all (supermarkets, fertiliser, Costco, ASML's page on TrendForce): the labels stand, the links want another look. Pages were otherwise opened for a sample only. Zeiss and Trumpf are *reported* because no audit was found. Profit and value beside a sales figure share its one label. Margins were not looked at. In `chain-past.json` 15 rows that never had a label are now *estimate*.

