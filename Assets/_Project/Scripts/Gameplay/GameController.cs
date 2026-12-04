using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace KasayiKir
{
    // Oyun çekirdeği: raket, nişan, toplar, tuğla ızgarası, +1 top kuralı, kayıp, sayaçlar,
    // PNG'den bölüm, kazanma/kaybetme, yıldızlar, uyarlanan zorluk, kapsüller, his
    // (parçacık, iz, +1 yazısı, ağır çekimle kasa açılışı, ses, müzik, titreşim),
    // hazırlık güçleri, duraklatma ve kayıt, özel tuğlalar (sert, patlayan, çoğaltan, anahtar/kapı,
    // elmas, buz), bölüm içi güçler ve dünyalar arası geçiş. Ekranları GameUi kurar.
    // Toplar genel fizik motorunu kullanmaz; konum/hız dizileri Burst + Jobs ile ilerler.
    public class GameController : MonoBehaviour
    {
        [Tooltip("URP 2D Sprite-Unlit-Default shader'lı malzeme. Sahne kurucu atar.")]
        public Material unlitMaterial;
        [Tooltip("Şu an oynanan dünya (oyun açılınca ilk dünya). Boşsa koddaki deneme kasası açılır.")]
        public WorldConfig world;
        [Tooltip("Bütün dünyalar, sırayla. Dünya kurucu doldurur.")]
        public WorldConfig[] worlds = new WorldConfig[0];

        public const int MaxBalls = 1500;
        const float W = BrickGrid.Width;
        const float BallRadius = 0.06f;
        const float MaxBounce = 60f * Mathf.Deg2Rad;
        const float PaddleH = 0.22f;
        // Raket ekranın altından bu oranda yukarıda; altındaki şerit parmak için (parmak raketi ve topu kapatmasın).
        const float PaddleFrac = 0.10f;
        const float ShieldSeconds = 8f;
        const float WideSeconds = 10f, FireSeconds = 6f, SlowSeconds = 6f;
        const int MultiShotBalls = 20;
        const int DiamondGold = 5;
        const int GiftAfterLosses = 3;
        const float CapsuleChance = 0.006f;   // kırılan tuğla başına kapsül olasılığı
        const float Times3Share = 0.25f;      // kapsüllerin ne kadarı x3
        const int EveryNthSpawns = 3;
        const int MaxShardBricksPerFrame = 40;
        const float SlowMoSeconds = 0.5f;

        enum State { Menu, Aim, Play, Opening, End }

        State state = State.Menu;
        Camera cam;
        float screenTop, gridTop, paddleY, paddleX, paddleHalf, hudFrac = 0.145f;

        BrickGrid grid;
        NativeArray<float2> pos, vel;
        NativeArray<byte> lost;
        NativeArray<float3> ballVerts;
        NativeQueue<int> hits;
        NativeQueue<int2> splits;
        NativeArray<float> cool;
        int ballCount, lostCount, brokenCount, bonusGold;
        float speedMul = 1f, sinceBreak;
        uint jitterSeed;
        float levelSpeed = 10f;
        int levelIndex, lossStreak, startBalls = 1, twoStarTarget;
        Unity.Mathematics.Random rng;

        Mesh ballMesh;
        Transform paddle;
        SpriteRenderer paddleSr;
        Transform grip;
        LineRenderer aimLine;
        GameUi ui;
        Transform field;
        bool paused, shieldPending, widePending;
        float savedTimeScale = 1f, shieldLeft, shieldY;
        SpriteRenderer shieldSr;
        float basePaddleHalf, wideLeft, fireLeft, slowLeft, lastBoom, lastSplitText;
        int shardBricks, diamondsBroken;
        int powersCode = -1;
        readonly System.Collections.Generic.Queue<int> blasts = new System.Collections.Generic.Queue<int>();
        readonly System.Collections.Generic.List<int> opened = new System.Collections.Generic.List<int>();
        Color32[] ballColors;
        bool fireTint;
        static readonly Color32 BallWhite = new Color32(255, 255, 255, 255);
        Color32 ballTint = new Color32(255, 255, 255, 255);
        Color32[] trailColors;
        int fxMode;
        // Bölüm istatistikleri (görevler ve başarımlar için, bölüm bitince Progress'e aktarılır)
        int explosivesBroken, hardBroken, capsCaught, splitCount, peakBalls;
        bool statsFlushed = true, dailyVault;
        int lastWinGold;
        bool winDoubled, continued;
        // İstatistik: denemenin ilk atışında sayılır
        bool attemptLogged, lostShown, giftRun;
        int attemptNo, boosterMask;
        float attemptStart;
        static readonly Color32 BallFire = new Color32(255, 150, 70, 255);
        static readonly Color32[] WorldBg =
        {
            new Color32(11, 18, 48, 255), new Color32(6, 30, 46, 255), new Color32(38, 24, 18, 255),
            new Color32(40, 10, 20, 255), new Color32(22, 14, 42, 255),
            new Color32(8, 26, 54, 255), new Color32(44, 14, 38, 255), new Color32(10, 26, 38, 255),
            new Color32(14, 22, 30, 255), new Color32(36, 26, 8, 255)
        };
        CapsuleSystem caps;
        AudioFx sfx;
        ParticleLayer shards, coins;
        FloatTextPool plusOnes;
        Mesh trailMesh;
        NativeArray<float3> trailVerts;
        Vector3 camBase;
        float shake, lastPlusOne;
        Vector2 lastGoldPos;

        // Kasa açılış sırası
        int openPhase, openStars, convertedBalls, goldShown, ballsAtOpen;
        bool openS2, openS3;
        float openT, convertPerSec, convertAcc;
        Vector2 coinTarget;

        bool aiming, dragging, ignorePress;
        float autoLaunchT;
        float inputBlockUntil;
        float lastPointerX;
        float2 aimDir = new float2(0f, 1f);
        double simMs;
        readonly System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            SaveSystem.Load();
            Loc.Init(SaveSystem.Data.language);
            AdService.Create(transform);
            PrepareWorlds();
            if (unlitMaterial == null)
                unlitMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));

            cam = Camera.main;
            SetupCamera();
            // Oyun alanındaki her şey "Saha" altında; menü ve haritada kapatılır.
            field = new GameObject("Saha").transform;
            field.SetParent(transform, false);
            field.gameObject.SetActive(false);
            rng = new Unity.Mathematics.Random(20261203u);

            pos = new NativeArray<float2>(MaxBalls, Allocator.Persistent);
            vel = new NativeArray<float2>(MaxBalls, Allocator.Persistent);
            lost = new NativeArray<byte>(MaxBalls, Allocator.Persistent);
            ballVerts = new NativeArray<float3>(MaxBalls * 4, Allocator.Persistent);
            trailVerts = new NativeArray<float3>(MaxBalls * 4, Allocator.Persistent);
            hits = new NativeQueue<int>(Allocator.Persistent);
            splits = new NativeQueue<int2>(Allocator.Persistent);
            cool = new NativeArray<float>(MaxBalls, Allocator.Persistent);

            var brickMesh = new Mesh { name = "Tuglalar" };
            brickMesh.MarkDynamic();
            grid = new BrickGrid(brickMesh);
            MakeMeshObject("Tuglalar", brickMesh, new Material(unlitMaterial) { mainTexture = ProcTex.BrickAtlas() }, 0);

            trailMesh = BuildQuadMesh("Izler", trailVerts, new Color32(190, 210, 255, 110));
            trailColors = new Color32[MaxBalls * 4];
            MakeMeshObject("Izler", trailMesh, new Material(unlitMaterial) { mainTexture = ProcTex.Trail() }, 9);
            ballMesh = BuildQuadMesh("Toplar", ballVerts, BallWhite);
            ballColors = new Color32[MaxBalls * 4];
            MakeMeshObject("Toplar", ballMesh, new Material(unlitMaterial) { mainTexture = ProcTex.Circle(32) }, 10);

            shards = new ParticleLayer("Kirintilar", field, new Material(unlitMaterial) { mainTexture = ProcTex.Square(4) }, 2500, 11);
            coins = new ParticleLayer("Paralar", field, new Material(unlitMaterial) { mainTexture = ProcTex.Coin(32) }, 1800, 13) { Gravity = 12f };
            coins.OnArrive = OnCoinArrived;
            plusOnes = new FloatTextPool(field, new Material(unlitMaterial), "+1", 16);
            sfx = new AudioFx(transform);
            sfx.PlayMusic("music_world01");

            BuildPaddle();
            caps = new CapsuleSystem(field, new Material(unlitMaterial));
            BuildAimLine();
            BuildFrame();
            BuildShield();
            BuildTouchZone();
            ui = new GameUi(this);
            AdService.I.StartIfConsentKnown();
        }

        void OnDestroy()
        {
            if (pos.IsCreated) pos.Dispose();
            if (vel.IsCreated) vel.Dispose();
            if (lost.IsCreated) lost.Dispose();
            if (ballVerts.IsCreated) ballVerts.Dispose();
            if (trailVerts.IsCreated) trailVerts.Dispose();
            if (cool.IsCreated) cool.Dispose();
            if (splits.IsCreated) splits.Dispose();
            Time.timeScale = 1f;
            SaveSystem.Save();
            if (hits.IsCreated) hits.Dispose();
            grid?.Dispose();
        }

        void SetupCamera()
        {
            // Ekran genişliği 10 birim; ızgara 15 birim yüksek. Kısa ekranlarda yanlarda boşluk kalır.
            hudFrac = Mathf.Clamp(GameUi.HudFraction(), 0.145f, 0.22f);
            float minTop = (BrickGrid.Rows * BrickGrid.CellSize + 2.5f) / (1f - hudFrac - PaddleFrac);
            screenTop = Mathf.Max(W / cam.aspect, minTop);
            cam.orthographic = true;
            cam.orthographicSize = screenTop * 0.5f;
            camBase = new Vector3(W * 0.5f, screenTop * 0.5f, -10f);
            cam.transform.position = camBase;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(11, 18, 48, 255);
            gridTop = screenTop * (1f - hudFrac);
            paddleY = screenTop * PaddleFrac;
        }

        void StartLevel(int index, bool resetStreak, bool plus5 = false, bool shield = false, bool wide = false, bool daily = false)
        {
            if (!statsFlushed && brokenCount > 0) FlushStats(false, 0, 0);
            continued = false;
            dailyVault = daily;
            attemptLogged = lostShown = giftRun = false;
            boosterMask = (plus5 ? 1 : 0) | (shield ? 2 : 0) | (wide ? 4 : 0);
            int n = LevelCount;
            bool gift = false;
            float paddlePct = world != null ? world.paddleWidthPercent : 30f;
            string label;

            if (n > 0)
            {
                index = (index % n + n) % n;
                if (index != levelIndex || resetStreak) lossStreak = 0;
                levelIndex = index;
                var lv = world.levels[index];
                gift = lossStreak >= GiftAfterLosses;
                if (gift) lossStreak = 0;
                giftRun = gift;
                int unknown = lv.map != null ? grid.LoadFromTexture(lv.map, gridTop) : 0;
                if (lv.map == null) grid.LoadTestVault(gridTop);
                if (unknown > 0) Debug.LogWarning($"[KasayiKir] {lv.map.name}: {unknown} piksel tanınmayan renkte, normal tuğla sayıldı.");
                levelSpeed = lv.ballSpeed > 0f ? lv.ballSpeed : world.defaultBallSpeed;
                startBalls = Mathf.Clamp(lv.startBalls, 1, 20);
                twoStarTarget = lv.twoStarBalls;
                label = Loc.F("levelN", LevelLabel(index));
                sfx.PlayMusic($"music_world{WorldNumber:00}");
            }
            else
            {
                grid.LoadTestVault(gridTop);
                levelSpeed = 10f;
                startBalls = 1;
                twoStarTarget = 100;
                label = "Test";
            }

            if (gift) startBalls += 3;
            if (plus5) startBalls += 5;
            if (gift) paddlePct *= 1.5f;   // hediye bütün bölüm boyu; hazırlık gücü ilk 25 sn (Launch)
            basePaddleHalf = W * paddlePct * 0.005f;
            wideLeft = fireLeft = slowLeft = 0f;
            UpdatePaddleSize();
            SetFireTint(false);
            cam.backgroundColor = WorldBg[(WorldNumber - 1) % WorldBg.Length];
            blasts.Clear();
            while (splits.TryDequeue(out _)) { }
            diamondsBroken = explosivesBroken = hardBroken = capsCaught = splitCount = 0;
            peakBalls = 0;
            statsFlushed = false;
            ApplyLooks();

            caps.Clear();
            shards.Clear();
            coins.Clear();
            plusOnes.Clear();
            ui?.SetGoldOverride(null);
            paused = false;
            Time.timeScale = 1f;
            shake = 0f;
            shieldLeft = 0f;
            shieldPending = shield;
            widePending = wide;
            shieldSr.enabled = shield;
            ballCount = startBalls;
            for (int i = 0; i < ballCount; i++) { vel[i] = float2.zero; lost[i] = 0; cool[i] = 0f; }
            lostCount = brokenCount = bonusGold = 0;
            speedMul = 1f;
            sinceBreak = 0f;
            paddleX = W * 0.5f;
            aiming = dragging = false;
            aimLine.enabled = false;
            state = State.Aim;
            BlockInput();
            ui?.SetLevel(label);
            string hint = NewBrickHint() ?? (gift ? Loc.T("hintGift") : null);
            ui?.ShowHint(hint != null ? hint + "\n" + Loc.T("hint") : Loc.T("hint"));
            powersCode = -1;
            ui?.SetPowers("");
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) ui.Back();   // Android geri tuşu
            if (state == State.Menu || paused)
            {
                ui.Tick(Time.unscaledDeltaTime, ballCount, lostCount, grid.BricksLeft, grid.GoldLeft, grid.GoldTotal, simMs);
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            sfx.FrameStart();
            HandleInput();
            switch (state)
            {
                case State.Aim:
                    for (int k = 0; k < ballCount; k++)
                        pos[k] = new float2(paddleX + (k - (ballCount - 1) * 0.5f) * 0.15f, paddleY + PaddleH * 0.5f + BallRadius + 0.01f);
                    break;
                case State.Play:
                    Simulate(dt);
                    break;
                case State.Opening:
                    UpdateOpening(dt);
                    break;
            }

            RenderBalls();
            grid.Upload();
            shards.Tick(dt);
            coins.Tick(dt);
            plusOnes.Tick(dt);
            UpdateShake(Time.unscaledDeltaTime);
            paddle.position = new Vector3(paddleX, paddleY, 0f);
            grip.position = new Vector3(paddleX, grip.position.y, 0f);
            ui.Tick(Time.unscaledDeltaTime, ballCount, lostCount, grid.BricksLeft, grid.GoldLeft, grid.GoldTotal, simMs);
        }

        void UpdateShake(float udt)
        {
            if (shake <= 0f) { cam.transform.position = camBase; return; }
            shake = Mathf.Max(0f, shake - udt * 0.9f);
            float2 o = rng.NextFloat2Direction() * shake;
            cam.transform.position = camBase + new Vector3(o.x, o.y, 0f);
        }

        void Simulate(float dt)
        {
            grid.TickMovers(dt);
            sinceBreak += dt;
            if (sinceBreak > 10f) speedMul = Mathf.Min(1.6f, speedMul + dt * 0.06f);
            // Döngü kırıcı: 10 sn tuğla kırılmazsa ±0,15 rad, 20 sn kırılmazsa ±0,4 rad sekme sapması.
            float jitter = sinceBreak > 20f ? 0.4f : (sinceBreak > 10f ? 0.15f : 0f);
            jitterSeed++;
            float speed = levelSpeed * speedMul * (slowLeft > 0f ? 0.55f : 1f);
            int sub = math.clamp((int)math.ceil(speed * dt / (BrickGrid.CellSize * 0.45f)), 2, 4);

            sw.Restart();
            new BallStepJob
            {
                Pos = pos, Vel = vel, Lost = lost, Cells = grid.Cells, Hits = hits.AsParallelWriter(),
                Splits = splits.AsParallelWriter(), Cool = cool,
                Dt = dt, Speed = speed, Radius = BallRadius, Cell = BrickGrid.CellSize, GridTop = gridTop,
                Width = W, CeilingY = gridTop, PaddleX = paddleX, PaddleTop = paddleY + PaddleH * 0.5f,
                PaddleHalf = paddleHalf, LoseY = -0.2f, MaxBounce = MaxBounce,
                ShieldY = shieldLeft > 0f ? shieldY : -100f, Jitter = jitter, Seed = jitterSeed,
                Cols = BrickGrid.Cols, Rows = BrickGrid.Rows, Substeps = sub
            }.Schedule(ballCount, 32).Complete();

            // Çoğaltandan geçen top ikiye bölünür (dizinler kayıplar silinmeden önce geçerli).
            while (splits.TryDequeue(out int2 sp)) SplitBall(sp.x, sp.y, speed);

            // Ekrandan çıkan toplar gider.
            for (int i = 0; i < ballCount;)
            {
                if (lost[i] != 0)
                {
                    ballCount--;
                    pos[i] = pos[ballCount];
                    vel[i] = vel[ballCount];
                    lost[i] = lost[ballCount];
                    cool[i] = cool[ballCount];
                    lost[ballCount] = 0;
                    lostCount++;
                }
                else i++;
            }

            // Vuruşlar: kırılan her 3. tuğla yeni bir top doğurur; patlayanlar zincirleme kırar.
            shardBricks = 0;
            bool fire = fireLeft > 0f;
            while (hits.TryDequeue(out int c))
            {
                byte kind = grid.Hit(c, fire, out bool broke);
                if (kind == BrickGrid.Empty)
                {
                    if (grid.Cells[c] == BrickGrid.Bumper) Chip(c, BrickGrid.Bumper);
                    continue;
                }
                if (broke) OnBroken(c, kind);
                else Chip(c, kind);
            }
            while (blasts.Count > 0) Blast(blasts.Dequeue());
            caps.Tick(dt, paddleX, paddleY + PaddleH * 0.5f, paddleHalf, OnCapsule);
            TickPowers(dt);
            if (ballCount > peakBalls) peakBalls = ballCount;
            if (shieldLeft > 0f)
            {
                // Kalkanın son 2 saniyesi yanıp söner.
                shieldLeft -= dt;
                shieldSr.enabled = shieldLeft > 2f || Mathf.Repeat(shieldLeft, 0.3f) > 0.12f;
                if (shieldLeft <= 0f) shieldSr.enabled = false;
            }
            sw.Stop();
            simMs = sw.Elapsed.TotalMilliseconds;

            if (state != State.Play) return;
            if (grid.GoldLeft == 0) BeginOpening();
            else if (ballCount == 0) EndGame(false);
        }

        Vector2 CellCenter(int c)
        {
            int col = c % BrickGrid.Cols, row = c / BrickGrid.Cols;
            return new Vector2((col + 0.5f) * BrickGrid.CellSize, gridTop - (row + 0.5f) * BrickGrid.CellSize);
        }

        // Kırılan tuğla kendi renginde 4-6 küçük kareye dağılır.
        void BreakShards(Vector2 at, byte kind)
        {
            Color32 baseC = BrickGrid.ColorOf(kind);
            int n = 4 + (int)(rng.NextUInt() % 3u);
            for (int k = 0; k < n; k++)
            {
                var v = new Vector2(rng.NextFloat(-2.2f, 2.2f), rng.NextFloat(0.4f, 3.2f));
                shards.Burst(at + new Vector2(rng.NextFloat(-0.08f, 0.08f), rng.NextFloat(-0.08f, 0.08f)), v,
                    rng.NextFloat(0.05f, 0.085f), rng.NextFloat(0.3f, 0.55f), ShardColor(baseC));
            }
        }

        // Son altın tuğla: yarım saniye ağır çekim, sonra kasa açılır, paralar fışkırır,
        // kalan toplar tek tek altına dönüşüp sayaca uçar.
        void BeginOpening()
        {
            state = State.Opening;
            openPhase = 0;
            openT = 0f;
            dragging = false;
            caps.Clear();
            shieldLeft = 0f;
            shieldSr.enabled = false;
            fireLeft = slowLeft = 0f;
            SetFireTint(false);
            ui.SetPowers("");
            ballsAtOpen = ballCount;
            openS2 = ballCount >= twoStarTarget;
            openS3 = grid.BricksLeft == 0;
            openStars = 1 + (openS2 ? 1 : 0) + (openS3 ? 1 : 0);
            lossStreak = 0;
            convertedBalls = 0;
            goldShown = 0;
            Time.timeScale = 0.3f;
        }

        void UpdateOpening(float dt)
        {
            openT += Time.unscaledDeltaTime;
            switch (openPhase)
            {
                case 0:
                    Simulate(dt);
                    if (openT < SlowMoSeconds) return;
                    Time.timeScale = 1f;
                    openPhase = 1;
                    shake = 0.35f;
                    Haptics.Strong();
                    sfx.Vault();
                    for (int k = 0; k < 70; k++)
                    {
                        float a = rng.NextFloat(-1.1f, 1.1f), sp = rng.NextFloat(4f, 9f);
                        coins.Burst(lastGoldPos, new Vector2(math.sin(a), math.cos(a)) * sp, 0.2f, rng.NextFloat(0.9f, 1.4f), new Color32(255, 200, 61, 255));
                    }
                    return;
                case 1:
                    if (openT < SlowMoSeconds + 0.45f) return;
                    openPhase = 2;
                    ui.SetGoldOverride(Loc.F("goldPlus", 0));
                    Vector2 sp2 = ui.GoldScreenPos;
                    Vector3 tw = cam.ScreenToWorldPoint(new Vector3(sp2.x, sp2.y, 0f));
                    coinTarget = new Vector2(tw.x, tw.y);
                    convertPerSec = Mathf.Max(25f, ballCount / 1.1f);
                    convertAcc = 0f;
                    return;
                case 2:
                    convertAcc += Time.unscaledDeltaTime * convertPerSec;
                    int k2 = (int)convertAcc;
                    convertAcc -= k2;
                    for (int j = 0; j < k2 && ballCount > 0; j++)
                    {
                        ballCount--;
                        convertedBalls++;
                        Vector2 from = new Vector2(pos[ballCount].x, pos[ballCount].y);
                        Vector2 ctrl = (from + coinTarget) * 0.5f + new Vector2(rng.NextFloat(-2.5f, 2.5f), rng.NextFloat(0.5f, 3f));
                        coins.Home(from, ctrl, coinTarget, 0.16f, rng.NextFloat(0.45f, 0.7f), new Color32(255, 200, 61, 255));
                    }
                    if (ballCount == 0) openPhase = 3;
                    return;
                default:
                    if (coins.HomingCount == 0 || openT > 8f) ShowWin();
                    return;
            }
        }

        void OnCoinArrived()
        {
            if (state != State.Opening) return;
            goldShown++;
            sfx.Coin();
            ui.SetGoldOverride(Loc.F("goldPlus", GameUi.Num(goldShown)));
        }

        // Kazanınca: altın, yıldız ve sonraki bölümün kilidi kaydedilir, sonuç penceresi açılır.
        void ShowWin()
        {
            state = State.End;
            LastWon = true;
            ui.SetGoldOverride(null);
            sfx.Win();
            int gold = convertedBalls + bonusGold + openStars * Economy.StarGold;
            if (dailyVault) { gold *= Economy.DailyVaultMultiplier; Progress.MarkVaultDone(); }
            var d = SaveSystem.Data;
            int g = GlobalIndex(levelIndex);
            bool worldDone = levelIndex == LevelCount - 1 && d.stars[g] == 0;
            d.gold += gold;
            lastWinGold = gold;
            winDoubled = false;
            AdService.OnLevelEnd();
            d.stars[g] = Mathf.Max(d.stars[g], openStars);
            d.unlockedLevel = Mathf.Max(d.unlockedLevel, g + 1);
            SaveSystem.Save();
            ui.ShowWin(new WinInfo
            {
                stars = openStars, ballsAtOpen = ballsAtOpen, target = twoStarTarget, bricksLeft = grid.BricksLeft,
                converted = convertedBalls, gold = gold, s2 = openS2, s3 = openS3, daily = dailyVault
            });
            FlushStats(true, ballsAtOpen, openStars, worldDone);
        }

        // Yakalanan kapsülün etkisi. +3: raketten 3 top. x3: her top üçe bölünür (sınırın üstü altın).
        // Çoklu atış: raketten 20 top. Geniş raket, ateş topu, kalkan, yavaş zaman: süreli.
        void OnCapsule(CapsuleSystem.Kind kind, Vector2 at)
        {
            capsCaught++;
            sfx.Capsule();
            Haptics.Light();
            float speed = levelSpeed * speedMul;
            float2 from = new float2(paddleX, paddleY + PaddleH * 0.5f + BallRadius + 0.01f);
            switch (kind)
            {
                case CapsuleSystem.Kind.Plus3:
                    for (int k = -1; k <= 1; k++) AddBall(from + new float2(k * 0.15f, 0f), k * 0.35f, speed);
                    break;
                case CapsuleSystem.Kind.Times3:
                    int n = ballCount;
                    for (int i = 0; i < n; i++)
                    {
                        float2 v = math.normalizesafe(vel[i], new float2(0f, 1f));
                        float baseA = math.atan2(v.x, v.y);
                        AddBall(pos[i], baseA + 0.35f, speed);
                        AddBall(pos[i], baseA - 0.35f, speed);
                    }
                    break;
                case CapsuleSystem.Kind.Multi:
                    for (int k = 0; k < MultiShotBalls; k++)
                        AddBall(from, -1f + 2f * k / (MultiShotBalls - 1), speed);
                    break;
                case CapsuleSystem.Kind.Wide:
                    wideLeft = Mathf.Max(wideLeft, PowerSeconds(0, WideSeconds));
                    UpdatePaddleSize();
                    break;
                case CapsuleSystem.Kind.Fire:
                    fireLeft = Mathf.Max(fireLeft, PowerSeconds(1, FireSeconds));
                    SetFireTint(true);
                    break;
                case CapsuleSystem.Kind.Shield:
                    shieldLeft = Mathf.Max(shieldLeft, PowerSeconds(2, ShieldSeconds));
                    shieldSr.enabled = true;
                    break;
                case CapsuleSystem.Kind.Slow:
                    slowLeft = Mathf.Max(slowLeft, PowerSeconds(3, SlowSeconds));
                    break;
            }
        }

        // Mağazada her güç 5 seviye uzatılır (seviye başına +1 sn).
        static float PowerSeconds(int power, float baseSeconds) =>
            baseSeconds + (SaveSystem.Data != null ? SaveSystem.Data.powerLevels[power] : 0);

        CapsuleSystem.Kind PickCapsule()
        {
            if (WorldNumber <= 1) return rng.NextFloat() < Times3Share ? CapsuleSystem.Kind.Times3 : CapsuleSystem.Kind.Plus3;
            bool hard = (grid.TypeMask & ((1 << BrickGrid.Hard) | (1 << BrickGrid.Ice))) != 0;
            float r = rng.NextFloat() * (hard ? 100f : 90f);
            if ((r -= 28f) < 0f) return CapsuleSystem.Kind.Plus3;
            if ((r -= 14f) < 0f) return CapsuleSystem.Kind.Times3;
            if ((r -= 14f) < 0f) return CapsuleSystem.Kind.Multi;
            if ((r -= 12f) < 0f) return CapsuleSystem.Kind.Wide;
            if ((r -= 12f) < 0f) return CapsuleSystem.Kind.Shield;
            if ((r -= 10f) < 0f) return CapsuleSystem.Kind.Slow;
            return CapsuleSystem.Kind.Fire;
        }

        void TickPowers(float dt)
        {
            if (wideLeft > 0f && (wideLeft -= dt) <= 0f) UpdatePaddleSize();
            if (fireLeft > 0f && (fireLeft -= dt) <= 0f) SetFireTint(false);
            if (slowLeft > 0f) slowLeft -= dt;

            // Alttaki güç yazısı yalnız saniye değişince yenilenir.
            int w = Mathf.CeilToInt(Mathf.Max(0f, wideLeft)), f = Mathf.CeilToInt(Mathf.Max(0f, fireLeft));
            int sl = Mathf.CeilToInt(Mathf.Max(0f, slowLeft));
            int sh = state == State.Play ? Mathf.CeilToInt(Mathf.Max(0f, shieldLeft)) : 0;
            int code = w + f * 100 + sl * 10000 + sh * 1000000;
            if (code == powersCode) return;
            powersCode = code;
            var sb = new System.Text.StringBuilder();
            AppendPower(sb, "pWide", w);
            AppendPower(sb, "pFire", f);
            AppendPower(sb, "pSlow", sl);
            AppendPower(sb, "pShield", sh);
            ui.SetPowers(sb.ToString());
        }

        static void AppendPower(System.Text.StringBuilder sb, string key, int seconds)
        {
            if (seconds <= 0) return;
            if (sb.Length > 0) sb.Append("    ");
            sb.Append(Loc.T(key)).Append(' ').Append(seconds);
        }

        void UpdatePaddleSize()
        {
            paddleHalf = Mathf.Min(basePaddleHalf * (wideLeft > 0f ? 1.5f : 1f), W * 0.25f);
            paddleSr.size = new Vector2(paddleHalf * 2f, PaddleH);
            paddleX = Mathf.Clamp(paddleX, paddleHalf, W - paddleHalf);
        }

        void SetFireTint(bool on, bool force = false)
        {
            if (!force && fireTint == on && ballColors != null && ballColors[0].a != 0) return;
            fireTint = on;
            var c = on ? BallFire : ballTint;
            for (int i = 0; i < ballColors.Length; i++) ballColors[i] = c;
            ballMesh.colors32 = ballColors;
        }

        // Mağazadan seçilen raket, top ve kırılma efekti.
        public void ApplyLooks()
        {
            var d = SaveSystem.Data;
            paddleSr.color = Economy.PaddleColors[Mathf.Clamp(d.selPaddle, 0, Economy.PaddleColors.Length - 1)];
            ballTint = Economy.BallColors[Mathf.Clamp(d.selBall, 0, Economy.BallColors.Length - 1)];
            fxMode = Mathf.Clamp(d.selFx, 0, Economy.FxPrice.Length - 1);
            SetFireTint(fireTint, true);
            var tc = new Color32((byte)((ballTint.r + 190) / 2), (byte)((ballTint.g + 210) / 2), (byte)((ballTint.b + 255) / 2), 110);
            for (int i = 0; i < trailColors.Length; i++) trailColors[i] = tc;
            trailMesh.colors32 = trailColors;
        }

        Color32 ShardColor(Color32 brick)
        {
            switch (fxMode)
            {
                case 1: return Color.HSVToRGB(rng.NextFloat(), 0.65f, 1f);                                         // konfeti
                case 2: return Color32.Lerp(new Color32(190, 235, 255, 255), new Color32(255, 255, 255, 255), rng.NextFloat()); // cam
                case 3: byte v = (byte)rng.NextInt(200, 256); return new Color32(v, v, v, 255);                     // piksel
                case 4: return Color32.Lerp(new Color32(255, 70, 30, 255), new Color32(255, 220, 90, 255), rng.NextFloat());   // alev
                default: return brick;
            }
        }

        // Bölüm bir kez bittiğinde (kazanma, kaybetme, çıkış) istatistikler, görevler ve başarımlar.
        void FlushStats(bool won, int ballsOpen, int stars, bool worldDone = false)
        {
            if (statsFlushed) return;
            statsFlushed = true;
            if (attemptLogged)
                Telemetry.LevelEnd(WorldNumber, levelIndex + 1, attemptNo, won ? "win" : lostShown ? "lose" : "quit", stars, ballsOpen,
                    Mathf.RoundToInt(Time.realtimeSinceStartup - attemptStart), brokenCount, won ? lastWinGold : 0, continued);
            var st = new Progress.LevelStats
            {
                bricks = brokenCount, diamonds = diamondsBroken, explosives = explosivesBroken, hard = hardBroken,
                caps = capsCaught, splits = splitCount, peak = peakBalls, ballsAtOpen = ballsOpen, stars = stars,
                won = won, boss = IsBoss(levelIndex), dailyVault = dailyVault, worldDone = worldDone
            };
            var fresh = Progress.AddLevel(st, MaxWorldReached);
            SaveSystem.Save();
            foreach (var a in fresh) ui.Toast(Loc.F("achUnlocked", Loc.T("a_" + a.id), GameUi.Num(a.reward)));
        }

        public int MaxWorldReached
        {
            get
            {
                int m = 1;
                foreach (var w in worlds) if (IsWorldUnlocked(w.worldNumber)) m = Mathf.Max(m, w.worldNumber);
                return m;
            }
        }

        // ---------- özel tuğlalar ----------
        void OnBroken(int c, byte kind)
        {
            brokenCount++;
            Vector2 cellPos = CellCenter(c);
            if (kind == BrickGrid.Gold) lastGoldPos = cellPos;
            if (shardBricks++ < MaxShardBricksPerFrame) BreakShards(cellPos, kind);
            sfx.Hit();
            if (brokenCount % 10 == 0) Haptics.Light();
            sinceBreak = 0f;
            speedMul = 1f;
            if (brokenCount % EveryNthSpawns == 0) SpawnFromCell(c);
            if (rng.NextFloat() < CapsuleChance) caps.Spawn(cellPos, PickCapsule());

            switch (kind)
            {
                case BrickGrid.Hard:
                case BrickGrid.Ice:
                    hardBroken++;
                    break;
                case BrickGrid.Diamond:
                    bonusGold += DiamondGold;
                    diamondsBroken++;
                    sfx.Gem();
                    for (int k = 0; k < 3; k++)
                        coins.Burst(cellPos, new Vector2(rng.NextFloat(-1.5f, 1.5f), rng.NextFloat(2f, 4f)), 0.11f, 0.5f, new Color32(255, 200, 61, 255));
                    break;
                case BrickGrid.Explosive:
                    explosivesBroken++;
                    blasts.Enqueue(c);
                    break;
                case BrickGrid.Key:
                    if (grid.OpenDoors(opened) > 0)
                    {
                        foreach (int d in opened) BreakShards(CellCenter(d), BrickGrid.Door);
                        sfx.Door();
                        shake = Mathf.Max(shake, 0.15f);
                        Haptics.Medium();
                        ui.Toast(Loc.T("doorsOpen"));
                    }
                    break;
            }
        }

        // Kırılmadan yalnız çatlayan sert/buz tuğla.
        void Chip(int c, byte kind)
        {
            sfx.Clink();
            if (shardBricks++ >= MaxShardBricksPerFrame) return;
            Vector2 at = CellCenter(c);
            Color32 col = BrickGrid.ColorOf(kind);
            for (int k = 0; k < 2; k++)
                shards.Burst(at, new Vector2(rng.NextFloat(-1.5f, 1.5f), rng.NextFloat(0.5f, 2f)), 0.05f, 0.3f, col);
        }

        // Patlayan tuğla çevresindeki 8 hücredeki tuğlaları canına bakmadan kırar (zincirleme).
        void Blast(int c)
        {
            int col = c % BrickGrid.Cols, row = c / BrickGrid.Cols;
            Vector2 at = CellCenter(c);
            if (Time.unscaledTime - lastBoom > 0.08f)
            {
                lastBoom = Time.unscaledTime;
                sfx.Boom();
                Haptics.Medium();
                shake = Mathf.Max(shake, 0.12f);
            }
            for (int k = 0; k < 10; k++)
            {
                float a = rng.NextFloat(0f, 6.283f), sp = rng.NextFloat(2f, 5f);
                shards.Burst(at, new Vector2(math.cos(a), math.sin(a)) * sp, rng.NextFloat(0.06f, 0.1f), rng.NextFloat(0.3f, 0.5f),
                    k % 2 == 0 ? new Color32(255, 120, 50, 255) : new Color32(255, 220, 90, 255));
            }
            for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                int r2 = row + dr, c2 = col + dc;
                if (r2 < 0 || r2 >= BrickGrid.Rows || c2 < 0 || c2 >= BrickGrid.Cols) continue;
                int n = r2 * BrickGrid.Cols + c2;
                byte k2 = grid.ForceBreak(n);
                if (k2 != BrickGrid.Empty) OnBroken(n, k2);
            }
        }

        // Çoğaltandan geçen topun yanında, 20° yana sapan yeni bir top doğar.
        void SplitBall(int cell, int i, float speed)
        {
            if (i >= ballCount || lost[i] != 0 || grid.Cells[cell] != BrickGrid.Multiplier) return;
            bool gone = grid.UseMultiplier(cell);
            float2 v = math.normalizesafe(vel[i], new float2(0f, 1f));
            float a = math.atan2(v.x, v.y);
            int before = ballCount;
            AddBall(pos[i], a + 0.35f, speed);
            if (ballCount > before) cool[ballCount - 1] = 0.35f;
            splitCount++;
            sfx.Split();
            if (Time.time - lastSplitText > 0.1f)
            {
                lastSplitText = Time.time;
                plusOnes.Spawn(new Vector2(pos[i].x, pos[i].y + 0.15f));
            }
            if (gone) BreakShards(CellCenter(cell), BrickGrid.Multiplier);
        }

        // Bölümde ilk kez görülen tuğla türleri için kısa ipucu (en çok iki satır).
        string NewBrickHint()
        {
            var d = SaveSystem.Data;
            int fresh = grid.TypeMask & ~d.seenBricks;
            d.seenBricks |= grid.TypeMask;
            if (fresh == 0) return null;
            SaveSystem.Save();
            byte[] order = { BrickGrid.Hard, BrickGrid.Diamond, BrickGrid.Explosive, BrickGrid.Multiplier, BrickGrid.Key, BrickGrid.Ice,
                             BrickGrid.Mover, BrickGrid.Bumper };
            var sb = new System.Text.StringBuilder();
            int lines = 0;
            foreach (byte t in order)
            {
                if ((fresh & (1 << t)) == 0 || lines == 2) continue;
                if (lines++ > 0) sb.Append('\n');
                sb.Append("<color=#FFD66B>").Append(Loc.T("newTag")).Append("</color>  ").Append(Loc.T("nb" + t));
            }
            return lines > 0 ? sb.ToString() : null;
        }

        void AddBall(float2 p, float angleFromUp, float speed)
        {
            if (ballCount >= MaxBalls) { bonusGold++; return; }
            int i = ballCount++;
            pos[i] = p;
            vel[i] = new float2(math.sin(angleFromUp), math.cos(angleFromUp)) * speed;
            lost[i] = 0;
            cool[i] = 0f;
        }

        void SpawnFromCell(int c)
        {
            if (ballCount >= MaxBalls) { bonusGold++; return; }
            int col = c % BrickGrid.Cols, row = c / BrickGrid.Cols;
            int i = ballCount++;
            pos[i] = new float2((col + 0.5f) * BrickGrid.CellSize, gridTop - (row + 0.5f) * BrickGrid.CellSize);
            float a = rng.NextFloat(-0.45f, 0.45f);
            vel[i] = new float2(math.sin(a), math.cos(a)) * levelSpeed * speedMul;
            lost[i] = 0;
            cool[i] = 0f;
            if (Time.time - lastPlusOne > 0.08f)
            {
                lastPlusOne = Time.time;
                plusOnes.Spawn(new Vector2(pos[i].x, pos[i].y + 0.15f));
            }
        }

        public void StressTest()
        {
            if (!(DevBuild || StoreShots) || (state != State.Aim && state != State.Play)) return;
            if (state == State.Aim) Launch(new float2(0f, 1f));
            float speed = levelSpeed * speedMul;
            for (int k = 0; k < 1000 && ballCount < MaxBalls; k++)
            {
                int i = ballCount++;
                pos[i] = new float2(rng.NextFloat(0.3f, W - 0.3f), rng.NextFloat(paddleY + 0.6f, gridTop - 12f));
                float a = rng.NextFloat(-1f, 1f);
                vel[i] = new float2(math.sin(a), math.cos(a)) * speed;
                lost[i] = 0;
                cool[i] = 0f;
            }
        }

        // Geliştirici düğmesi: 60 top ekler ve bütün altın tuğlaları kırar; sonuç ekranını denemek için.
        public void DebugWin()
        {
            if (!(DevBuild || StoreShots) || (state != State.Aim && state != State.Play)) return;
            if (state == State.Aim) Launch(new float2(0f, 1f));
            float speed = levelSpeed * speedMul;
            for (int k = 0; k < 60 && ballCount < MaxBalls; k++)
            {
                int i = ballCount++;
                pos[i] = new float2(rng.NextFloat(0.3f, W - 0.3f), rng.NextFloat(paddleY + 0.6f, paddleY + 4f));
                float a = rng.NextFloat(-0.6f, 0.6f);
                vel[i] = new float2(math.sin(a), math.cos(a)) * speed;
                lost[i] = 0;
                cool[i] = 0f;
            }
            for (int c = 0; c < BrickGrid.Cols * BrickGrid.Rows; c++)
            {
                if (grid.Cells[c] != BrickGrid.Gold) continue;
                byte kind = grid.ForceBreak(c);
                if (kind != BrickGrid.Empty) OnBroken(c, kind);
            }
        }

        // Geliştirici düğmesi: bütün toplar düşmüş sayılır; kaybetme penceresini ve reklamla devamı denemek için.
        public void DebugLose()
        {
            if (!DevBuild || (state != State.Aim && state != State.Play)) return;
            ballCount = 0;
            EndGame(false);
        }

        void Launch(float2 dir)
        {
            if (!attemptLogged && LevelCount > 0)
            {
                attemptLogged = true;
                attemptStart = Time.realtimeSinceStartup;
                int g = GlobalIndex(levelIndex);
                var att = SaveSystem.Data.attempts;
                attemptNo = g >= 0 && g < att.Length ? ++att[g] : 1;
                Telemetry.LevelStart(WorldNumber, levelIndex + 1, attemptNo, boosterMask, giftRun, dailyVault);
            }
            // Birden çok başlangıç topu küçük bir yelpaze halinde çıkar.
            for (int k = 0; k < ballCount; k++)
            {
                float a = (k - (ballCount - 1) * 0.5f) * 0.07f;
                float c = math.cos(a), sn = math.sin(a);
                vel[k] = new float2(dir.x * c - dir.y * sn, dir.x * sn + dir.y * c) * levelSpeed;
            }
            aiming = false;
            aimLine.enabled = false;
            ui.ShowHint(null);
            if (shieldPending) { shieldLeft = Economy.BoosterShieldSeconds; shieldPending = false; }
            if (widePending) { wideLeft = Mathf.Max(wideLeft, Economy.BoosterWideSeconds); widePending = false; UpdatePaddleSize(); }
            sinceBreak = 0f;
            state = State.Play;
            sfx.Launch();
        }

        void EndGame(bool win)
        {
            state = State.End;
            LastWon = false;
            dragging = false;
            caps.Clear();
            shieldLeft = 0f;
            shieldSr.enabled = false;
            fireLeft = slowLeft = wideLeft = 0f;
            ui.SetPowers("");
            lossStreak++;
            sfx.Lose();
            Haptics.Medium();
            int pct = grid.GoldTotal == 0 ? 0 : Mathf.RoundToInt(100f * (grid.GoldTotal - grid.GoldLeft) / grid.GoldTotal);
            AdService.OnLevelEnd();
            lostShown = true;
            ui.ShowLose(pct, lossStreak >= GiftAfterLosses);
            // İstatistik burada değil, oyuncu sonuç penceresinden çıkınca yazılır (reklamla devam edebilir).
        }

        // Kaybedince ödüllü reklamla devam: aynı tuğlalarla, raketin üstünde 10 top. Deneme başına bir kez.
        public bool CanContinue => state == State.End && !continued && grid != null && grid.GoldLeft > 0;

        public void ContinueWithBalls(int n)
        {
            if (!CanContinue) return;
            continued = true;
            lossStreak = Mathf.Max(0, lossStreak - 1);
            ballCount = Mathf.Min(n, MaxBalls);
            for (int i = 0; i < ballCount; i++) { vel[i] = float2.zero; lost[i] = 0; cool[i] = 0f; }
            speedMul = 1f;
            sinceBreak = 0f;
            aiming = dragging = false;
            aimLine.enabled = false;
            state = State.Aim;
            BlockInput();
            ui.ShowHint(Loc.T("hint"));
        }

        // Kazanınca ödüllü reklamla bölüm altını bir kez daha verilir.
        public bool CanDoubleWin => !winDoubled && lastWinGold > 0;

        public int DoubleWinGold()
        {
            if (!CanDoubleWin) return 0;
            winDoubled = true;
            SaveSystem.Data.gold += lastWinGold;
            SaveSystem.Save();
            return lastWinGold;
        }

        void HandleInput()
        {
            var p = Pointer.current;
            if (p == null) return;
            Vector2 sp = p.position.ReadValue();
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, 0f));
            bool down = p.press.wasPressedThisFrame;
            bool held = p.press.isPressed;
            bool up = p.press.wasReleasedThisFrame;

            // Açık pencere varken dokunuş oyuna gitmez; pencere kapanınca parmak kalkana kadar beklenir.
            if (ui.Blocking)
            {
                aiming = dragging = false;
                aimLine.enabled = false;
                ignorePress = held;
                return;
            }
            // Bir düğmeyle bölüm başlayınca ya da pencere kapanınca aynı dokunuş oyuna geçmesin.
            if (Time.unscaledTime < inputBlockUntil)
            {
                ignorePress = held;
                return;
            }
            if (down && ui.IsOverHudButton(sp)) ignorePress = true;
            if (ignorePress)
            {
                if (!held || up) ignorePress = false;
                return;
            }

            switch (state)
            {
                case State.Aim:
                    if (StoreShots && !aiming)
                    {
                        // Mağaza/video modunda ilk atış kendiliğinden yapılır: nişan çizgisi sola, sağa gezer, sonra atış.
                        if (autoLaunchT == 0f) botAim = BotAimAngle();
                        autoLaunchT += Time.deltaTime;
                        float k = Mathf.Clamp01(autoLaunchT / 1.5f);
                        float sweep = k < 0.5f ? Mathf.Lerp(-0.6f, 0.55f, Mathf.SmoothStep(0f, 1f, k * 2f))
                                               : Mathf.Lerp(0.55f, botAim, Mathf.SmoothStep(0f, 1f, k * 2f - 1f));
                        aimDir = new float2(math.sin(sweep), math.cos(sweep));
                        float2 ao = pos[0];
                        aimLine.enabled = true;
                        aimLine.SetPosition(0, new Vector3(ao.x, ao.y, 0f));
                        aimLine.SetPosition(1, new Vector3(ao.x + aimDir.x * 7f, ao.y + aimDir.y * 7f, 0f));
                        if (autoLaunchT > 1.7f) { autoLaunchT = 0f; Launch(aimDir); }
                        break;
                    }
                    if (down) aiming = true;
                    if (aiming && held)
                    {
                        float2 o = pos[0];
                        float2 d = new float2(w.x, w.y) - o;
                        if (d.y < 0.3f) d.y = 0.3f;
                        float ang = math.clamp(math.atan2(d.x, d.y), -1.2f, 1.2f);
                        aimDir = new float2(math.sin(ang), math.cos(ang));
                        aimLine.enabled = true;
                        aimLine.SetPosition(0, new Vector3(o.x, o.y, 0f));
                        aimLine.SetPosition(1, new Vector3(o.x + aimDir.x * 7f, o.y + aimDir.y * 7f, 0f));
                    }
                    if (aiming && (up || !held)) Launch(aimDir);
                    break;

                case State.Opening:
                    if (openPhase != 0) break;
                    goto case State.Play;

                case State.Play:
                    if (StoreShots) { AutoPaddle(); break; }
                    // Parmak ekranın her yerinde; raket parmakla aynı miktarda kayar.
                    if (down) { dragging = true; lastPointerX = w.x; }
                    if (dragging && held)
                    {
                        paddleX = Mathf.Clamp(paddleX + (w.x - lastPointerX), paddleHalf, W - paddleHalf);
                        lastPointerX = w.x;
                    }
                    if (up || !held) dragging = false;
                    break;
            }
        }

        void RenderBalls()
        {
            var h1 = new BallMeshJob { Pos = pos, Verts = ballVerts, Count = ballCount, Half = BallRadius * 1.25f }
                .Schedule(MaxBalls, 128);
            var h2 = new TrailMeshJob
            {
                Pos = pos, Vel = vel, Verts = trailVerts, Count = state == State.Aim ? 0 : ballCount,
                HalfWidth = BallRadius * 0.9f, MaxLength = 0.38f, LengthPerSpeed = 0.035f
            }.Schedule(MaxBalls, 128);
            JobHandle.CombineDependencies(h1, h2).Complete();
            trailMesh.SetVertices(trailVerts, 0, trailVerts.Length,
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
            ballMesh.SetVertices(ballVerts, 0, ballVerts.Length,
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
        }

        Mesh BuildQuadMesh(string name, NativeArray<float3> verts, Color32 color)
        {
            var m = new Mesh { name = name };
            m.MarkDynamic();
            int vc = MaxBalls * 4;
            m.SetVertices(verts);
            var uv = new Vector2[vc];
            var col = new Color32[vc];
            var idx = new int[MaxBalls * 6];
            for (int i = 0; i < MaxBalls; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = new Vector2(0f, 0f); uv[v + 1] = new Vector2(0f, 1f);
                uv[v + 2] = new Vector2(1f, 1f); uv[v + 3] = new Vector2(1f, 0f);
                for (int k = 0; k < 4; k++) col[v + k] = color;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            m.uv = uv;
            m.colors32 = col;
            m.SetIndices(idx, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(new Vector3(W * 0.5f, 50f, 0f), new Vector3(200f, 200f, 10f));
            return m;
        }

        void MakeMeshObject(string name, Mesh mesh, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(field, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        void BuildPaddle()
        {
            var go = new GameObject("Raket");
            go.transform.SetParent(field, false);
            paddle = go.transform;
            var sr = go.AddComponent<SpriteRenderer>();
            paddleSr = sr;
            var tex = ProcTex.RoundRect(128, 32, 15f);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 128, 32), new Vector2(0.5f, 0.5f), 128f, 0,
                SpriteMeshType.FullRect, new Vector4(16, 0, 16, 0));
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.sharedMaterial = new Material(unlitMaterial);
            sr.color = new Color32(234, 241, 255, 255);
            sr.sortingOrder = 5;
            paddleHalf = W * 0.15f;
            sr.size = new Vector2(paddleHalf * 2f, PaddleH);
            paddleX = W * 0.5f;
        }

        void BuildAimLine()
        {
            var go = new GameObject("NisanCizgisi");
            go.transform.SetParent(field, false);
            aimLine = go.AddComponent<LineRenderer>();
            aimLine.sharedMaterial = new Material(unlitMaterial);
            aimLine.positionCount = 2;
            aimLine.useWorldSpace = true;
            aimLine.startWidth = 0.06f;
            aimLine.endWidth = 0.02f;
            aimLine.startColor = new Color(1f, 1f, 1f, 0.9f);
            aimLine.endColor = new Color(1f, 1f, 1f, 0f);
            aimLine.sortingOrder = 8;
            aimLine.enabled = false;
        }

        // Kalkan çizgisi: raketin altında, düşen topları geri yollar (hazırlık gücü).
        void BuildShield()
        {
            var go = new GameObject("Kalkan");
            go.transform.SetParent(field, false);
            shieldY = paddleY - PaddleH * 0.5f - 0.3f;
            go.transform.position = new Vector3(W * 0.5f, shieldY, 0f);
            go.transform.localScale = new Vector3(W, 0.07f, 1f);
            shieldSr = go.AddComponent<SpriteRenderer>();
            shieldSr.sprite = Sprite.Create(ProcTex.Square(4), new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
            shieldSr.sharedMaterial = new Material(unlitMaterial);
            shieldSr.color = new Color32(76, 195, 255, 230);
            shieldSr.sortingOrder = 4;
            shieldSr.enabled = false;
        }

        // Parmak şeridi: raketin altındaki alan. Raketin altındaki tutamak parmağın nereye konacağını gösterir;
        // kontrol göreli olduğu için ekranın her yeri çalışır ama burada parmak oyunu kapatmaz.
        void BuildTouchZone()
        {
            float top = paddleY - PaddleH * 0.5f - 0.45f;
            var band = new GameObject("ParmakSeridi");
            band.transform.SetParent(field, false);
            band.transform.position = new Vector3(W * 0.5f, top * 0.5f - 0.5f, 0f);
            band.transform.localScale = new Vector3(W + 6f, top + 1f, 1f);
            var bsr = band.AddComponent<SpriteRenderer>();
            bsr.sprite = Sprite.Create(ProcTex.Square(4), new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
            bsr.sharedMaterial = new Material(unlitMaterial);
            bsr.color = new Color(1f, 1f, 1f, 0.035f);
            bsr.sortingOrder = -5;

            var line = new GameObject("SeritCizgisi");
            line.transform.SetParent(field, false);
            line.transform.position = new Vector3(W * 0.5f, top, 0f);
            line.transform.localScale = new Vector3(W + 6f, 0.03f, 1f);
            var lsr = line.AddComponent<SpriteRenderer>();
            lsr.sprite = bsr.sprite;
            lsr.sharedMaterial = bsr.sharedMaterial;
            lsr.color = new Color(1f, 1f, 1f, 0.08f);
            lsr.sortingOrder = -4;

            var g = new GameObject("Tutamak");
            g.transform.SetParent(field, false);
            grip = g.transform;
            grip.position = new Vector3(paddleX, top * 0.5f, 0f);
            var gsr = g.AddComponent<SpriteRenderer>();
            var tex = ProcTex.RoundRect(128, 32, 15f);
            gsr.sprite = Sprite.Create(tex, new Rect(0, 0, 128, 32), new Vector2(0.5f, 0.5f), 128f, 0,
                SpriteMeshType.FullRect, new Vector4(16, 0, 16, 0));
            gsr.drawMode = SpriteDrawMode.Sliced;
            gsr.size = new Vector2(1.1f, 0.16f);
            gsr.sharedMaterial = new Material(unlitMaterial);
            gsr.color = new Color(1f, 1f, 1f, 0.22f);
            gsr.sortingOrder = -3;
        }

        public bool LastWon { get; private set; }

#if UNITY_EDITOR
        // ---------- tanıtım videosu (yalnız editör, VideoDirector kullanır) ----------
        public bool VideoLevelEnded => state == State.End;
        public bool VideoOpening => state == State.Opening;
        public int VideoBalls => ballCount;
        public int VideoGoldLeft => grid != null ? grid.GoldLeft : 0;
        public void VideoPlay(int worldN, int index)
        {
            SelectWorld(worldN);
            ui.ShowHud();
            PlayLevel(index, false, false, false);
        }
        public void VideoMenu()
        {
            if (state != State.Menu) QuitLevel();
            ui.CloseModal();
            ui.ShowMenu();
        }
        public void VideoMap(int worldN)
        {
            if (state != State.Menu) QuitLevel();
            ui.CloseModal();
            ui.ShowMap(worldN);
        }
#endif

        // ---------- arayüzün kullandığı işlemler ----------
        public int WorldNumber => world != null ? world.worldNumber : 1;
        public int LevelCount => world != null && world.levels != null ? world.levels.Length : 0;
        public bool IsPaused => paused;
        int GlobalIndex(int index) => (WorldNumber - 1) * 30 + index;
        public string LevelLabel(int index) => WorldNumber + "-" + (index + 1);
        public bool IsBoss(int index) => index >= 0 && index < LevelCount && world.levels[index].boss;
        public int TwoStarTarget(int index) => index >= 0 && index < LevelCount ? world.levels[index].twoStarBalls : 100;

        void PrepareWorlds()
        {
            var list = new System.Collections.Generic.List<WorldConfig>();
            if (worlds != null) foreach (var w in worlds) if (w != null && w.levels != null && w.levels.Length > 0) list.Add(w);
            if (list.Count == 0 && world != null) list.Add(world);
            list.Sort((a, b) => a.worldNumber.CompareTo(b.worldNumber));
            worlds = list.ToArray();
            if (worlds.Length > 0) world = worlds[0];
        }

        WorldConfig FindWorld(int n)
        {
            foreach (var w in worlds) if (w.worldNumber == n) return w;
            return null;
        }

        // Editörde ve geliştirme sürümünde Ayarlar'da "bütün bölümler açık" anahtarı görünür.
        // Geliştirme sürümü: test düğmeleri ve hız göstergesi. Mağaza görüntüsü alırken editörde gizlenir.
        // Editörde mağaza görüntüsü modu: test düğmeleri gizli, raket topları kendisi karşılar.
        static bool StoreShots => Application.isEditor && PlayerPrefs.GetInt("bh_storeShots", 0) == 1;

        // Mağaza/video modunda raketi simülatörün "iyi" botu sürer (Tools/sim/kksim.c → botTarget, aimAngle):
        // inen topların raket hizasına ne zaman, nerede geleceğini öngörür, en kalabalık yere gider; küçük bir
        // nişan hatası topların hep aynı açıyla dönmesini önler. Atışta en derine boş giden sütuna nişan alır.
        float botDecideT, botTargetX, botAim = 0.22f;
        float[] botBins;

        void AutoPaddle()
        {
            botDecideT -= Time.deltaTime;
            if (botDecideT <= 0f) { botDecideT = 0.09f; botTargetX = BotTarget(); }
            paddleX = Mathf.Clamp(Mathf.MoveTowards(paddleX, botTargetX, 22f * Time.deltaTime), paddleHalf, W - paddleHalf);
        }

        float BotGauss()
        {
            float u1 = Mathf.Max(1e-6f, rng.NextFloat()), u2 = rng.NextFloat();
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        }

        static float BotReflectX(float x)
        {
            float lo = BallRadius, span = W - 2f * BallRadius, period = 2f * span;
            float u = (x - lo) % period;
            if (u < 0f) u += period;
            if (u > span) u = period - u;
            return lo + u;
        }

        float BotTarget()
        {
            const int NB = 80;
            if (botBins == null) botBins = new float[NB];
            System.Array.Clear(botBins, 0, NB);
            float padTop = paddleY + PaddleH * 0.5f, total = 0f, lowY = float.MaxValue, lowX = paddleX;
            for (int i = 0; i < ballCount; i++)
            {
                if (lost[i] != 0 || vel[i].y >= 0f || pos[i].y < padTop) continue;
                float t = (pos[i].y - padTop) / -vel[i].y;
                if (pos[i].y < lowY) { lowY = pos[i].y; lowX = pos[i].x; }
                if (t > 1.3f) continue;
                float xp = BotReflectX(pos[i].x + vel[i].x * t);
                float wgt = 1f / (t + 0.25f);
                botBins[Mathf.Clamp((int)(xp / (W / NB)), 0, NB - 1)] += wgt;
                total += wgt;
            }
            if (total <= 0f) return lowY < float.MaxValue ? lowX : paddleX;
            int k = (int)(paddleHalf / (W / NB));
            float best = float.MinValue; int bj = 0;
            for (int j = 0; j < NB; j++)
            {
                float sc = 0f;
                for (int q = j - k; q <= j + k; q++)
                    if (q >= 0 && q < NB) sc += botBins[q] * (1f - 0.7f * Mathf.Abs(q - j) / (k + 1f));
                sc -= total * 0.004f * Mathf.Abs((j + 0.5f) * W / NB - paddleX);
                if (sc > best) { best = sc; bj = j; }
            }
            return (bj + 0.5f) * W / NB + BotGauss() * 0.10f;
        }

        float BotAimAngle()
        {
            if (grid == null || ballCount == 0) return 0.22f;
            const int C = BrickGrid.Cols, R = BrickGrid.Rows;
            var depth = new int[C];
            int bestD = 0;
            for (int c = 0; c < C; c++)
            {
                int r = R - 1, d = 0;
                while (r >= 0 && grid.Cells[r * C + c] == BrickGrid.Empty) { r--; d++; }
                depth[c] = d; if (d > bestD) bestD = d;
            }
            var cand = new System.Collections.Generic.List<int>();
            for (int c = 0; c < C; c++) if (depth[c] >= bestD - 2) cand.Add(c);
            int pick = cand[rng.NextInt(cand.Count)];
            float2 o = pos[0];
            float tx = (pick + 0.5f) * BrickGrid.CellSize, ty = gridTop - (R - depth[pick] + 0.5f) * BrickGrid.CellSize;
            float a = Mathf.Atan2(tx - o.x, Mathf.Max(0.3f, ty - o.y)) + BotGauss() * 0.04f;
            return Mathf.Clamp(a, -1.2f, 1.2f);
        }

        public static bool DevBuild => Debug.isDebugBuild && !(Application.isEditor && PlayerPrefs.GetInt("bh_storeShots", 0) == 1);
        static bool TestUnlock => (DevBuild || StoreShots) && SaveSystem.Data != null && SaveSystem.Data.testUnlockAll;

        public bool HasWorld(int n) => FindWorld(n) != null;
        public bool IsWorldUnlocked(int n) => n <= 1 || TestUnlock || SaveSystem.TotalStars(n - 1) >= 45;

        public void SelectWorld(int n)
        {
            var w = FindWorld(n);
            if (w == null || w == world) return;
            world = w;
            levelIndex = 0;
            lossStreak = 0;
        }

        // Dünyası açıksa ilk bölüm, değilse bir önceki bölümü yıldız almışsa açıktır.
        public bool IsLevelOpen(int worldN, int index)
        {
            if (!IsWorldUnlocked(worldN)) return false;
            if (index <= 0 || TestUnlock) return true;
            int g = (worldN - 1) * 30 + index;
            return g - 1 < SaveSystem.Data.stars.Length && SaveSystem.Data.stars[g - 1] > 0;
        }

        // Ana menüdeki OYNA: açık ve henüz bitirilmemiş en ileri bölüm; hepsi bitmişse açık son bölüm.
        public void ContinueTarget(out int worldN, out int index)
        {
            worldN = worlds.Length > 0 ? worlds[0].worldNumber : 1;
            index = 0;
            int lastW = worldN, lastI = 0;
            bool found = false;
            foreach (var w in worlds)
            {
                if (!IsWorldUnlocked(w.worldNumber)) break;
                for (int i = 0; i < w.levels.Length; i++)
                {
                    if (!IsLevelOpen(w.worldNumber, i)) break;
                    lastW = w.worldNumber; lastI = i;
                    if (SaveSystem.Data.stars[(w.worldNumber - 1) * 30 + i] == 0)
                    {
                        worldN = w.worldNumber; index = i; found = true;
                    }
                }
            }
            if (!found) { worldN = lastW; index = lastI; }
        }

        public string ContinueLabel()
        {
            ContinueTarget(out int w, out int i);
            return w + "-" + (i + 1);
        }

        public int NextLevelIndex
        {
            get
            {
                ContinueTarget(out int w, out int i);
                SelectWorld(w);
                return i;
            }
        }

        public void PlayLevel(int index, bool plus5, bool shield, bool wide, bool daily = false)
        {
            field.gameObject.SetActive(true);
            StartLevel(index, false, plus5, shield, wide, daily);
        }

        public void Restart()
        {
            StartLevel(levelIndex, false, daily: dailyVault);
        }

        public void NextLevel()
        {
            int next = levelIndex + 1;
            if (next >= LevelCount)
            {
                int nw = WorldNumber + 1;
                if (HasWorld(nw) && IsWorldUnlocked(nw))
                {
                    SelectWorld(nw);
                    StartLevel(0, true);
                    ui.ShowPreLevel(0);
                    return;
                }
                QuitLevel();
                ui.ShowMap(WorldNumber);
                ui.Toast(HasWorld(nw) ? Loc.F("needStars", 45) : Loc.T("worldDone"));
                return;
            }
            StartLevel(next, false);   // yeni bölüm, hazırlık penceresinin arkasında görünür
            ui.ShowPreLevel(next);
        }

        public void Pause()
        {
            if (paused || state == State.Menu) return;
            paused = true;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            aiming = dragging = false;
            aimLine.enabled = false;
        }

        public void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = savedTimeScale;
            BlockInput();
        }

        void BlockInput()
        {
            inputBlockUntil = Time.unscaledTime + 0.2f;
            aiming = dragging = false;
            if (aimLine != null) aimLine.enabled = false;
        }

        public void QuitLevel()
        {
            if (!statsFlushed && brokenCount > 0) FlushStats(false, 0, 0);
            statsFlushed = true;
            paused = false;
            Time.timeScale = 1f;
            state = State.Menu;
            caps.Clear();
            shards.Clear();
            coins.Clear();
            plusOnes.Clear();
            shieldLeft = 0f;
            ui?.SetGoldOverride(null);
            SaveSystem.Save();
        }

        public void OnScreenChanged(bool inGame)
        {
            if (!inGame && state != State.Menu) QuitLevel();
            field.gameObject.SetActive(inGame);
        }

        public void ApplySettings() => sfx.RefreshMusic();

        // Uygulama arka plana giderse oyun duraklar ve kayıt yazılır.
        void OnApplicationPause(bool pausing)
        {
            if (!pausing) return;
            if (ui != null && !ui.Blocking && !paused && (state == State.Aim || state == State.Play || state == State.Opening))
            {
                Pause();
                ui.OpenPause();
            }
            SaveSystem.Save();
        }

        void OnApplicationQuit() => SaveSystem.Save();

        void BuildFrame()
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            var mat = new Material(unlitMaterial);
            Bar("Tavan", new Vector2(W * 0.5f, gridTop + 0.03f), new Vector2(W, 0.06f), new Color32(38, 48, 90, 255));
            float extra = cam.orthographicSize * cam.aspect - W * 0.5f;
            if (extra > 0.01f)
            {
                var edge = new Color32(6, 10, 28, 255);
                Bar("SolKenar", new Vector2(-extra * 0.5f, screenTop * 0.5f), new Vector2(extra, screenTop), edge);
                Bar("SagKenar", new Vector2(W + extra * 0.5f, screenTop * 0.5f), new Vector2(extra, screenTop), edge);
            }

            void Bar(string n, Vector2 center, Vector2 size, Color32 color)
            {
                var go = new GameObject(n);
                go.transform.SetParent(field, false);
                go.transform.position = center;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sharedMaterial = mat;
                sr.color = color;
                sr.sortingOrder = 2;
            }
        }
    }
}
