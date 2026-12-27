"""Fingerprints of the plan. `python3 Tools/laws/clock/lock.py` compares; `--write` makes the lock, once."""
import hashlib
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
FILES = ["PLAN.md", "plan.py", "clock.py", "fits.py", "answers.py", "thousand.py"]
now = "\n".join(f"{hashlib.sha256((HERE / f).read_bytes()).hexdigest()}  {f}" for f in FILES) + "\n"
lock = HERE / "LOCK"
if "--write" in sys.argv:
    if lock.exists():
        sys.exit("There is a LOCK already. It is never written twice: later changes go into CHANGES.md.")
    lock.write_text(now)
    print(now)
else:
    same = lock.exists() and [r for r in lock.read_text().splitlines() if r and not r.startswith("#")] == now.splitlines()
    print("locked and unchanged" if same else "NOT what was locked")
    sys.exit(0 if same else 1)
