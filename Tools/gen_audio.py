# Kasayı Kır ses efektleri ve dünya müzikleri: tamamen kodla üretilir (lisans sorunu yok).
import numpy as np, wave, os
SR = 44100
OUT = os.path.dirname(os.path.abspath(__file__)) + "/out"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

def t(sec): return np.arange(int(SR * sec)) / SR
def env(n, a=0.002, d=0.05):
    x = np.arange(n) / SR
    e = np.minimum(1.0, x / max(a, 1e-6)) * np.exp(-np.maximum(0, x - a) / d)
    return e
def tri(f, x): return 2 * np.abs(2 * ((x * f) % 1) - 1) - 1
def save(name, y, peak=0.9):
    y = np.asarray(y, dtype=np.float64)
    m = np.max(np.abs(y)) or 1.0
    y = y / m * peak
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((y * 32767).astype(np.int16).tobytes())
def note(m): return 440.0 * 2 ** ((m - 69) / 12)

# tık: kısa, net
x = t(0.05)
y = (np.sin(2*np.pi*1900*x) + 0.4*np.sin(2*np.pi*3800*x)) * env(len(x), 0.001, 0.012)
y[:90] += rng.normal(0, 0.6, 90) * np.linspace(1, 0, 90)
save("tick", y, 0.8)

# para: iki çınlama
x = t(0.16)
y = np.sin(2*np.pi*2093*x) * env(len(x), 0.001, 0.05)
x2 = t(0.12); y2 = np.sin(2*np.pi*3136*x2) * env(len(x2), 0.001, 0.05) + 0.3*np.sin(2*np.pi*4700*x2) * env(len(x2), 0.001, 0.02)
y[int(SR*0.04):int(SR*0.04)+len(y2)] += y2[:len(y)-int(SR*0.04)]
save("coin", y, 0.7)

# kapsül: üç notalı yükselen arpej
y = np.zeros(int(SR*0.3))
for k, m in enumerate([84, 88, 91]):
    s = int(SR*0.06*k); x = t(0.16)
    seg = tri(note(m), x) * env(len(x), 0.002, 0.06)
    y[s:s+len(seg)] += seg[:len(y)-s]
save("capsule", y, 0.7)

# atış: kısa yükselen "piu"
x = t(0.14); f = 500 + 900 * (x / x[-1])
y = np.sin(2*np.pi*np.cumsum(f)/SR) * env(len(x), 0.003, 0.05)
save("launch", y, 0.6)

# kasa açılışı: gümbürtü + metal tıngırtı + yükselen parlak akor + para yağmuru
L = 1.6; y = np.zeros(int(SR*L)); x = t(L)
y += np.sin(2*np.pi*70*x) * np.exp(-x/0.18) * 1.2
nz = rng.normal(0, 1, len(x)) * np.exp(-x/0.05)
y += np.convolve(nz, np.ones(6)/6, 'same') * 0.6
for m in [72, 76, 79, 84]:
    st = int(SR*0.18); xx = t(L-0.18)
    trem = 1 + 0.15*np.sin(2*np.pi*7*xx)
    seg = tri(note(m), xx) * np.minimum(1, xx/0.25) * np.exp(-xx/0.9) * trem * 0.35
    y[st:st+len(seg)] += seg
for k in range(28):
    st = int(SR*(0.25 + rng.random()*1.1)); xx = t(0.08)
    seg = np.sin(2*np.pi*rng.uniform(2500, 4200)*xx) * env(len(xx), 0.001, 0.02) * 0.25
    y[st:st+len(seg)] += seg[:max(0, len(y)-st)]
save("vault_open", y, 0.9)

# kazanma: neşeli kısa melodi + akor
y = np.zeros(int(SR*1.2))
for k, m in enumerate([72, 76, 79, 84]):
    st = int(SR*0.11*k); xx = t(0.25)
    seg = tri(note(m), xx) * env(len(xx), 0.003, 0.1)
    y[st:st+len(seg)] += seg
st = int(SR*0.48); xx = t(0.7)
for m in [72, 76, 79, 84]: y[st:st+len(xx)] += tri(note(m), xx) * env(len(xx), 0.01, 0.3) * 0.4
save("win", y, 0.8)

# kaybetme: inen yumuşak üç nota
y = np.zeros(int(SR*0.9))
for k, m in enumerate([67, 64, 60]):
    st = int(SR*0.2*k); xx = t(0.4)
    seg = np.sin(2*np.pi*note(m)*xx) * env(len(xx), 0.01, 0.18)
    y[st:st+len(seg)] += seg[:len(y)-st]
