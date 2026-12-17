import sys, os
from collections import deque

class L:
    def __init__(s, w, h, name, goal):
        s.w, s.h, s.name, s.goal = w, h, name, goal
        s.g = [['#'] * w for _ in range(h)]
        s.signs = []
    def rect(s, x0, y0, x1, y1, c='.'):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                s.g[y][x] = c
    def put(s, x, y, c):
        s.g[y][x] = c
    def sign(s, x, y, text):
        s.put(x, y, '?'); s.signs.append((y, x, text))
    def text(s):
        out = ['name: ' + s.name, 'goal: ' + s.goal]
        for (_, _, t) in sorted(s.signs):
            out.append('sign: ' + t)
        out.append('map:')
        out += [''.join(r) for r in s.g]
        return '\n'.join(out) + '\n'

levels = []

def torches(lv, step=6):
    """Üst duvara, altında zemin olan yerlere aralıklı meşale koyar."""
    last = -99
    for x in range(1, lv.w - 1):
        if lv.g[1][x] != '#' and x - last >= step:
            lv.g[0][x] = 't'; last = x

# =====================================================================
# BÖLÜM 1 : İlk Kaçış (öğretici) — 3 kat
# =====================================================================
a = L(46, 19, 'İlk Kaçış', 'Altın anahtarı bul, kilitli kapıyı E ile aç ve çıkış merdivenine ulaş.')
a.rect(1, 1, 8, 5); a.rect(10, 1, 24, 5); a.rect(26, 1, 44, 5)
a.put(9, 3, '.'); a.put(25, 3, '.')
a.put(3, 3, 'P')
a.sign(2, 1, 'Hareket için WASD veya ok tuşlarını kullan. ESC duraklatır, R bölümü yeniden başlatır.')
a.put(16, 2, '*')
a.sign(12, 5, 'Mavi kristaller isteğe bağlıdır ama her biri +20 puan kazandırır!')
a.sign(30, 1, 'Bu zindanda kapılar anahtarla açılır. Aşağı in ve altın anahtarı ara.')
a.put(41, 4, '*')
a.put(43, 6, '.')
a.rect(1, 7, 12, 11); a.rect(13, 9, 16, 9); a.rect(17, 7, 44, 11)
a.put(15, 9, 'C')
a.sign(19, 7, 'Kutuya doğru yürürsen onu itersin. Kutular çekilemez; sıkışırsan R ile baştan başla.')
a.put(2, 9, 'k'); a.put(3, 7, '*')
a.sign(9, 7, 'Altın anahtarı al ve sağ taraftaki kilitli kapıya dön.')
a.put(30, 9, '+')
a.sign(36, 11, 'İksir 1 can verir. Canın zaten doluysa onu sonraya saklayabilirsin.')
a.put(40, 12, 'K')
a.rect(1, 13, 44, 17)
a.rect(32, 13, 32, 16, '#'); a.rect(22, 14, 22, 17, '#'); a.rect(12, 13, 12, 16, '#')
a.put(3, 15, 'E')
a.put(17, 13, '*')
a.sign(42, 13, 'Kapıyı geçtin! Çıkış merdivenleri bu koridorun en sonunda.')
torches(a); levels.append(a)

# =====================================================================
# BÖLÜM 2 : Tuzaklı Koridor — dikenler + kol, 4 kat
# =====================================================================
b = L(62, 25, 'Tuzaklı Koridor', 'Dikenlerin ritmini izle, kolu çek ve altın anahtarı bul. Kapıyı açıp çıkışa ulaş.')
b.rect(1, 1, 6, 5); b.put(3, 3, 'P')
b.sign(2, 1, 'Dikenler belirli aralıklarla açılıp kapanır. Kırmızı yanıp sönme yaklaşan tehlikeyi gösterir!')
b.put(7, 3, '.')
b.rect(8, 1, 46, 5)
for i, x in enumerate(range(10, 42, 4)):
    b.rect(x, 1, x + 1, 5, '^' if i % 2 == 0 else 'v')
