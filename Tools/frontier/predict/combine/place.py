"""Where things lie. Every path is worked out from the place of this file.
The engine, the laws and their tests are those of the second round. They are taken from its folder (LAWS) and not copied, so there is only one engine.
To try another one, put it into a folder from_laws/ beside this file: that is looked for first."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
LAWS = next(p for p in (HERE + 'from_laws/', os.path.normpath(HERE + '../laws') + '/') if os.path.exists(p + 'engine.py'))
if LAWS not in sys.path:
    sys.path.insert(1, LAWS)                              # behind this folder, which has its own run.py, check.py, examples.py and test_no_peek.py