save("lose", y, 0.6)

# 1. dünya müziği: sakin, döngülü (Am - F - C - G), 16 sn, dikişsiz
bpm = 90; beat = 60 / bpm; bars = 8; L = bars * 4 * beat
N = int(SR * L); y = np.zeros(N)
def add(seg, start):
    s = int(start * SR) % N
    end = s + len(seg)
    if end <= N: y[s:end] += seg
    else:
        k = N - s; y[s:] += seg[:k]; y[:len(seg)-k] += seg[k:]
chords = [[57, 60, 64], [53, 57, 60], [48, 52, 55], [55, 59, 62]]
for b in range(bars):
    ch = chords[b % 4]; st = b * 4 * beat
    xx = t(4 * beat + 0.6)
    pad_env = np.minimum(1, xx/0.6) * np.exp(-np.maximum(0, xx - 4*beat)/0.25)
    for m in ch:
        add((np.sin(2*np.pi*note(m+12)*xx) + 0.3*np.sin(2*np.pi*note(m+12)*1.003*xx)) * pad_env * 0.12, st)
    add(np.sin(2*np.pi*note(ch[0]-12)*xx) * pad_env * 0.25, st)
    arp = [ch[0]+24, ch[1]+24, ch[2]+24, ch[1]+24]
    for k in range(8):
        xx2 = t(0.5)
        add(np.sin(2*np.pi*note(arp[k % 4])*xx2) * env(len(xx2), 0.004, 0.18) * 0.16, st + k * beat / 2)
save("music_world01", y, 0.6)


# ---------------- 6. adım: özel tuğla sesleri ----------------
# sert tuğla çatlaması: kısa metalik tın
x = t(0.12)
y = (np.sin(2*np.pi*1320*x) + 0.6*np.sin(2*np.pi*2710*x) + 0.35*np.sin(2*np.pi*4190*x)) * env(len(x), 0.001, 0.03)
y[:60] += rng.normal(0, 0.5, 60) * np.linspace(1, 0, 60)
save("clink", y, 0.7)

# patlama: alçak gümbürtü + gürültü
x = t(0.55)
nz = rng.normal(0, 1, len(x))
nz = np.convolve(nz, np.ones(12)/12, 'same')
y = nz * np.exp(-x/0.12) * 1.2 + np.sin(2*np.pi*(55 + 60*np.exp(-x/0.05))*x) * np.exp(-x/0.2)
save("boom", y, 0.9)

# elmas: parlak iki nota
y = np.zeros(int(SR*0.25))
for k, m in enumerate([96, 103]):
    st = int(SR*0.05*k); xx = t(0.18)
    seg = (np.sin(2*np.pi*note(m)*xx) + 0.25*np.sin(2*np.pi*note(m)*2*xx)) * env(len(xx), 0.001, 0.06)
    y[st:st+len(seg)] += seg[:len(y)-st]
save("gem", y, 0.6)

# kapı açılışı: taş sürtünmesi + yükselen akor
L = 1.0; x = t(L)
nz = np.convolve(rng.normal(0, 1, len(x)), np.ones(40)/40, 'same')
y = nz * np.minimum(1, x/0.05) * np.exp(-x/0.35) * 2.0
for k, m in enumerate([67, 71, 74, 79]):
    st = int(SR*(0.2 + 0.07*k)); xx = t(L - 0.2 - 0.07*k)
    y[st:st+len(xx)] += tri(note(m), xx) * env(len(xx), 0.005, 0.3) * 0.35
save("door", y, 0.8)

# çoğaltma: küçük "pıt"
x = t(0.09); f = 900 + 1400 * (x / x[-1])
y = np.sin(2*np.pi*np.cumsum(f)/SR) * env(len(x), 0.002, 0.03)
save("split", y, 0.5)

