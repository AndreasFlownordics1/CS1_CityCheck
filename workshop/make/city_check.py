# City Check: a row of houses that are looked through one by one. Those that are fine have a check, and the mouse holds a glass over the one that is not.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

gold = shine('gold', '#ffa200', 1.5, 3.0)
white = shine('ink', '#ffffff', 1.1)

# The name

turn = math.radians(-5)
wide = 7.7
at = Vector((-0.35, -0.75, 4.62))
lit('First', 'CITY', 5.9, *CYAN, (-0.35, -0.35, 6.72), thick=0.06)
lit('Second', 'CHECK', wide, *PINK, at, turn, thick=0.058)
# The same again for the water only. In truth it would show them much lower than the picture goes.
lit('First in water', 'CITY', 5.9, *CYAN, (0.2, -0.9, 2.3), 0.0, 0.55, False)
lit('Second in water', 'CHECK', wide, *PINK, (-0.4, -0.9, 1.02), turn * 0.4, 0.5, False)

# The houses, with the lamps in their windows

LOW = 0.42
blue, violet, red = shine('cyan', '#00a2ff', 1.7, 5.0), shine('violet', '#8a3cff', 1.9, 5.0), shine('pink', '#ff0a6c', 1.9, 6.0)
dark, sick = material('dark', '#0b0c14', 0.6), material('sick', '#3a0418', 0.6, glow=0.5)
lamps = [shine('window ' + c, c, 1.0) for c in ('#ffd48a', '#fff1d0', '#9fe0ff')]
GREEN, RED = ('#0a9a63', 0.75), ('#e0241f', 0.85)


def house(a, b, top, edge, fill, unlit=False):
    line = [(a, LOW)] + top + [(b, LOW)]
    plate('House', [line], (0, -0.2, 0), fill)
    tube('Edge', [(x, -0.26, z) for x, z in line], 0.045, edge)
    high, n = min(z for _, z in top), max(2, round((b - a - 0.2) / 0.27))
    for i in range(n):
        for j in range(int((high - LOW - 0.25) / 0.36)):
            x, z = a + (b - a) * (i + 0.5) / n, LOW + 0.3 + j * 0.36
            if unlit or random.random() < 0.3: continue
            plate('Window', [rect(x - 0.065, z - 0.09, x + 0.065, z + 0.09)], (0, -0.23, 0), random.choice(lamps))


def sign(x, z, size_, color, icon):
    box('Case', (size_ + 0.09, 0.3, size_ + 0.09), (x, -0.42, z - size_ / 2 - 0.045), steel, 0.05)
    box('Board', (size_, 0.34, size_), (x, -0.46, z - size_ / 2), material('board', color[0], glow=color[1]), 0.05)
    k = size_ / 2
    if icon == 'check':
        tube('Icon', [(x + u * k, -0.68, z + v * k) for u, v in ((-0.52, 0.02), (-0.14, -0.4), (0.54, 0.46))], 0.13 * k, white)
    else:
        plate('Icon', [[(-0.15, 0.68), (0.15, 0.68), (0.1, -0.18), (-0.1, -0.18)], round_(0, -0.5, 0.16)], (x, -0.68, z), white, k)


house(-4.45, -3.4, [(-4.45, 1.75), (-3.4, 1.75)], blue, dark)
house(-3.15, -2.0, [(-3.15, 2.1), (-2.85, 2.1), (-2.85, 2.4), (-2.3, 2.4), (-2.3, 2.1), (-2.0, 2.1)], violet, dark)
house(-1.75, -0.75, [(-1.75, 1.6), (-0.75, 1.6)], blue, dark)
house(0.55, 1.65, [(0.55, 1.5), (1.1, 2.0), (1.65, 1.5)], red, sick, True)
house(3.35, 4.45, [(3.35, 2.1), (4.45, 1.75)], violet, dark)
for x, z in ((-3.92, 2.3), (-2.575, 2.95), (-1.25, 2.15), (3.9, 2.55)): sign(x, z, 0.72, GREEN, 'check')
tube('Ground', [(-4.75, -0.3, LOW), (4.75, -0.3, LOW)], 0.05, blue)

# The glass, with the mouse at the end of its handle

cx, cz, r = 1.1, 1.92, 1.42
sign(cx, 2.52, 0.86, RED, 'warning')
spot = lambda a, q: (cx + q * math.cos(math.radians(a)), -0.85, cz + q * math.sin(math.radians(a)))
tube('Glass', [spot(i * 5, r) for i in range(72)], 0.085, gold, True)
tube('Shine', [spot(a, r - 0.24) for a in range(118, 163, 5)], 0.035, white)
end = spot(-24, r + 1.05)
tube('Handle', [spot(-24, r + 0.06), end], 0.15, gold)
mouse(Vector(end) + Vector((-0.12, 0, 0.08)))

# The street would hide the lower end of the mouse. Closer to the camera, and smaller by as much, it looks the same and stands free of it.
eye = Vector((0.0, -16.5, 2.5))
bpy.context.view_layer.update()
for o in bpy.data.objects:
    if o.name.startswith('Mouse'): o.matrix_world = Matrix.Translation(eye) @ Matrix.Scale(0.62, 4) @ Matrix.Translation(-eye) @ o.matrix_world

draw(('Case', 'Board', 'Icon', 'Mouse'))
