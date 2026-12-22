"""Everything in the right order: python3 run.py
Stops at the first thing that is wrong. The results are the same to the last byte every time."""
import os
import resource
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
STEPS = ['backtest.py', 'export.py', 'test_no_peek.py', 'write_results.py', 'check.py']          # the tests of the single laws are run by hand: trials.py main | here | variants | together | voice, trials_*.py, ten.py (trials_two.py after main)


def work():
    """seconds that processors have spent on the steps so far"""
    r = resource.getrusage(resource.RUSAGE_CHILDREN)
    return r.ru_utime + r.ru_stime


if __name__ == '__main__':
    t0 = time.time()
    for s in STEPS:
        t, w = time.time(), work()
        r = subprocess.run([sys.executable, HERE + s], cwd=HERE, capture_output=True, text=True)
        print(f'{s:<17}{time.time() - t:6.1f} seconds, {work() - w:4.0f} of processor time', flush=True)
        if r.returncode:
            sys.exit(r.stdout + r.stderr)
        if s in ('test_no_peek.py', 'check.py'):
            print('   ' + '\n   '.join(r.stdout.strip().split('\n')[-2 if s != 'check.py' else 0:]))
    print(f'all together     {time.time() - t0:6.1f} seconds, {work():4.0f} of processor time; {os.cpu_count()} processors, {os.getloadavg()[1]:.0f} programs wanted them in the last five minutes')
