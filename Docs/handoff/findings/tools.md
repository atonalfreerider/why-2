# Tools and data: what is still open
State: 27 December 2026. From one reader of the scripts and one who tried to refute them, on 22 December, both in a clean copy of the repository; gone through again on 27 December. (Package G.)

## Open, worst first

### 1. Two more scripts lose paid answers when one request to Jev fails (serious; read)
`Tools/laws/links.py` (`ask`) and `Tools/personal/analyze.py` (`enrich_with_jev`) collect with `pool.map` and write only at the end. **Why open:** both lie outside package G.
**Do:** `jev.ask_each` or `jev.ask_whole`, as the other judging scripts do. `Tools/laws/today` and `Tools/laws/reads` are locked and were not looked at.

### 2. The tile "Your life" has no picture (small; read)
`UI/HudViews.cs:165` asks for `Assets/Resources/UI/views/life-story.jpg` (512 by 288). **Why open:** the picture is made elsewhere. Take it with the invented profile `Assets/Resources/Data/personal/sample-profile.json`, never with a real one: the repository is public.

### 3. A clone shows no text until the font is there (decision of the owner)
Git leaves out `Assets/TextMesh Pro` (4.2 MB, Unity's own files with the font Liberation Sans, OFL). README tells the step; `look.py build` and `.worktreeinclude` take care of worktrees. Committing the folder would end it.

## Repaired since
- 22 December: names of the judged file in `build.py`; "The Earth forms" in `Tools/causes/build.py`; the limit of half a year in `build_moats.py`; the comment on `loss` in `ChainNet.cs`; 147 everyday needs in `Docs/DATA.md`.
- 27 December: a request to Jev that fails no longer throws away the other answers. The eight scripts that the list named, `judge_people.py`, `judge-companies.py`, `judge-purchases.py` and `judge-actor-priors.py` save what was answered, name what was not, and ask only for that the next time (the last three keep it in `Tools/.jev-kept/` until their file can be written whole). `jev.call` reports a lost line or a timeout as it reports a refusal. Tried with a stand-in; no real call was made.
- 27 December: `land.py` keeps the places of the committed `land.json` and looks for new ones only with `--layout`. From a clean copy all eight data files with places in them come out byte for byte. The turned octaves of `vnoise()` are not to be "repaired": today's ground was cut with them.
- 27 December: the check in `build_companies.py` reads the figures of `RING` and of `STATE` against `control.json` and no longer passes over a firm that the file lacks. It prints the figures of four firms that are not there (Ecopetrol, Itaú, Kyivstar, Safaricom): each has its filing or announcement in `research/companies.json`, and none was changed.
