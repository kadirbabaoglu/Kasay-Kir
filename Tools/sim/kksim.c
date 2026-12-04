// Kasayı Kır - başsız (görüntüsüz) oyun benzetimi: GameController + BallStepJob ile aynı kurallar.
// Raket bir botla oynatılır (beceri ayarlı). Python'dan ctypes ile çağrılır.
#include <math.h>
#include <stdint.h>
#include <string.h>
#include <stdlib.h>

#define COLS 40
#define ROWS 60
#define NC (COLS * ROWS)
#define MAXB 1500
#define CELL 0.25f
#define WID 10.0f
#define R 0.06f
#define PADH 0.22f
#define MAXBOUNCE (60.0f * 3.14159265f / 180.0f)
#define CAPR 0.3f
#define CAPFALL 3.2f
#define MAXCAPS 6
#define NBINS 80

enum { EMPTY = 0, NORMAL = 1, GOLD = 2, WALL = 3, HARD = 4, EXPL = 5, MULT = 6, KEY = 7, DOOR = 8, DIAM = 9, ICE = 10, MOVER = 11, BUMPER = 12 };
#define MOVEPERIOD 0.5f
#define BUMPERKICK 0.9f
enum { K_PLUS3, K_TIMES3, K_MULTI, K_WIDE, K_FIRE, K_SHIELD, K_SLOW };

typedef struct {
    int startBalls; float speed; float paddlePct; int world;
    uint32_t seed;
    float padSpeed, decide, noise, horizon, capWeight; int aimMode;
    float maxTime;
    float gridTop, paddleY;
    int plus5, shield, wide;
    int upg;   // mağaza yükseltmesi: her süreli güce +upg saniye
} Params;

typedef struct {
    int win; float time; int ballsAtOpen; int bricksLeftAtOpen; int bricksTotal; int goldTotal;
    int diamonds; int bonusGold; int lost; int peakBalls; int broken; int capsCaught; int hitsTotal;
    int bricksLeftEnd;
} Result;

static uint8_t cells[NC], hp[NC], uses[NC];
static int8_t rowDir[ROWS]; static int16_t rowMov[ROWS]; static int moversLeft; static float moveAcc;
static float px[MAXB], py[MAXB], vx[MAXB], vy[MAXB], cl[MAXB];
static uint8_t lostf[MAXB];
static int nb;
static int hitq[MAXB * 16], nh;
static int splq[MAXB * 8 * 2], ns;
static int blastq[NC * 2], nblast;
static float capx[MAXCAPS], capy[MAXCAPS]; static int capk[MAXCAPS], ncap;
static uint32_t rs;
static float gridTop, padY, padTop, padX, padHalf, basePadHalf, shieldY;
static float speedMul, sinceBreak, levelSpeed;
static float jit;
static float wideLeft, fireLeft, slowLeft, shieldLeft;
static float upgS;
static int bricksLeft, goldLeft, broken, bonus, diamonds, lostTotal, capsCaught, typeMask, world;

static inline uint32_t rnd(void) { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return rs; }
static inline float frand(void) { return (rnd() & 0xFFFFFF) / 16777216.0f; }
static inline float frange(float a, float b) { return a + (b - a) * frand(); }
// Döngü kırıcı: uzun süre tuğla kırılmazsa (top çelik yapılar arasında aynı yolu dönüp duruyorsa)
// duvar ve kenar sekmelerine küçük rastgele sapma eklenir (oyunda BallStepJob.Jitter).
static void jitter(float* ax, float* ay, int keepX) {
    if (jit <= 0) return;
    float a = frange(-jit, jit), c = cosf(a), s = sinf(a);
    float nx = *ax * c - *ay * s, ny = *ax * s + *ay * c;
    if (keepX) { if ((nx > 0) != (*ax > 0)) nx = -nx; } else { if ((ny > 0) != (*ay > 0)) ny = -ny; }
    *ax = nx; *ay = ny;
}
static inline float gauss(void) { float u = frand() + 1e-7f, v = frand(); return sqrtf(-2.f * logf(u)) * cosf(6.2831853f * v); }
static inline float sgn(float x) { return x > 0 ? 1.f : (x < 0 ? -1.f : 0.f); }
static inline float clampf(float x, float a, float b) { return x < a ? a : (x > b ? b : x); }

