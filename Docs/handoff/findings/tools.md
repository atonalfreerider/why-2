# Tools and data: what is still open
State: 27 December 2026. From one reader of the scripts and one who tried to refute them, on 22 December, both in a clean copy of the repository; gone through again on 27 December. (Package G.)

## Open, worst first

### 1. The tile "Your life" has no picture (small; read)
`UI/HudViews.cs:165` asks for `Assets/Resources/UI/views/life-story.jpg` (512 by 288). **Why open:** the picture is made elsewhere. Take it with the invented profile `Assets/Resources/Data/personal/sample-profile.json`, never with a real one: the repository is public.

### 2. A clone shows no text until the font is there (decision of the owner)
Git leaves out `Assets/TextMesh Pro` (4.2 MB, Unity's own files with the font Liberation Sans, OFL). README tells the step; `look.py build` and `.worktreeinclude` take care of worktrees. Committing the folder would end it.

## Repaired since
- 22 December: names of the judged file in `build.py`; "The Earth forms" in `Tools/causes/build.py`; the limit of half a year in `build_moats.py`; the comment on `loss` in `ChainNet.cs`; 147 everyday needs in `Docs/DATA.md`.
- 27 December: a request to Jev that fails no longer throws away the other answers. The frontier's judging scripts save what was answered into their own files; `judge-companies.py`, `judge-purchases.py`, `judge-actor-priors.py` and `links.py`, whose files are written whole, keep it in `Tools/.jev-kept/` until the file is written (git shows the folder, so a worktree that holds paid answers is not removed unnoticed). Both ask only for what is missing the next time. `analyze.py` keeps the scores it got and names the rest; run again, it asks for all of them. `Tools/laws/today` and `Tools/laws/reads` are locked and were not looked at.
- 27 December: `Tools/personal/analyze.py`, which reads one's own life story, sends nothing to anyone unless it is started with `--ask-jev`, and writes only what the story tells. Until then it sent chapters, finances and motives by itself, and filled gaps with invented numbers.
- 27 December: `judge-purchases.py` writes its file on Linux too (every run there ended in `KeyError: 'answers'`). `jev.call` counts an answer that lacks one of its questions as a failure, as it does a lost line or a timeout. `judge_needs.py` prints its list also when a request was refused.
- 27 December: a run of these scripts that is stopped keeps what it was answered (not so `analyze.py`, which writes at its end). In the frontier's scripts an answer that came after a slower one is saved only when that one is in. All of this was tried with a stand-in for the network; no real call was made.
- 27 December: `land.py` keeps the places of the committed `land.json` and looks for new ones only with `--layout`. A run stops where lands would grow into each other in the old places (new shares of power), and `--layout` always makes the outlines anew, so an old cache no longer breaks it. From a clean copy all eight data files with places in them come out byte for byte. The turned octaves of `vnoise()` are not to be "repaired": today's ground was cut with them.
- 27 December: the check in `build_companies.py` reads the figures of `RING` and of `STATE` against `control.json` and no longer passes over a firm that the file lacks. For "over 84%" one holder must have that or up to three more. It prints the figures of four firms that are not there (Ecopetrol, Itaú, Kyivstar, Safaricom): each has its filing or announcement in `research/companies.json`, and none was changed.
