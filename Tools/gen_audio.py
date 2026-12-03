# Kasayı Kır ses efektleri ve 1. dünya müziği: tamamen kodla üretilir (lisans sorunu yok).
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
print(sorted(os.listdir(OUT)))