b.put(24, 1, '*')
b.put(47, 3, '.')
b.rect(48, 1, 60, 5); b.put(56, 1, 'L')
b.sign(50, 1, 'Kol, kapalı geçitleri açar. Yanına gel ve E tuşuna bas.')
b.put(60, 5, '*')
b.put(54, 6, '%')
b.rect(1, 7, 60, 11)
for i, x in enumerate(range(48, 15, -4)):
    if i % 2 == 0: b.rect(x, 7, x + 1, 10, '^')
    else: b.rect(x, 8, x + 1, 11, 'v')
b.put(38, 9, '+'); b.put(30, 7, '*')
b.put(3, 9, 'k')
b.sign(7, 7, 'Altın anahtar! Aşağıdaki koridordan devam et; kapı en alt katta.')
b.put(2, 12, '.')
b.rect(1, 13, 60, 17)
for x, row, ch in ((14, 17, '^'), (26, 13, 'v'), (38, 17, '^'), (50, 13, 'v')):
    b.rect(x, 13, x, 17, '#'); b.put(x, row, ch)
b.sign(5, 13, 'Duvarlardaki dar geçitlerde diken var. Doğru anı bekle ve hızlı geç!')
b.put(32, 17, '*'); b.put(44, 15, '+')
b.put(59, 18, '.')
b.rect(1, 19, 60, 23)
for i, x in enumerate(range(52, 22, -3)):
    b.rect(x, 19, x, 23, '^' if i % 2 == 0 else 'v')
b.put(41, 23, '*')
b.rect(12, 19, 12, 23, '#'); b.put(12, 21, 'K')
b.put(3, 21, 'E')
torches(b); levels.append(b)

# =====================================================================
# BÖLÜM 3 : Muhafızların Gölgesi — muhafızlar + kutu/plaka, 4 kat
# =====================================================================
c = L(62, 25, 'Muhafızların Gölgesi', 'Muhafızlara yakalanma. Kutuları basınç plakalarına it, geçitleri aç, anahtarı al ve kaç.')
c.rect(1, 1, 6, 5); c.put(3, 3, 'P')
c.sign(5, 1, 'Muhafızlar sabit bir rotada devriye gezer. Onlara dokunmak 1 cana mal olur.')
c.put(7, 3, '.')
c.rect(8, 1, 60, 5)
for i, x in enumerate((12, 20, 28, 36, 44, 52)):
    c.put(x, 1 if i % 2 == 0 else 5, 'h')
for x in (16, 24, 32, 40, 48): c.rect(x, 2, x, 4, '#')
c.put(56, 1, '*')
c.put(58, 6, '.')
c.rect(1, 7, 60, 11)
c.rect(20, 7, 20, 11, '#'); c.put(20, 9, '!')
c.put(42, 8, 'C'); c.put(27, 10, '1')
c.sign(56, 7, 'Kutuyu basınç plakasına it. Plaka basılıyken bağlı geçit açık kalır.')
c.rect(33, 9, 35, 11, '#')
c.put(50, 11, 'g')
c.put(3, 9, 'k'); c.put(2, 7, '*'); c.put(2, 11, '+')
c.put(12, 7, 'h')
c.put(5, 12, 'K')
c.rect(1, 13, 60, 17)
c.rect(44, 13, 44, 17, '#'); c.put(44, 15, '@')
c.put(14, 15, 'C'); c.put(20, 15, 'C')
c.put(36, 15, '2'); c.put(38, 15, '2')
c.put(26, 13, 'g'); c.put(32, 17, 'g')
c.sign(8, 13, 'Bu geçit için iki plakanın da basılı olması gerekiyor. Kutuları sırayla it!')
c.put(2, 17, '*')
c.put(59, 13, '*'); c.put(58, 18, '.')
c.rect(1, 19, 60, 23)
for i, x in enumerate((52, 46, 40, 34, 28, 22, 16)):
    c.put(x, 19 if i % 2 == 0 else 23, 'h')
