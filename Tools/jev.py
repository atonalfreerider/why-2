#!/usr/bin/env python3
"""Calls Jev (TypeSafe System One) with a request file; the cross-platform twin of Tools/jev.ps1.

Usage (from the repository root):
    python3 Tools/jev.py REQUEST.json [--validate-only]

REQUEST.json holds {"state": ..., "questions": {...}} (see Tools/jev-smoke.json). Prints the answers as JSON.

The key comes from $TYPESAFE_API_KEY (a direct key, "apikey_..." -> api.typesafe.ai), $AI_GATEWAY_API_KEY
(Vercel AI Gateway), or the first line of ~/Desktop/jev-key.txt (routed by its prefix). It is never printed.
Other tools import call_jev() from here, and ask_each() to ask many things: one request that fails must not
throw away the answers to the others, which are paid for.
"""
import hashlib
import http.client
import json
import os
import sys
import urllib.error
import urllib.request
from concurrent.futures import ThreadPoolExecutor

KEY_FILES = (
    os.path.expanduser("~/Desktop/jev-key.txt"),
    os.path.expanduser("~/.secrets/api-keys/jev-key.txt"),
)
DIRECT_URL = "https://api.typesafe.ai/v1/systemone"
GATEWAY_URL = "https://ai-gateway.vercel.sh/typesafe/v1/systemone"


def _key():
    """(key, direct) or (None, False) when no credential is available."""
    k = os.environ.get("TYPESAFE_API_KEY", "").strip()
    if k:
        return k, True
    k = os.environ.get("AI_GATEWAY_API_KEY", "").strip()
    if k:
        return k, False
    for path in KEY_FILES:
        if os.path.exists(path):
            with open(path, encoding="utf-8") as f:
                k = f.readline().strip()
            if k:
                return k, k.startswith("apikey_")
    return None, False


def available():
    return _key()[0] is not None


def validate(request):
    if not isinstance(request, dict) or "state" not in request or not request.get("questions"):
        raise ValueError("Request must contain state and questions. See Tools/jev-smoke.json.")
    for name, q in request["questions"].items():
        if q.get("type") not in ("noul", "choice", "score") or "instructions" not in q:
            raise ValueError(f"Question '{name}' needs a supported type and instructions.")
        if q["type"] in ("choice", "score") and "criteria" not in q:
            raise ValueError(f"Question '{name}' needs criteria.")


def call_jev(state, questions, timeout=90):
    """Returns the response's answers dict. Raises RuntimeError without leaking the key or the state."""
    return call(state, questions, timeout)["answers"]


def call(state, questions, timeout=90):
    """Returns the whole response (answers, model, usage). Raises RuntimeError, for a network fault or a timeout as for a
    refusal, without leaking the key or the state."""
    validate({"state": state, "questions": questions})
    key, direct = _key()
    if key is None:
        raise RuntimeError("No Jev credential: set TYPESAFE_API_KEY / AI_GATEWAY_API_KEY or create ~/Desktop/jev-key.txt")
    body = {"model": "jev-latest" if direct else "typesafe-ai/jev", "state": state, "questions": questions}
    req = urllib.request.Request(DIRECT_URL if direct else GATEWAY_URL, data=json.dumps(body).encode("utf-8"),
                                 headers={"Authorization": f"Bearer {key}", "Content-Type": "application/json"},
                                 method="POST")
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            result = json.load(resp)
    except urllib.error.HTTPError as e:
        raise RuntimeError(f"Jev request failed (HTTP {e.code}). Check the key, balance and provider availability.") from None
    except (OSError, http.client.HTTPException, ValueError) as e:   # URLError, TimeoutError, a cut line, a body not JSON
        raise RuntimeError(f"Jev request failed ({type(e).__name__}).") from None
    if "answers" not in result:
        raise RuntimeError("Jev returned no answers.")
    return result


def ask_each(ask, jobs, workers, name, failed):
    """ask(job) for every job, `workers` at a time; yields the answers in the order of the jobs. A job that fails loses
    only its own answer: it is noted in `failed` as "name(job): why", and the other answers keep coming."""
    def one(job):
        try:
            return ask(job)
        except Exception as e:  # noqa: BLE001  (whatever went wrong, it is this job's alone)
            why = str(e) if isinstance(e, (RuntimeError, KeyError)) else type(e).__name__   # others may quote headers
            failed.append(f"{name(job)}: {why}")

    with ThreadPoolExecutor(workers) as pool:
        for answer in pool.map(one, jobs):
            if answer is not None:
                yield answer


def stop_if_failed(failed, asked, path):
    """To be called once the answers are written: ends the run and names what was not answered."""
    if not failed:
        return
    repo = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    more = f"\n  and {len(failed) - 20} more" if len(failed) > 20 else ""
    sys.exit(f"{len(failed)} of {asked} requests failed. The other answers are saved in {os.path.relpath(path, repo)}; "
             "run again to ask only for what is missing.\n  " + "\n  ".join(failed[:20]) + more)


def ask_whole(ask, jobs, workers, name, mark, out):
    """For a file that is written whole or not at all (`out`): returns the answer to every job, in their order, or ends
    the run. The answers of a run that ended so wait in Tools/.jev-kept/, each under its request (mark(job) is what was
    sent), and the next run asks only for the others. ask(job) returns None or raises where it got no answer."""
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), ".jev-kept", os.path.basename(out))
    kept = {}
    if os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            kept = json.load(f)
    keys = [hashlib.sha256(json.dumps(mark(j), sort_keys=True).encode("utf-8")).hexdigest() for j in jobs]
    todo = [(k, j) for k, j in zip(keys, jobs) if k not in kept]

    def one(t):
        answer = ask(t[1])
        if answer is None:
            raise RuntimeError("no answer")
        return t[0], answer

    failed = []
    for k, answer in ask_each(one, todo, workers, lambda t: name(t[1]), failed):
        kept[k] = answer
    if failed:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            json.dump(kept, f)
        stop_if_failed(failed, len(todo), path)
    if os.path.exists(path):
        os.remove(path)
    return [kept[k] for k in keys]


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    with open(sys.argv[1], encoding="utf-8") as f:
        request = json.load(f)
    validate(request)
    if "--validate-only" in sys.argv:
        print("Valid request structure. No network request made.")
        return
    print(json.dumps(call_jev(request["state"], request["questions"]), indent=2))


if __name__ == "__main__":
    main()