static inline int cellAt(float x, float y) {
    int cx = (int)floorf(x / CELL), r = (int)floorf((gridTop - y) / CELL);
    if (cx < 0 || cx >= COLS || r < 0 || r >= ROWS) return -1;
    return r * COLS + cx;
}
static inline int solid(int c) { return c >= 0 && cells[c] != EMPTY && cells[c] != MULT; }
static inline int breakable(uint8_t k) { return k == NORMAL || k == GOLD || k == HARD || k == EXPL || k == KEY || k == DIAM || k == ICE || k == MOVER; }

static void addBall(float x, float y, float angFromUp, float sp) {
    if (nb >= MAXB) { bonus++; return; }
    int i = nb++;
    px[i] = x; py[i] = y; vx[i] = sinf(angFromUp) * sp; vy[i] = cosf(angFromUp) * sp; lostf[i] = 0; cl[i] = 0;
}

static void removeCell(int c) {
    uint8_t k = cells[c];
    cells[c] = EMPTY; bricksLeft--;
    if (k == GOLD) goldLeft--;
    if (k == MOVER) { rowMov[c / COLS]--; moversLeft--; }
}

static void stepRow(int r) {
    int d = rowDir[r], b = r * COLS;
    for (int c = 0; c < COLS; c++) {
        if (cells[b + c] != MOVER) continue;
        int t = c + d;
        if (t < 0 || t >= COLS || (cells[b + t] != EMPTY && cells[b + t] != MOVER)) { rowDir[r] = (int8_t)-d; return; }
    }
    int c0 = d > 0 ? COLS - 1 : 0, c1 = d > 0 ? -1 : COLS;
    for (int c = c0; c != c1; c -= d) {
        if (cells[b + c] != MOVER) continue;
        cells[b + c + d] = MOVER; hp[b + c + d] = 1; cells[b + c] = EMPTY;
    }
}

static void tickMovers(float dt) {
    if (moversLeft <= 0) return;
    moveAcc += dt;
    while (moveAcc >= MOVEPERIOD) { moveAcc -= MOVEPERIOD; for (int r = 0; r < ROWS; r++) if (rowMov[r] > 0) stepRow(r); }
}

static inline void kick(float* ax, float* ay) {
    float a = (frand() - 0.5f) * BUMPERKICK, cs = cosf(a), sn = sinf(a);
    float x = *ax * cs - *ay * sn, y = *ax * sn + *ay * cs; *ax = x; *ay = y;
}

static int pickCapsule(void) {
    if (world <= 1) return frand() < 0.25f ? K_TIMES3 : K_PLUS3;
    int hard = (typeMask & ((1 << HARD) | (1 << ICE))) != 0;
    float r = frand() * (hard ? 100.f : 90.f);
    if ((r -= 28) < 0) return K_PLUS3;
    if ((r -= 14) < 0) return K_TIMES3;
    if ((r -= 14) < 0) return K_MULTI;
    if ((r -= 12) < 0) return K_WIDE;
    if ((r -= 12) < 0) return K_SHIELD;
    if ((r -= 10) < 0) return K_SLOW;
    return K_FIRE;
}

