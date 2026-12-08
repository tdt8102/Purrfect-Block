"""Phase 0 design check: does the core shape library close under partial clears?

For every core shape and every possible clear mask (a clear removes whole local
rows and/or whole local columns of the cat), split the remainder into
4-connected fragments and check each fragment exists in the library.
Run: python3 -I Tools/phase0/shape_library_check.py
"""
from itertools import combinations
from collections import Counter

def norm(cells):
    mr = min(r for r, c in cells); mc = min(c for r, c in cells)
    return tuple(sorted((r - mr, c - mc) for r, c in cells))

def rot90(cells):  # clockwise
    return [(c, -r) for r, c in cells]

def mirror(cells):
    return [(r, -c) for r, c in cells]

def orientations(cells, rotations=4, mirrored=False):
    out, cur = set(), list(cells)
    for _ in range(rotations):
        out.add(norm(cur)); cur = rot90(cur)
    if mirrored:
        cur = mirror(cells)
        for _ in range(rotations):
            out.add(norm(cur)); cur = rot90(cur)
    return out

def rect(h, w): return [(r, c) for r in range(h) for c in range(w)]

# family name -> (base cells, include mirror)
FAMILIES = {
    "Single":      (rect(1, 1), False),
    "Short":       (rect(1, 2), False),
    "Long":        (rect(1, 3), False),
    "Stretch":     (rect(1, 4), False),
    "ExtraLong":   (rect(1, 5), False),
    "Chubby":      (rect(2, 2), False),
    "BigChubby":   (rect(3, 3), False),
    "Sleeping":    (rect(2, 3), False),
    "CurledMini":  ([(0, 0), (1, 0), (1, 1)], False),          # L tromino
    "Curled":      ([(0, 0), (1, 0), (2, 0), (2, 1)], True),   # L + J tetromino
    "Relaxing":    ([(0, 0), (0, 1), (0, 2), (1, 1)], False),  # T
    "Twisted":     ([(0, 1), (0, 2), (1, 0), (1, 1)], True),   # S + Z
    "BigCurled":   ([(0, 0), (1, 0), (2, 0), (2, 1), (2, 2)], False),  # 5-cell corner
}
LIB = {}
for name, (cells, mir) in FAMILIES.items():
    for o in orientations(cells, mirrored=mir):
        LIB[o] = name
print("library orientations:", len(LIB))
print("per family:", dict(Counter(LIB.values())))

def components(cells):
    left, comps = set(cells), []
    while left:
        stack, comp = [left.pop()], []
        while stack:
            r, c = stack.pop(); comp.append((r, c))
            for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                n = (r + d[0], c + d[1])
                if n in left: left.remove(n); stack.append(n)
        comps.append(comp)
    return comps

def subsets(xs):
    for k in range(1, len(xs) + 1):
        yield from combinations(xs, k)

total = unresolved = 0
frag_hist = Counter()
for shape in sorted(LIB):
    rows = sorted({r for r, c in shape}); cols = sorted({c for r, c in shape})
    masks = set()
    for R in [()] + list(subsets(rows)):
        for C in [()] + list(subsets(cols)):
            if not R and not C: continue
            masks.add(frozenset((r, c) for r, c in shape if r in R or c in C))
    for cleared in masks:
        total += 1
        rem = [x for x in shape if x not in cleared]
        for comp in components(rem):
            frag_hist[len(comp)] += 1
            if norm(comp) not in LIB:
                unresolved += 1
                print("UNRESOLVED", LIB[shape], sorted(cleared), norm(comp))
print("scenarios:", total, "unresolved fragments:", unresolved)
print("fragment size histogram:", dict(sorted(frag_hist.items())))