# ---------------- dünya müzikleri (16-20 sn, dikişsiz döngü) ----------------
def loop_music(name, bpm, bars, chords, arp_fn, lead=None, bass_oct=-12, pad_vol=0.11, arp_vol=0.15, wave='sin', drum=None):
    global y_m, N_m
    beat = 60 / bpm; L = bars * 4 * beat
    N_m = int(SR * L); y_m = np.zeros(N_m)
    def add(seg, start):
        s0 = int(start * SR) % N_m
        e = s0 + len(seg)
        if e <= N_m: y_m[s0:e] += seg
        else:
            k = N_m - s0; y_m[s0:] += seg[:k]; y_m[:len(seg)-k] += seg[k:]
    def osc(f, xx):
        if wave == 'tri': return tri(f, xx)
        if wave == 'sq': return np.tanh(3 * np.sin(2*np.pi*f*xx)) * 0.6
        return np.sin(2*np.pi*f*xx)
    for b in range(bars):
        ch = chords[b % len(chords)]; st = b * 4 * beat
        xx = t(4 * beat + 0.6)
        pad_env = np.minimum(1, xx/0.6) * np.exp(-np.maximum(0, xx - 4*beat)/0.25)
        for m in ch:
            add((np.sin(2*np.pi*note(m+12)*xx) + 0.3*np.sin(2*np.pi*note(m+12)*1.004*xx)) * pad_env * pad_vol, st)
        add(np.sin(2*np.pi*note(ch[0]+bass_oct)*xx) * pad_env * 0.24, st)
        for k, (off, m, ln) in enumerate(arp_fn(ch, b)):
            xx2 = t(ln * beat + 0.2)
            add(osc(note(m), xx2) * env(len(xx2), 0.004, ln * beat * 0.45) * arp_vol, st + off * beat)
        if drum:
            for off, kind in drum:
                xx3 = t(0.2)
                if kind == 'k': seg = np.sin(2*np.pi*(50 + 90*np.exp(-xx3/0.02))*xx3) * np.exp(-xx3/0.08) * 0.35
                else: seg = rng.normal(0, 1, len(xx3)) * np.exp(-xx3/0.025) * 0.08
                add(seg, st + off * beat)
    if lead:
        for start, m, ln in lead:
            xx = t(ln * beat + 0.3)
            vib = 1 + 0.004 * np.sin(2*np.pi*5.5*xx)
            add(osc(note(m)*vib, xx) * np.minimum(1, xx/0.03) * np.exp(-xx/(ln*beat*0.8)) * 0.12, start * beat)
    save(name, y_m, 0.6)

# 2. dünya, korsan: neşeli, D minör, 6/8 hissi
def arp2(ch, b):
    pat = [ch[0]+12, ch[2]+12, ch[1]+12, ch[0]+24, ch[2]+12, ch[1]+12]
    return [(k * 2/3, pat[k], 0.6) for k in range(6)]
loop_music("music_world02", 112, 8, [[50, 53, 57], [46, 50, 53], [48, 52, 55], [45, 49, 52]], arp2, wave='tri',
           lead=[(b*4 + o, m, 0.6) for b, ms in enumerate([[74, 72, 69], [70, 72, 74], [72, 74, 76], [73, 69, 64]] * 2)
                 for o, m in zip([0, 1.33, 2.67], ms)],
           drum=[(0, 'k'), (2, 'k'), (1.33, 'h'), (3.33, 'h')])

# 3. dünya, firavun: Frig dominant, bas yerinde, ağır
def arp3(ch, b):
    sc = [52, 53, 56, 57, 59, 60, 62, 64]
    pat = [0, 2, 3, 1, 4, 3, 2, 1]
    return [(k * 0.5, sc[pat[(k + b) % 8]] + 12, 0.5) for k in range(8)]
loop_music("music_world03", 84, 8, [[40, 44, 47], [41, 45, 48], [40, 44, 47], [38, 41, 45]], arp3, wave='tri', bass_oct=0,
           drum=[(0, 'k'), (1.5, 'k'), (2, 'h'), (3, 'k')])

# 4. dünya, ejderha: koyu, C minör, kalın davul
def arp4(ch, b):
    pat = [ch[0]+12, ch[0]+12, ch[1]+12, ch[0]+12, ch[2]+12, ch[1]+12, ch[0]+12, ch[2]]
    return [(k * 0.5, pat[k], 0.45) for k in range(8)]
loop_music("music_world04", 96, 8, [[48, 51, 55], [44, 48, 51], [46, 50, 53], [43, 47, 50]], arp4, wave='sq', arp_vol=0.09,
           drum=[(0, 'k'), (0.75, 'k'), (2, 'k'), (1, 'h'), (3, 'h'), (3.5, 'k')])

# 5. dünya, ninja: In pentatonik (D Eb G A Bb), koto gibi çekme
def arp5(ch, b):
    sc = [62, 63, 67, 69, 70, 74, 75, 79]
    pat = [[0, 2, 4, 5], [5, 4, 2, 3], [1, 3, 5, 7], [7, 5, 4, 2]][b % 4]
    return [(k * 1.0, sc[pat[k]], 0.9) for k in range(4)] + [(k * 1.0 + 0.5, sc[pat[k]] - 12, 0.4) for k in range(4)]