static void onBroken(int c, uint8_t k) {
    broken++;
    sinceBreak = 0; speedMul = 1;
    if (broken % 3 == 0) {
        int col = c % COLS, row = c / COLS;
        addBall((col + 0.5f) * CELL, gridTop - (row + 0.5f) * CELL, frange(-0.45f, 0.45f), levelSpeed);
    }
    if (frand() < 0.006f && ncap < MAXCAPS) {
        int col = c % COLS, row = c / COLS;
        capx[ncap] = (col + 0.5f) * CELL; capy[ncap] = gridTop - (row + 0.5f) * CELL; capk[ncap] = pickCapsule(); ncap++;
    }
    if (k == DIAM) { bonus += 5; diamonds++; }
    else if (k == EXPL) blastq[nblast++] = c;
    else if (k == KEY) { for (int i = 0; i < NC; i++) if (cells[i] == DOOR) cells[i] = EMPTY; }
}

static void blast(int c) {
    int col = c % COLS, row = c / COLS;
    for (int dr = -1; dr <= 1; dr++) for (int dc = -1; dc <= 1; dc++) {
        if (!dr && !dc) continue;
        int r2 = row + dr, c2 = col + dc;
        if (r2 < 0 || r2 >= ROWS || c2 < 0 || c2 >= COLS) continue;
        int n = r2 * COLS + c2;
        uint8_t k = cells[n];
        if (!breakable(k)) continue;
        removeCell(n);
        onBroken(n, k);
    }
}

static void updatePaddle(void) {
    padHalf = basePadHalf * (wideLeft > 0 ? 1.5f : 1.f);
    if (padHalf > WID * 0.25f) padHalf = WID * 0.25f;
    padX = clampf(padX, padHalf, WID - padHalf);
}

static void onCapsule(int k) {
    capsCaught++;
    float sp = levelSpeed * speedMul;
    float fx = padX, fy = padTop + R + 0.01f;
    switch (k) {
        case K_PLUS3: for (int j = -1; j <= 1; j++) addBall(fx + j * 0.15f, fy, j * 0.35f, sp); break;
        case K_TIMES3: { int n = nb; for (int i = 0; i < n; i++) { float a = atan2f(vx[i], vy[i]); addBall(px[i], py[i], a + 0.35f, sp); addBall(px[i], py[i], a - 0.35f, sp); } } break;
        case K_MULTI: for (int j = 0; j < 20; j++) addBall(fx, fy, -1.f + 2.f * j / 19.f, sp); break;
        case K_WIDE: if (wideLeft < 10 + upgS) wideLeft = 10 + upgS; updatePaddle(); break;
        case K_FIRE: if (fireLeft < 6 + upgS) fireLeft = 6 + upgS; break;
        case K_SHIELD: if (shieldLeft < 8 + upgS) shieldLeft = 8 + upgS; break;
        case K_SLOW: if (slowLeft < 6 + upgS) slowLeft = 6 + upgS; break;
    }
}

static float reflectX(float x) {
    float lo = R, span = WID - 2 * R, period = 2 * span;
    float u = fmodf(x - lo, period);
    if (u < 0) u += period;
    if (u > span) u = period - u;
    return lo + u;
}

static float botTarget(const Params* P) {
    static float bins[NBINS];
    memset(bins, 0, sizeof(bins));
    float total = 0, lowY = 1e9f, lowX = padX;
    for (int i = 0; i < nb; i++) {
        if (vy[i] >= 0 || py[i] < padTop) continue;
        float t = (py[i] - padTop) / (-vy[i]);
        if (py[i] < lowY) { lowY = py[i]; lowX = px[i]; }
        if (t > P->horizon) continue;
        float xp = reflectX(px[i] + vx[i] * t);
        float w = 1.f / (t + 0.25f);
        int b = (int)(xp / (WID / NBINS)); if (b < 0) b = 0; if (b >= NBINS) b = NBINS - 1;
        bins[b] += w; total += w;
    }
    if (P->capWeight > 0) {
        for (int j = 0; j < ncap; j++) {
            float t = (capy[j] - padTop) / CAPFALL;
            if (t < 0 || t > P->horizon * 1.5f) continue;
            float w = P->capWeight * (1.f + total * 0.05f) / (t + 0.25f);
            int b = (int)(capx[j] / (WID / NBINS)); if (b < 0) b = 0; if (b >= NBINS) b = NBINS - 1;
            bins[b] += w; total += w;
        }
    }
    if (total <= 0) return lowY < 1e8f ? lowX : padX;
    int k = (int)(padHalf / (WID / NBINS));
    float best = -1e9f; int bj = 0;
    for (int j = 0; j < NBINS; j++) {
        // Raketin ortası ağırlıklı: top kenara değil ortaya alınır.
        float s = 0;
        for (int q = j - k; q <= j + k; q++) if (q >= 0 && q < NBINS) s += bins[q] * (1.f - 0.7f * fabsf((float)(q - j)) / (k + 1));
        float x = (j + 0.5f) * WID / NBINS;
        s -= total * 0.004f * fabsf(x - padX);
        if (s > best) { best = s; bj = j; }
    }
    return (bj + 0.5f) * WID / NBINS + gauss() * P->noise;
}