for x in (49, 43, 37, 31, 25, 19): c.rect(x, 20, x, 22, '#')
c.put(30, 23, '*'); c.put(55, 23, '+')
c.put(3, 21, 'E')
torches(c); levels.append(c)

# =====================================================================
# BÖLÜM 4 : Kayıp Anahtarlar — mavi + kırmızı anahtar, 4 kat
# =====================================================================
d = L(62, 25, 'Kayıp Anahtarlar', 'Mavi anahtarı bul ve mavi kapıyı aç. Ardından kırmızı anahtarı bulup kırmızı kapıdan kaç.')
d.rect(1, 1, 60, 5)
d.rect(30, 1, 30, 5, '#'); d.put(30, 3, 'R')
d.put(3, 3, 'P')
d.sign(5, 1, 'Renkli kapılar sadece aynı renkteki anahtarla açılır. Çıkış, kırmızı kapının arkasında!')
d.put(20, 2, '*')
d.put(4, 6, '.')
d.put(58, 3, 'E')
d.put(40, 1, 'h'); d.put(50, 5, 'h')
d.rect(45, 2, 45, 4, '#')
d.rect(1, 7, 60, 11)
d.rect(30, 7, 30, 11, '#'); d.put(30, 9, 'B')
for i, x in enumerate(range(8, 28, 4)):
    d.rect(x, 7, x + 1, 11, '^' if i % 2 == 0 else 'v')
d.put(14, 7, '*'); d.put(27, 10, 'b')
d.put(36, 9, 'C'); d.put(40, 11, 'C')
d.put(55, 9, '1'); d.put(55, 11, '1')
d.put(47, 7, 'h')
d.sign(33, 7, 'Geçidi açmak için iki plakaya da kutu it.')
d.put(60, 7, '*')
d.put(58, 12, '!')
d.rect(1, 13, 60, 17)
for i, x in enumerate((50, 42, 34, 26, 18, 10)):
    d.put(x, 13 if i % 2 == 0 else 17, 'h')
d.put(30, 15, '+'); d.put(2, 13, '*')
d.put(2, 18, '.')
d.rect(1, 19, 60, 23)
for i, x in enumerate(range(8, 54, 3)):
    d.rect(x, 19, x, 23, '^' if i % 2 == 0 else 'v')
d.sign(4, 19, 'Kırmızı anahtar bu koridorun sonunda. Yanındaki kol, yukarı çıkan kestirmeyi açar!')
d.put(30, 23, '*')
d.put(58, 21, 'r'); d.put(60, 23, 'L')
d.put(59, 18, '%')
torches(d); levels.append(d)

# =====================================================================
# BÖLÜM 5 : Özgürlük Kapısı — final, her şey bir arada, 4 kat
# =====================================================================
e = L(64, 31, 'Özgürlük Kapısı', 'Tüm öğrendiklerini birleştir: kolu çek, kutuları plakalara it, anahtarları topla ve Özgürlük Kapısından kaç!')
e.rect(1, 1, 6, 5); e.put(3, 3, 'P')
e.sign(2, 1, 'Son bölüm! Sıkışırsan R tuşu ile bölümü yeniden başlatabilirsin.')
e.put(7, 3, '.')
e.rect(8, 1, 48, 5)
for i, x in enumerate(range(10, 46, 4)):
    e.rect(x, 1, x + 1, 5, '^' if i % 2 == 0 else 'v')
e.put(28, 1, 'h'); e.put(40, 5, 'h')
e.put(36, 1, '*')
e.put(49, 3, '.')
e.rect(50, 1, 62, 5); e.put(60, 1, 'L'); e.put(62, 5, '*')
e.put(56, 6, '%')
e.rect(1, 7, 62, 11)
e.rect(24, 7, 24, 11, '#'); e.put(24, 9, '!')
e.put(44, 8, 'C'); e.put(40, 10, 'C')
e.put(30, 8, '1'); e.put(30, 10, '1')
e.put(50, 9, 'g')
e.rect(52, 10, 54, 11, '#')
e.sign(58, 7, 'İki kutuyu da plakalara it; geçit ancak ikisi de basılıyken açılır.')
for i, x in enumerate((8, 12, 16)):
    e.rect(x, 7, x, 11, '^' if i % 2 == 0 else 'v')
