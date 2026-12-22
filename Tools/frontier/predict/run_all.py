"""The three rounds in their order: python3 run_all.py
Round one (run.py), round two (laws/run.py), round three (combine/run.py). Stops at the first thing that is wrong.
At the end: is the file for the app the one of predict.sha256, and are all texts still as they were? With `write` behind it, predict.sha256 is written anew."""
import hashlib
import os
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
TEXTS = ['METHOD.md', 'laws/LAWS.md', 'combine/COMBINE.md', 'combine/PREDICTION.md']


def sha(f):
    with open(HERE + f, 'rb') as x:
        return hashlib.sha256(x.read()).hexdigest()


if __name__ == '__main__':
    t0, before = time.time(), {f: sha(f) for f in TEXTS}
    for f in ('run.py', 'laws/run.py', 'combine/run.py'):
        print(f'---- {f}', flush=True)
        if subprocess.run([sys.executable, HERE + f]).returncode:
            sys.exit(f'{f} stopped')
    print(f'---- {time.time() - t0:.0f} seconds in all')
    new, changed = sha('combine/predict.json'), [f for f in TEXTS if sha(f) != before[f]]
    if 'write' in sys.argv[1:]:
        with open(HERE + 'predict.sha256', 'w', encoding='utf-8') as x:
            x.write(new + '  combine/predict.json\n')
    with open(HERE + 'predict.sha256', encoding='utf-8') as x:
        old = x.read().split()[0]
    print('the file for the app is the one of predict.sha256' if new == old else f'THE FILE FOR THE APP IS ANOTHER ONE: {new[:16]}, not {old[:16]}')
    print('no text has changed' if not changed else f'CHANGED: {", ".join(changed)}')
    sys.exit(new != old or bool(changed))