// Atışta tüneli bulmak: alttan yukarı en derine boş giden sütunlar
static float aimAngle(const Params* P, float ox, float oy) {
    if (P->aimMode == 0) return frange(-1.0f, 1.0f);
    int depth[COLS];
    int bestD = 0;
    for (int c = 0; c < COLS; c++) {
        int r = ROWS - 1, d = 0;
        while (r >= 0 && !solid(r * COLS + c)) { r--; d++; }
        depth[c] = d; if (d > bestD) bestD = d;
    }
    int cand[COLS], n = 0;
    for (int c = 0; c < COLS; c++) if (depth[c] >= bestD - (P->aimMode == 1 ? 6 : 2)) cand[n++] = c;
    int c = cand[rnd() % n];
    float tx = (c + 0.5f) * CELL, ty = gridTop - (ROWS - depth[c] + 0.5f) * CELL;
    float a = atan2f(tx - ox, fmaxf(0.3f, ty - oy));
    a += gauss() * (P->aimMode == 1 ? 0.12f : 0.04f);
    return clampf(a, -1.2f, 1.2f);
}

int simulate(const uint8_t* types, const uint8_t* hps, const Params* P, Result* out) {
    memcpy(cells, types, NC); memcpy(hp, hps, NC);
    memset(out, 0, sizeof(Result));
    rs = P->seed ? P->seed : 1u;
    for (int i = 0; i < 5; i++) rnd();
    world = P->world;
    gridTop = P->gridTop; padY = P->paddleY; padTop = padY + PADH * 0.5f;
    shieldY = padY - PADH * 0.5f - 0.3f;
    levelSpeed = P->speed;
    upgS = (float)P->upg;
    float pct = P->paddlePct * (P->wide == 1 ? 1.5f : 1.f);   // wide>1: hazırlık gücü, o kadar saniye
    basePadHalf = WID * pct * 0.005f;
    padX = WID * 0.5f; wideLeft = fireLeft = slowLeft = 0; shieldLeft = 0;
    updatePaddle();
    bricksLeft = goldLeft = 0; typeMask = 0; moversLeft = 0; moveAcc = 0;
    for (int r = 0; r < ROWS; r++) { rowMov[r] = 0; rowDir[r] = (int8_t)(r % 2 == 0 ? 1 : -1); }
    for (int i = 0; i < NC; i++) {
        if (cells[i] == MOVER) { rowMov[i / COLS]++; moversLeft++; }
        if (breakable(cells[i])) bricksLeft++;
        if (cells[i] == GOLD) goldLeft++;
        if (cells[i]) typeMask |= 1 << cells[i];
        uses[i] = cells[i] == MULT ? 20 : 0;
        if (breakable(cells[i]) && hp[i] == 0) hp[i] = 1;
    }
    out->bricksTotal = bricksLeft; out->goldTotal = goldLeft;
    broken = bonus = diamonds = lostTotal = capsCaught = 0; ncap = 0; nblast = 0;
    speedMul = 1; sinceBreak = 0;
    nb = P->startBalls + (P->plus5 > 1 ? P->plus5 : P->plus5 ? 5 : 0);
    if (nb > MAXB) nb = MAXB;
    const float dt = 1.f / 60.f;
    // atış: bot biraz düşünür, nişan alır
    float ox = padX, oy = padTop + R + 0.01f;
    float a0 = aimAngle(P, ox, oy);
    for (int k = 0; k < nb; k++) {
        float a = a0 + (k - (nb - 1) * 0.5f) * 0.07f;
        px[k] = padX + (k - (nb - 1) * 0.5f) * 0.15f; py[k] = oy;
        vx[k] = sinf(a) * levelSpeed; vy[k] = cosf(a) * levelSpeed; lostf[k] = 0; cl[k] = 0;
    }
    float shieldPending = P->shield > 1 ? (float)P->shield : P->shield ? 8.f : 0.f;
    if (P->wide > 1) { wideLeft = (float)P->wide; updatePaddle(); }
    shieldLeft = shieldPending;
    float t = 0, decideT = 0, target = padX;
    int peak = nb, hitsTotal = 0;
    while (t < P->maxTime) {
        t += dt;
        // bot
        decideT -= dt;
        if (decideT <= 0) { decideT = P->decide; target = botTarget(P); }
        float d = target - padX, mv = P->padSpeed * dt;
        padX += d > mv ? mv : (d < -mv ? -mv : d);
        padX = clampf(padX, padHalf, WID - padHalf);

        tickMovers(dt);
        sinceBreak += dt;
        if (sinceBreak > 10) { speedMul += dt * 0.06f; if (speedMul > 1.6f) speedMul = 1.6f; }
#ifndef JIT_T1
#define JIT_T1 10.f
#define JIT_A1 0.15f
#define JIT_T2 20.f
#define JIT_A2 0.4f
#endif
        jit = sinceBreak > JIT_T2 ? JIT_A2 : (sinceBreak > JIT_T1 ? JIT_A1 : 0.f);
        float speed = levelSpeed * speedMul * (slowLeft > 0 ? 0.55f : 1.f);
        int sub = (int)ceilf(speed * dt / (CELL * 0.45f)); if (sub < 2) sub = 2; if (sub > 4) sub = 4;
        float h = dt / sub, sY = shieldLeft > 0 ? shieldY : -100.f;
        nh = 0; ns = 0;
        for (int i = 0; i < nb; i++) {
            float x = px[i], y = py[i], ax = vx[i], ay = vy[i];
            float len = sqrtf(ax * ax + ay * ay);
            if (len < 1e-6f) { ax = 0; ay = speed; } else { ax = ax / len * speed; ay = ay / len * speed; }
            float cool = cl[i];
            for (int s = 0; s < sub; s++) {
                float nx = x + ax * h;
                int c = cellAt(nx + sgn(ax) * R, y);
                if (solid(c)) { ax = -ax; hitq[nh++] = c; if (cells[c] == BUMPER) kick(&ax, &ay); else jitter(&ax, &ay, 1); } else x = nx;
                if (x < R) { x = R; ax = fabsf(ax); jitter(&ax, &ay, 1); } else if (x > WID - R) { x = WID - R; ax = -fabsf(ax); jitter(&ax, &ay, 1); }
                float ny = y + ay * h;
                c = cellAt(x, ny + sgn(ay) * R);
                if (solid(c)) { ay = -ay; hitq[nh++] = c; if (cells[c] == BUMPER) kick(&ax, &ay); else jitter(&ax, &ay, 0); }
                else if (ay < 0 && y - R >= padTop && ny - R < padTop && fabsf(x - padX) <= padHalf + R) {
                    float tt = clampf((x - padX) / padHalf, -1, 1), a = tt * MAXBOUNCE;
                    ax = sinf(a) * speed; ay = cosf(a) * speed; y = padTop + R;
                }
                else if (ay < 0 && y - R >= sY && ny - R < sY) { ay = -ay; y = sY + R; }
                else y = ny;
                if (y > gridTop - R) { y = gridTop - R; ay = -fabsf(ay); jitter(&ax, &ay, 0); }
                if (y < -0.2f) { lostf[i] = 1; break; }
                if (cool > 0) cool -= h;
                else { int mc = cellAt(x, y); if (mc >= 0 && cells[mc] == MULT) { splq[ns * 2] = mc; splq[ns * 2 + 1] = i; ns++; cool = 0.35f; } }
            }
            float minVy = speed * 0.2f;
            if (fabsf(ay) < minVy) { ay = ay < 0 ? -minVy : minVy; float l2 = sqrtf(ax * ax + ay * ay); ax = ax / l2 * speed; ay = ay / l2 * speed; }
            px[i] = x; py[i] = y; vx[i] = ax; vy[i] = ay; cl[i] = cool;
        }
        // çoğaltma
        for (int q = 0; q < ns; q++) {
            int c = splq[q * 2], i = splq[q * 2 + 1];
            if (i >= nb || lostf[i] || cells[c] != MULT || uses[c] == 0) continue;
            uses[c]--; if (uses[c] == 0) cells[c] = EMPTY;
            int before = nb;
            addBall(px[i], py[i], atan2f(vx[i], vy[i]) + 0.35f, speed);
            if (nb > before) cl[nb - 1] = 0.35f;
        }
        // kayıplar
        for (int i = 0; i < nb;) {
            if (lostf[i]) { nb--; px[i] = px[nb]; py[i] = py[nb]; vx[i] = vx[nb]; vy[i] = vy[nb]; lostf[i] = lostf[nb]; cl[i] = cl[nb]; lostf[nb] = 0; lostTotal++; }
            else i++;
        }
        // vuruşlar
        int fire = fireLeft > 0;
        hitsTotal += nh;
        for (int q = 0; q < nh; q++) {
            int c = hitq[q];
            uint8_t k = cells[c];
            if (!breakable(k)) continue;
            if ((k == HARD || k == ICE) && !fire && hp[c] > 1) { hp[c]--; continue; }
            removeCell(c);
            onBroken(c, k);
        }
        for (int q = 0; q < nblast; q++) blast(blastq[q]);
        nblast = 0;
        // kapsüller
        for (int j = ncap - 1; j >= 0; j--) {
            capy[j] -= CAPFALL * dt;
            int caught = capy[j] - CAPR <= padTop && capy[j] + CAPR >= padTop - 0.35f && fabsf(capx[j] - padX) <= padHalf + CAPR * 0.6f;
            if (caught || capy[j] < -CAPR) {
                int k = capk[j];
                capx[j] = capx[ncap - 1]; capy[j] = capy[ncap - 1]; capk[j] = capk[ncap - 1]; ncap--;
                if (caught) onCapsule(k);
            }
        }
        if (wideLeft > 0 && (wideLeft -= dt) <= 0) updatePaddle();
        if (fireLeft > 0) fireLeft -= dt;
        if (slowLeft > 0) slowLeft -= dt;
        if (shieldLeft > 0) shieldLeft -= dt;
        if (nb > peak) peak = nb;

        if (goldLeft <= 0) {
            out->win = 1; out->ballsAtOpen = nb; out->bricksLeftAtOpen = bricksLeft; break;
        }
        if (nb == 0) break;
    }
    out->time = t; out->diamonds = diamonds; out->bonusGold = bonus; out->lost = lostTotal;
    out->peakBalls = peak; out->broken = broken; out->capsCaught = capsCaught; out->hitsTotal = hitsTotal;
    out->bricksLeftEnd = bricksLeft;
    return out->win;
}