e.put(3, 9, 'b'); e.put(12, 11, '.'); e.put(10, 11, '*'); e.put(20, 7, '+')
e.put(2, 12, '.')
e.rect(1, 13, 62, 17)
e.rect(48, 13, 48, 17, '#'); e.put(48, 15, 'B')
for i, x in enumerate((10, 18, 26, 34, 42)):
    e.put(x, 13 if i % 2 == 0 else 17, 'h')
for x in (14, 22, 30, 38): e.rect(x, 14, x, 16, '#')
e.put(60, 15, 'k'); e.put(56, 13, '*'); e.put(52, 17, '+')
e.put(61, 18, '.')
e.rect(1, 19, 62, 23)
e.rect(20, 19, 20, 23, '#'); e.put(20, 21, '@')
e.put(50, 21, 'C'); e.put(30, 22, '2')
e.put(40, 23, 'g')
for i, x in enumerate((58, 56)):
    e.rect(x, 19, x, 23, '^' if i % 2 == 0 else 'v')
e.rect(8, 19, 8, 23, '#'); e.put(8, 21, 'K')
e.put(14, 19, 'h'); e.put(17, 23, '*')
e.sign(5, 19, 'Son koridor aşağıda! Özgürlük Kapısı o koridorun en sonunda.')
e.put(3, 24, '.')
e.rect(1, 25, 62, 29)
for i, x in enumerate(range(10, 56, 4)):
    e.rect(x, 25, x, 29, '^' if i % 2 == 0 else 'v')
for i, x in enumerate((20, 32, 44)):
    e.put(x, 25 if i % 2 == 0 else 29, 'h')
e.put(40, 29, '*'); e.put(28, 27, '+')
e.put(60, 27, 'E')
e.sign(58, 25, 'Özgürlük Kapısı! Merdivenlere ulaşırsan zindandan kurtulacaksın.')
torches(e); levels.append(e)

# ---------------- solver ----------------
# Olay tabanlı en kısa yol (Dijkstra): durum = (oyuncu konumu, kutular, anahtarlar, alınan anahtarlar,
# açılan kapılar, kol). İki olay arasındaki yürüme BFS ile ölçülür; maliyet = toplam adım sayısı.
# Muhafızlar ve dikenler zamanlamaya bağlı olduğundan geçilebilir sayılır.
import heapq
FLOORISH = set('.P*+kbrE^v12')
BOX_OK = set('.P12')
D4 = ((1, 0), (-1, 0), (0, 1), (0, -1))

