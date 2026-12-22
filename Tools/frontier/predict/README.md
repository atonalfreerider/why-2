# The forecaster

Turn the year back, use only what was known then, forecast 1 to 25 years ahead, and compare with what came. Three rounds, each with its own text and its own checks.

**Read first:** `combine/PREDICTION.md` (two pages: what it can do and what it cannot).

| folder | what it is | its text |
|---|---|---|
| `.` | round one: causes, weighed by the past | `METHOD.md` |
| `laws/` | round two: nine laws of competition, tested. **Its engine makes the forecasts the app shows** | `laws/LAWS.md` |
| `combine/` | round three: is the plain average of four simple forecasters better? No. Writes the file for the app | `combine/COMBINE.md`, its plan `COMBINE-PLAN.md` |
| `data/`, `laws/data/` | the numbers, and where they come from; among them the yearly accounts of 15,974 firms | `data/README-series.md`, `data/README-shocks.md`, `data/CORRECTIONS.md`, `laws/data/README-firms.md` |
| `laws/trials/` | what each law did when it was tried (`laws/trials*.py`, `laws/ten.py`; run by hand, not needed again) | |
| `pace/` | how long does a pace last? One fading time for each kind is no law (22 December 2026) | `pace/PACE.md`, its plan `PLAN.md` |
| `stops/` | the rule "what if it stops" on 22 real stops, with thrift and with a price: neither helps | `stops/STOPS.md`, `PLAN.md` |
| `small/` | four small tests: market and moats, peak and floor, wider ranges, the length of the chain | `small/SMALL.md`, `PLAN.md` |
| `register/` | what we said about the future, locked, to be settled from 2027 on | `register/README.md` |
| `app/` | the app's side: names, colours and short words for the picture | |

## Run

Python 3 with numpy, nothing else. Every path is worked out from the place of the file. Outside this folder the programs read `Assets/Resources/Data/economy/` (industries, history, circuit), `Assets/Resources/Data/frontier/companies.json` and `Tools/frontier/research/moat/laws.json` (the names of the nine laws stand in the file for the app: change one there, and the fingerprint changes).

```
python3 run_all.py            all of the following, in this order: about 9 minutes on 8 processors

python3 run.py                round one     about 2 minutes
python3 laws/run.py           round two     about 3 1/2 minutes
python3 combine/run.py        round three   about 3 1/2 minutes; writes combine/predict.json
```

Each run stops at the first thing that is wrong. The order matters: round three reads the results of round two, and one table compares with round one. On one machine the results are the same to the last byte every time; `predict.sha256` holds the fingerprint of the file for the app. (Another processor or another numpy may round a last digit otherwise. Then the fingerprint differs, but all checks must still pass.) After a change that is meant, `python3 run_all.py write` writes the fingerprint anew.

Then the file goes into the app (seconds):

```
python3 app/dress.py combine/predict.json ../../../Assets/Resources/Data/frontier/predict.json
```

`dress.py` changes no forecast. It adds what the picture needs (`tests.py` and `finish.py` belong to it).

The four newer folders are not part of `run_all.py`. Each runs by itself in seconds to minutes; the first line of each script says how. Their `PLAN.md` were fixed before the first score (`sha256sum -c PLAN.sha256`).

## What is not here

* What a run makes again (`.gitignore` lists it): results, tables, and the file for the app itself.
* The downloaded pages and tables, and the programs that first collected the numbers from them (`build_*.py` and others that `data/README-*.md` names). So `prepare.py`, `laws/build_data.py` and `laws/trials_firms.py` cannot run here; they show how the numbers were put together.
* Small programs of the workshop that the logs mention (`work/`, `log.py`, `prediction.py`, `sheet.py`).

## Do not edit by hand

* The plans: `COMBINE-PLAN.md`, part 1 of `LAWS.md`, the head of `COMBINE.md`. They were fixed before the first score, and the checks know their fingerprints.
* Part 3 of `LAWS.md`, parts 3 to 5 of `COMBINE.md`, and `PREDICTION.md`: `laws/write_results.py` and `combine/write_up.py` write them, with every number from the results.
