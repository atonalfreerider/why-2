"""Everything of the third round in the right order: python3 run.py
Stops at the first thing that is wrong. On one machine the results are the same to the last byte every time.
The engine itself is not run here: its programs and results are those of the second round (place.py says where). Run that one first."""
import os
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
STEPS = ['average.py', 'why.py', 'turning.py', 'more.py', 'examples.py', 'hand_over.py', 'test_no_peek.py', 'second.py', 'recount.py', 'write_up.py', 'check.py']

if __name__ == '__main__':
    t0 = time.time()
    for s in STEPS:
        t = time.time()
        r = subprocess.run([sys.executable, HERE + s], cwd=HERE, capture_output=True, text=True)
        print(f'{s:<17}{time.time() - t:6.1f} seconds', flush=True)
        if r.returncode:
            sys.exit(r.stdout + r.stderr)
        if s in ('test_no_peek.py', 'second.py', 'recount.py', 'check.py'):
            print('   ' + '\n   '.join(r.stdout.strip().split('\n')[-1 if s != 'check.py' else 0:]))
    print(f'all together     {time.time() - t0:6.1f} seconds; {os.cpu_count()} processors, {os.getloadavg()[1]:.0f} programs wanted them in the last five minutes')