def solve(lv):
    G = [list(r) for r in lv.g]
    H, W = len(G), len(G[0])
    boxes = set(); crystals = []
    for y in range(H):
        for x in range(W):
            ch = G[y][x]
            if ch == 'P': start = (x, y)
            if ch == 'C': boxes.add((x, y)); G[y][x] = '.'
            if ch == '*': crystals.append((x, y))
            if ch == 'E': exitp = (x, y)
            if ch in 'gh': G[y][x] = '.'
    plates = {}
    for y in range(H):
        for x in range(W):
            if G[y][x] in '12': plates.setdefault(G[y][x], []).append((x, y))
    gatemap = {'!': '1', '@': '2'}
    keymap = {'k': 0, 'b': 1, 'r': 2}; doormap = {'K': 0, 'B': 1, 'R': 2}

    def passable(c, bx, opened, lever, taken):
        x, y = c; ch = G[y][x]
        if c in bx: return False
        if ch in keymap: return c in taken          # alınmamış anahtar = olay karesi
        if ch in FLOORISH: return True
        if ch in doormap: return c in opened
        if ch == '%': return lever
        if ch in '!@': return all(p in bx for p in plates.get(gatemap[ch], []))
        return False

    allplates = [p for ps in plates.values() for p in ps]
    def boxcell(c):
        x, y = c
        return 0 <= x < W and 0 <= y < H and G[y][x] in BOX_OK
    if allplates:
        live = set(allplates); q = deque(allplates)
        while q:
            u = q.popleft()
            for dx, dy in D4:
                b = (u[0] + dx, u[1] + dy); pl = (u[0] + 2 * dx, u[1] + 2 * dy)
                # kutu b'den u'ya itilebilir: oyuncu pl'de durmalı
                if b not in live and boxcell(b) and 0 <= pl[0] < W and 0 <= pl[1] < H and G[pl[1]][pl[0]] != '#' and G[pl[1]][pl[0]] != 't':
                    live.add(b); q.append(b)
    else:
        live = None
    # kristaller: tüm kapı/geçitler açık varsayılarak başlangıçtan ulaşılabilir mi?
    seen0 = {start}; q = deque([start])
    while q:
        u = q.popleft()
        for dx, dy in D4:
            n = (u[0] + dx, u[1] + dy)
            if n not in seen0 and G[n[1]][n[0]] not in '#t?LE':
                seen0.add(n); q.append(n)
    missing = [c for c in crystals if c not in seen0]

    s0 = (start, frozenset(boxes), (0, 0, 0), frozenset(), frozenset(), False)
    best = {s0: 0}; pq = [(0, 0, s0)]; reached = set(); cnt = 1; win_cost = None
    while pq:
        d, _, st = heapq.heappop(pq)
        if best.get(st, 1e18) < d: continue
        pos, bx, keys, taken, opened, lever = st
        # oyuncunun yürüyebildiği alan
        dist = {pos: 0}; q = deque([pos])
        while q:
            u = q.popleft()
            for dx, dy in D4:
                n = (u[0] + dx, u[1] + dy)
                if n not in dist and passable(n, bx, opened, lever, taken):
                    dist[n] = dist[u] + 1; q.append(n)
        reached.update(dist)
        if exitp in dist:
            return True, missing, len(best), d + dist[exitp]
        nexts = []
        for u, du in dist.items():
            for dx, dy in D4:
                n = (u[0] + dx, u[1] + dy); ch = G[n[1]][n[0]]
                if n in bx:
                    b2 = (n[0] + dx, n[1] + dy)
                    if G[b2[1]][b2[0]] in BOX_OK and b2 not in bx and (live is None or b2 in live):
                        nexts.append((du + 1, (n, frozenset((bx - {n}) | {b2}), keys, taken, opened, lever)))
                elif ch in keymap and n not in taken:
                    kk = list(keys); kk[keymap[ch]] += 1
                    nexts.append((du + 1, (n, bx, tuple(kk), taken | {n}, opened, lever)))
                elif ch in doormap and n not in opened and keys[doormap[ch]] > 0:
                    kk = list(keys); kk[doormap[ch]] -= 1
                    nexts.append((du, (u, bx, tuple(kk), taken, opened | {n}, lever)))
                elif ch == 'L' and not lever:
                    nexts.append((du, (u, bx, keys, taken, opened, True)))
        for c, ns in nexts:
            nd = d + c
            if nd < best.get(ns, 1e18):
                best[ns] = nd; cnt += 1; heapq.heappush(pq, (nd, cnt, ns))
    return False, missing, len(best), None

outdir = sys.argv[1] if len(sys.argv) > 1 else None
ok = True
for i, lv in enumerate(levels, 1):
    widths = {len(r) for r in lv.g}
    win, miss, n, best = solve(lv)
    total_steps = globals().get('total_steps', 0) + (best or 0); globals()['total_steps'] = total_steps
    print(f'Level {i} {lv.name}: win={win} missing_crystals={miss} states={n} min_steps={best} size={lv.w}x{lv.h}')
    print('\n'.join(''.join(r) for r in lv.g))
    ok &= win and not miss
    if outdir:
        with open(os.path.join(outdir, f'level{i}.txt'), 'w', encoding='utf-8') as f:
            f.write(lv.text())
print('TOTAL MIN STEPS', total_steps)
print('ALL OK' if ok else 'PROBLEMS')