loop_music("music_world05", 80, 8, [[50, 57, 62], [51, 55, 58], [43, 50, 55], [45, 50, 57]], arp5, wave='tri', arp_vol=0.17,
           drum=[(0, 'k'), (2.5, 'h'), (3, 'k')])

# 6. dünya, buz kalesi: berrak, E majör, çan gibi yüksek arpej
def arp6(ch, b):
    pat = [ch[0]+24, ch[2]+12, ch[1]+24, ch[2]+12, ch[0]+24, ch[1]+12, ch[2]+24, ch[1]+12]
    return [(k * 0.5, pat[k], 0.9) for k in range(8)]
loop_music("music_world06", 88, 8, [[52, 56, 59], [49, 52, 56], [45, 49, 52], [47, 51, 54]], arp6, wave='sin', arp_vol=0.13,
           drum=[(0, 'k'), (2, 'h'), (3, 'k')])

# 7. dünya, şeker fabrikası: oyuncaklı, F majör, sekizlik zıplayan bas
def arp7(ch, b):
    pat = [ch[0]+12, ch[1]+12, ch[2]+12, ch[1]+12, ch[0]+24, ch[2]+12, ch[1]+12, ch[2]+12]
    return [(k * 0.5, pat[k], 0.35) for k in range(8)]
loop_music("music_world07", 124, 8, [[53, 57, 60], [50, 53, 57], [46, 50, 53], [48, 52, 55]], arp7, wave='sq', arp_vol=0.08,
           lead=[(b*4 + o, m, 0.45) for b, ms in enumerate([[77, 76, 72, 74], [74, 72, 69, 72], [70, 72, 74, 77], [76, 72, 67, 72]] * 2)
                 for o, m in zip([0, 1, 2, 3], ms)],
           drum=[(0, 'k'), (1, 'h'), (2, 'k'), (3, 'h'), (3.5, 'h')])

# 8. dünya, langirt: hareketli, A minör, kayan arpej
def arp8(ch, b):
    pat = [ch[0]+12, ch[2]+12, ch[0]+24, ch[2]+12, ch[1]+12, ch[2]+12, ch[0]+24, ch[1]+24]
    return [(k * 0.5, pat[k], 0.3) for k in range(8)]
loop_music("music_world08", 128, 8, [[45, 48, 52], [41, 45, 48], [43, 47, 50], [40, 44, 47]], arp8, wave='sq', arp_vol=0.08,
           drum=[(0, 'k'), (0.5, 'h'), (1, 'k'), (1.5, 'h'), (2, 'k'), (2.5, 'h'), (3, 'k'), (3.5, 'h')])

# 9. dünya, robot laboratuvarı: mekanik, D Dor, on altılık arpej
def arp9(ch, b):
    sc = [62, 64, 65, 67, 69, 71, 72, 74]
    pat = [0, 4, 2, 6, 1, 5, 3, 7]
    return [(k * 0.25, sc[pat[(k + b) % 8]], 0.2) for k in range(16)]
loop_music("music_world09", 104, 8, [[50, 53, 57], [48, 52, 55], [55, 59, 62], [53, 57, 60]], arp9, wave='sq', arp_vol=0.06,
           drum=[(0, 'k'), (1, 'h'), (1.75, 'k'), (2, 'k'), (3, 'h')])

# 10. dünya, altın şehir: görkemli, C majör, geniş akorlar ve melodi
def arp10(ch, b):
    pat = [ch[0]+12, ch[1]+12, ch[2]+12, ch[0]+24]
    return [(k * 1.0, pat[k], 0.9) for k in range(4)] + [(k * 1.0 + 0.5, pat[(k + 2) % 4], 0.4) for k in range(4)]
loop_music("music_world10", 92, 8, [[48, 52, 55], [45, 48, 52], [41, 45, 48], [43, 47, 50]], arp10, wave='tri', arp_vol=0.14,
           lead=[(b*4 + o, m, 1.6) for b, ms in enumerate([[72, 76], [74, 72], [69, 72], [71, 74]] * 2)
                 for o, m in zip([0, 2], ms)],
           drum=[(0, 'k'), (2, 'k'), (3, 'h')])

print(sorted(os.listdir(OUT)))
