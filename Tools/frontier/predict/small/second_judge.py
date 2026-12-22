"""Asks Jev, as a second judge, how much of a buyer's work would stop without each thing that a researcher says it needs, in each of the seven Trees (experiment 12). The question and the five answers are those of ../../judge_needs.py; the year and the land stand in the state.
Only names, what each does, the year and the land are sent. Answers are kept in second-judge.json; nothing in the app changes. Run: python3 second_judge.py [--dry]"""
import json
import os
import sys
import time
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
sys.path[:0] = [HERE, HERE + '../../', HERE + '../../../']
import trees                                              # noqa: E402
from judge_needs import STOPS, stops                      # noqa: E402
OUT = HERE + 'second-judge.json'


def main():
    T, _ = trees.inputs()
    done = json.load(open(OUT, encoding='utf-8')) if os.path.exists(OUT) else {}
    todo = {}
    for y, (ids, nodes, links, works) in T.items():
        for l in links:
            k = f"{y}/{l['from']}>{l['to']}"
            if k not in done:
                todo.setdefault((y, l['to']), {})[k] = nodes[l['from']]
    print(sum(map(len, todo.values())), 'needs to ask in', len(todo), 'requests;', len(done), 'answered before')
    if '--dry' in sys.argv:
        (y, b), q = next(iter(todo.items()))
        print(json.dumps(state(T, y, b)), json.dumps([question(n) for n in q.values()][:1]))
        return
    import jev
    assert jev.available()

    def ask(job):
        (y, b), q = job
        keys = list(q)
        for wait in (2, 6, 15, None):
            try:
                a = jev.call_jev(state(T, y, b), {f'need{i}': question(q[k]) for i, k in enumerate(keys)})
                return {k: round(a[f'need{i}']['score'], 3) for i, k in enumerate(keys)}
            except RuntimeError as e:
                if wait is None:
                    print('not answered:', y, b, str(e)[:200])
                    return {}
                time.sleep(wait)
    with ThreadPoolExecutor(16) as pool:
        for r in pool.map(ask, todo.items()):
            done.update(r)
    json.dump(done, open(OUT, 'w', encoding='utf-8'), indent=0, sort_keys=True)
    print(len(done), 'answers')


def state(T, y, b):
    n = T[y][1][b]
    return dict(year=y, land='the world' if y == 2026 else 'the United States', buyer=dict(name=n['name'], what_it_does=n.get('does') or n['name']))


def question(n):
    return stops(dict(name=n['name'], does=n.get('does') or n['name'])) | {'instructions': stops(dict(name=n['name'], does=n.get('does') or n['name']))['instructions'].replace('Suppose nobody in the world could', 'It is the year in `year`. Suppose nobody in the world could')}


if __name__ == '__main__':
    main()
