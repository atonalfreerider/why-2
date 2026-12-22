"""The seven Trees as build_chain.py sees them just before it counts their heights: what `levels()` is given. Changes nothing."""
import contextlib
import io
import json
import os
import sys
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
sys.path.insert(0, HERE + '../../')
import build_chain as C                                   # noqa: E402


def inputs():
    """year -> (ids, nodes, links, works), exactly as levels() gets them; and the heights the app shows"""
    real, out, shown = C.levels, {}, {}

    def spy(ids, nodes, links, works):
        out[spy.year] = (list(ids), nodes, [dict(l) for l in links], works)
        r = real(ids, nodes, links, works)
        shown[spy.year] = float(r[0].max())
        return r
    C.levels = spy
    try:
        with contextlib.redirect_stdout(io.StringIO()):
            for e in json.load(open(os.path.join(C.SOURCE, 'eras.json'), encoding='utf-8'))['eras']:
                spy.year = e['year']
                C.build(C.era(e), False, e['year'], e.get('partOfWorld'))
            spy.year = 2026
            C.build(C.read(), False)
    finally:
        C.levels = real
    return out, shown


if __name__ == '__main__':
    T, S = inputs()
    for y in T:
        ids, nodes, links, works = T[y]
        print(y, len(ids), 'things', len({(n.get('inside') or k) for k, n in nodes.items()}), 'kinds', len(links), 'needs', S[y])
