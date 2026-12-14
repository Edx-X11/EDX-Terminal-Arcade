"""Reference answers for the arcade's C# rules, from plain Python written separately. CI fails if they change."""
import os
import random

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "vectors")
rng = random.Random(1836)
W, H = 10, 20

# ---------------------------------------------------------------- Tetris: line clears and drops on random boards
# The seven pieces as cell lists (x, y) in their spawn rotation, drawn by hand from the usual pictures
SPAWN = {0: [(0, 1), (1, 1), (2, 1), (3, 1)], 1: [(1, 0), (2, 0), (1, 1), (2, 1)], 2: [(1, 0), (0, 1), (1, 1), (2, 1)],
         3: [(1, 0), (2, 0), (0, 1), (1, 1)], 4: [(0, 0), (1, 0), (1, 1), (2, 1)], 5: [(0, 0), (0, 1), (1, 1), (2, 1)],
         6: [(2, 0), (0, 1), (1, 1), (2, 1)]}


def fits(board, cells, x, y):
    for cx, cy in cells:
        bx, by = x + cx, y + cy
        if bx < 0 or bx >= W or by >= H:
            return False
        if by >= 0 and board[by * W + bx]:
            return False
    return True


def clear(board):
    rows = [board[r * W:(r + 1) * W] for r in range(H)]
    kept = [r for r in rows if not all(r)]
    n = H - len(kept)
    return [0] * (W * n) + [v for r in kept for v in r], n


with open(os.path.join(HERE, "tetris.tsv"), "w", encoding="utf-8", newline="\n") as f:
    f.write("# board (200 digits, row 0 at the top), piece, x, y, fits at (x, y) (1/0), drop distance or -1, board after ClearLines, lines cleared.\n")
    for _ in range(300):
        board = [0] * (W * H)
        top = rng.randint(4, 19)
        for r in range(top, H):
            full = rng.random() < 0.35
            for c in range(W):
                board[r * W + c] = rng.randint(1, 7) if (full or rng.random() < 0.6) else 0
        piece = rng.randint(0, 6)
        x, y = rng.randint(-1, 8), rng.randint(-1, 12)
        cells = SPAWN[piece]
        ok = fits(board, cells, x, y)
        drop = -1
        if ok:
            drop = 0
            while fits(board, cells, x, y + drop + 1):
                drop += 1
        after, n = clear(board)
        f.write("%s\t%d\t%d\t%d\t%d\t%d\t%s\t%d\n" % ("".join(map(str, board)), piece, x, y, int(ok), drop, "".join(map(str, after)), n))

# ---------------------------------------------------------------- Minesweeper: flood reveal
with open(os.path.join(HERE, "mines.tsv"), "w", encoding="utf-8", newline="\n") as f:
    f.write("# width, height, mines (0/1 digits), cell clicked, shown after the reveal (0/1 digits), mine hit (1/0).\n")
    for _ in range(300):
        w, h = rng.randint(4, 16), rng.randint(4, 12)
        mines = [1 if rng.random() < rng.uniform(0.05, 0.3) else 0 for _ in range(w * h)]
        cell = rng.randrange(w * h)
        shown = [0] * (w * h)
        hit = mines[cell] == 1
        if hit:
            shown[cell] = 1
        else:
            seen, todo = {cell}, [cell]
            while todo:
                c = todo.pop()
                shown[c] = 1
                x, y = c % w, c // w
                around = [(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (dx or dy) and 0 <= x + dx < w and 0 <= y + dy < h]
                if any(mines[ny * w + nx] for nx, ny in around):
                    continue
                for nx, ny in around:
                    n = ny * w + nx
                    if n not in seen and not mines[n]:
                        seen.add(n)
                        todo.append(n)
        f.write("%d\t%d\t%s\t%d\t%s\t%d\n" % (w, h, "".join(map(str, mines)), cell, "".join(map(str, shown)), int(hit)))
print("vectors written")
