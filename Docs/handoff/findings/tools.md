# Tools and data: what is still open
From one reader of the scripts and one who tried to refute them, on 22 December 2026, both in a clean copy of the repository. (Package G.)

### 1. One failed request to Jev throws away all paid answers (serious; tested)
`judge_moats.py`, `judge_companies.py`, `judge_moves.py`, `judge_tiers.py`, `judge_web.py`, `judge_states.py` and `build_chain.py --judge` stop and save nothing when one request fails, although 9 to 71 answers had come back. `judge_needs.py` lost 135 after one timeout.
**Do:** catch errors per item as `Tools/frontier/judge_tempers.py` does, write the file, then stop with a message that names the failures; do this before the report loops (`judge_companies.py:67-69`, `judge_moves.py:77-79`), which would meet a missing item. A `finally` round the loop is not enough (it saved 8 of 71).
In `Tools/jev.py` let `call()` turn `URLError` and `TimeoutError` into `RuntimeError`, so that retries cover them. **Check** with a stand-in for `jev.call` that fails once; make no paid calls for the test.
### 2. The land's layout cannot be built again (serious; tested)
A run of `Tools/frontier/land.py` in a clean copy gives back `ground.bytes` exactly, but not `land.json`: lands move by up to 1.7 units, and `power.json`, `companies.json`, `sky.json` with them.
**Do:** let `land.py` take the positions from the committed `land.json` ("maps", in the order of its "tiles", plus `WEST` in x for "people") and compute new ones only with `--layout`. Tested: all eight data files came out byte-identical, in 76 seconds. Then the sentence in `.gitignore` about the caches is true.
Do **not** "repair" the turned octaves of `vnoise()`: today's ground was cut with them.
### 3. The tile "Your life" has no picture (small; read)
`UI/HudViews.cs:127` asks for `Assets/Resources/UI/views/life-story.jpg` (512 by 288). **Do:** take it with the invented profile `Assets/Resources/Data/personal/sample-profile.json`, never with a real one: the repository is public. Or give a tile without a picture a look of its own.
### 4. `build_companies.py` checks less than one would think (small; tested)
`checked()` counts STATE's own number as an allowed value and never reads the numbers of RING. No wrong number was found today. **Do:** compare both with `control.json` and print every stake that is not in it. Two exceptions: Airbus .26 is the sum of three stakes, and SpaceX says "over 84%" where the file has 86.1.
### 5. A clone shows no text until the font is there (decision of the owner)
Git leaves out `Assets/TextMesh Pro` (4.2 MB, Unity's own files with the font Liberation Sans, OFL). README tells the step; `look.py build` and `.worktreeinclude` take care of worktrees. Committing the folder would end it.

## Repaired on 22 December
Names of the judged file in `build.py`; "The Earth forms" in `Tools/causes/build.py`; the limit of half a year in `build_moats.py`; the comment on `loss` in `ChainNet.cs`; 147 everyday needs in `Docs/DATA.md`.
