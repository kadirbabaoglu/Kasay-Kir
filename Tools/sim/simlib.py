import ctypes, json, os, numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
lib = ctypes.CDLL(os.path.join(HERE, "kksim.so"))

class Params(ctypes.Structure):
    _fields_ = [("startBalls", ctypes.c_int), ("speed", ctypes.c_float), ("paddlePct", ctypes.c_float), ("world", ctypes.c_int),
                ("seed", ctypes.c_uint32),
                ("padSpeed", ctypes.c_float), ("decide", ctypes.c_float), ("noise", ctypes.c_float), ("horizon", ctypes.c_float),
                ("capWeight", ctypes.c_float), ("aimMode", ctypes.c_int),
                ("maxTime", ctypes.c_float), ("gridTop", ctypes.c_float), ("paddleY", ctypes.c_float),
                ("plus5", ctypes.c_int), ("shield", ctypes.c_int), ("wide", ctypes.c_int), ("upg", ctypes.c_int)]

class Result(ctypes.Structure):
    _fields_ = [(n, ctypes.c_int) for n in ("win",)] + [("time", ctypes.c_float)] + \
               [(n, ctypes.c_int) for n in ("ballsAtOpen", "bricksLeftAtOpen", "bricksTotal", "goldTotal", "diamonds", "bonusGold",
                                             "lost", "peakBalls", "broken", "capsCaught", "hitsTotal", "bricksLeftEnd")]

lib.simulate.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.POINTER(Params), ctypes.POINTER(Result)]
lib.simulate.restype = ctypes.c_int

PAL = [((255, 223, 94), 1, 1), ((255, 176, 0), 2, 1), ((80, 91, 124), 3, 0),
       ((160, 168, 188), 4, 2), ((140, 149, 171), 4, 3), ((120, 130, 154), 4, 4), ((100, 111, 137), 4, 5),
       ((255, 77, 77), 5, 1), ((168, 85, 247), 6, 0), ((45, 212, 191), 7, 1), ((15, 118, 110), 8, 0),
       ((189, 231, 255), 10, 2), ((52, 211, 153), 9, 1), ((255, 150, 90), 11, 1), ((255, 122, 217), 12, 0)]

def load_level(path):
    im = Image.open(path).convert("RGBA"); a = np.array(im)
    types = np.zeros((60, 40), np.uint8); hp = np.zeros((60, 40), np.uint8)
    cols = np.array([p[0] for p in PAL], np.int32)
    for r in range(60):
        for c in range(40):
            p = a[r, c]
            if p[3] < 128: continue
            d = np.abs(cols - p[:3].astype(np.int32)).max(axis=1)
            j = int(d.argmin())
            if d[j] <= 24: types[r, c], hp[r, c] = PAL[j][1], PAL[j][2]
            else: types[r, c], hp[r, c] = 1, 1
    return types.ravel().copy(), hp.ravel().copy()

# Ekran: 1080x2400 (20:9), çentiksiz. GameController.SetupCamera ile aynı hesap.
def geometry(aspect=1080 / 2400, hud=0.145):
    # Raket ekranın %10'unda (altında parmak şeridi), ızgara ile raket arası en az 2,5 birim
    # (eski düzenin tepki süresi korunsun diye; bkz. geocmp.py).
    min_top = (60 * 0.25 + 2.5) / (1 - hud - 0.10)
    top = max(10 / aspect, min_top)
    return top * (1 - hud), top * 0.10

SKILLS = {
    # padSpeed (birim/sn), karar aralığı (sn), nişan hatası, öngörü (sn), kapsül ilgisi, atış türü
    "zayif": dict(padSpeed=9.0, decide=0.26, noise=0.40, horizon=0.8, capWeight=0.0, aimMode=0),
    "orta":  dict(padSpeed=14.0, decide=0.16, noise=0.22, horizon=1.0, capWeight=2.0, aimMode=1),
    "iyi":   dict(padSpeed=22.0, decide=0.09, noise=0.10, horizon=1.3, capWeight=4.0, aimMode=2),
}

def run(types, hp, start, speed, paddle, world, seed, skill, max_time=400.0, plus5=0, shield=0, wide=0, upg=0):
    gt, py = geometry()
    p = Params(startBalls=start, speed=speed, paddlePct=paddle, world=world, seed=seed, maxTime=max_time,
               gridTop=gt, paddleY=py, plus5=plus5, shield=shield, wide=wide, upg=upg, **SKILLS[skill])
    r = Result()
    lib.simulate(types.ctypes.data, hp.ctypes.data, ctypes.byref(p), ctypes.byref(r))
    return {f[0]: getattr(r, f[0]) for f in Result._fields_}

def levels(root):
    out = []
    for w in range(1, 6):
        meta = json.load(open(os.path.join(root, f"World{w:02d}", "levels.json")))
        paddle = meta.get("paddle", 30)
        for i, lv in enumerate(meta["levels"], 1):
            t, h = load_level(os.path.join(root, f"World{w:02d}", lv["file"]))
            out.append(dict(world=w, idx=i, file=lv["file"], start=lv["startBalls"], two=lv["twoStarBalls"],
                            speed=lv["speed"], boss=lv["boss"], paddle=paddle, types=t, hp=h))
    return out
