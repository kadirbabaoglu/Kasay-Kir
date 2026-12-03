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
    // hazırlık güçleri, duraklatma ve kayıt. Ekranları GameUi kurar.
    // Toplar genel fizik motorunu kullanmaz; konum/hız dizileri Burst + Jobs ile ilerler.
    public class GameController : MonoBehaviour
    {
        [Tooltip("URP 2D Sprite-Unlit-Default shader'lı malzeme. Sahne kurucu atar.")]
        public Material unlitMaterial;
        [Tooltip("Oynanacak dünya. Boşsa koddaki deneme kasası açılır.")]
        public WorldConfig world;

        public const int MaxBalls = 1500;
        const float W = BrickGrid.Width;
        const float BallRadius = 0.06f;
        const float MaxBounce = 60f * Mathf.Deg2Rad;
        const float PaddleH = 0.22f;
        const float ShieldSeconds = 8f;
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
        int ballCount, lostCount, brokenCount, bonusGold;
        float speedMul = 1f, sinceBreak;
        float levelSpeed = 10f;
        int levelIndex, lossStreak, startBalls = 1, twoStarTarget;
        Unity.Mathematics.Random rng;

        Mesh ballMesh;
        Transform paddle;
        SpriteRenderer paddleSr;
        LineRenderer aimLine;
        GameUi ui;
        Transform field;
        bool paused, shieldPending;
        float savedTimeScale = 1f, shieldLeft, shieldY;
        SpriteRenderer shieldSr;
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

            var brickMesh = new Mesh { name = "Tuglalar" };
            brickMesh.MarkDynamic();
            grid = new BrickGrid(brickMesh);
            MakeMeshObject("Tuglalar", brickMesh, new Material(unlitMaterial) { mainTexture = ProcTex.BrickAtlas() }, 0);

            trailMesh = BuildQuadMesh("Izler", trailVerts, new Color32(190, 210, 255, 110));
            MakeMeshObject("Izler", trailMesh, new Material(unlitMaterial) { mainTexture = ProcTex.Trail() }, 9);
            ballMesh = BuildQuadMesh("Toplar", ballVerts, new Color32(255, 255, 255, 255));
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
            ui = new GameUi(this);
        }

        void OnDestroy()
        {
            if (pos.IsCreated) pos.Dispose();
            if (vel.IsCreated) vel.Dispose();
            if (lost.IsCreated) lost.Dispose();
            if (ballVerts.IsCreated) ballVerts.Dispose();
            if (trailVerts.IsCreated) trailVerts.Dispose();
            Time.timeScale = 1f;
            SaveSystem.Save();
            if (hits.IsCreated) hits.Dispose();
            grid?.Dispose();
        }

        void SetupCamera()
        {
            // Ekran genişliği 10 birim; ızgara 15 birim yüksek. Kısa ekranlarda yanlarda boşluk kalır.
            hudFrac = Mathf.Clamp(GameUi.HudFraction(), 0.145f, 0.22f);
            float minTop = (BrickGrid.Rows * BrickGrid.CellSize + 2.2f) / (1f - hudFrac - 0.075f);
            screenTop = Mathf.Max(W / cam.aspect, minTop);
            cam.orthographic = true;
            cam.orthographicSize = screenTop * 0.5f;
            camBase = new Vector3(W * 0.5f, screenTop * 0.5f, -10f);
            cam.transform.position = camBase;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(11, 18, 48, 255);
            gridTop = screenTop * (1f - hudFrac);
            paddleY = screenTop * 0.075f;
        }

        void StartLevel(int index, bool resetStreak, bool plus5 = false, bool shield = false, bool wide = false)
        {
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
                int unknown = lv.map != null ? grid.LoadFromTexture(lv.map, gridTop) : 0;
                if (lv.map == null) grid.LoadTestVault(gridTop);
                if (unknown > 0) Debug.LogWarning($"[KasayiKir] {lv.map.name}: {unknown} piksel tanınmayan renkte, normal tuğla sayıldı.");
                levelSpeed = lv.ballSpeed > 0f ? lv.ballSpeed : world.defaultBallSpeed;
                startBalls = Mathf.Clamp(lv.startBalls, 1, 20);
                twoStarTarget = lv.twoStarBalls;
                label = Loc.F("levelN", LevelLabel(index));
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
            if (gift || wide) paddlePct *= 1.5f;
            paddleHalf = W * paddlePct * 0.005f;
            paddleSr.size = new Vector2(paddleHalf * 2f, PaddleH);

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
            shieldSr.enabled = shield;
            ballCount = startBalls;
            for (int i = 0; i < ballCount; i++) { vel[i] = float2.zero; lost[i] = 0; }
            lostCount = brokenCount = bonusGold = 0;
            speedMul = 1f;
            sinceBreak = 0f;
            paddleX = W * 0.5f;
            aiming = dragging = false;
            aimLine.enabled = false;
            state = State.Aim;
            ui?.SetLevel(label);
            ui?.ShowHint(gift ? Loc.T("hintGift") + "\n" + Loc.T("hint") : Loc.T("hint"));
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
            sinceBreak += dt;
            if (sinceBreak > 10f) speedMul = Mathf.Min(1.6f, speedMul + dt * 0.06f);
            float speed = levelSpeed * speedMul;
            int sub = math.clamp((int)math.ceil(speed * dt / (BrickGrid.CellSize * 0.45f)), 2, 4);

            sw.Restart();
            new BallStepJob
            {
                Pos = pos, Vel = vel, Lost = lost, Cells = grid.Cells, Hits = hits.AsParallelWriter(),
                Dt = dt, Speed = speed, Radius = BallRadius, Cell = BrickGrid.CellSize, GridTop = gridTop,
                Width = W, CeilingY = gridTop, PaddleX = paddleX, PaddleTop = paddleY + PaddleH * 0.5f,
                PaddleHalf = paddleHalf, LoseY = -0.2f, MaxBounce = MaxBounce,
                ShieldY = shieldLeft > 0f ? shieldY : -100f,
                Cols = BrickGrid.Cols, Rows = BrickGrid.Rows, Substeps = sub
            }.Schedule(ballCount, 32).Complete();

            // Ekrandan çıkan toplar gider.
            for (int i = 0; i < ballCount;)
            {
                if (lost[i] != 0)
                {
                    ballCount--;
                    pos[i] = pos[ballCount];
                    vel[i] = vel[ballCount];
                    lost[i] = lost[ballCount];
                    lost[ballCount] = 0;
                    lostCount++;
                }
                else i++;
            }

            // Kırılan her 3. tuğla yeni bir top doğurur.
            int shardBricks = 0;
            while (hits.TryDequeue(out int c))
            {
                byte kind = grid.Break(c);
                if (kind == BrickGrid.Empty) continue;
                brokenCount++;
                Vector2 cellPos = CellCenter(c);
                if (kind == BrickGrid.Gold) lastGoldPos = cellPos;
                if (shardBricks++ < MaxShardBricksPerFrame) BreakShards(cellPos, kind);
                sfx.Hit();
                if (brokenCount % 10 == 0) Haptics.Light();
                sinceBreak = 0f;
                speedMul = 1f;
                if (brokenCount % EveryNthSpawns == 0) SpawnFromCell(c);
                if (rng.NextFloat() < CapsuleChance)
                    caps.Spawn(cellPos, rng.NextFloat() < Times3Share ? CapsuleSystem.Kind.Times3 : CapsuleSystem.Kind.Plus3);
            }
            caps.Tick(dt, paddleX, paddleY + PaddleH * 0.5f, paddleHalf, OnCapsule);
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
            Color32 c = kind == BrickGrid.Gold ? new Color32(255, 176, 0, 255) : new Color32(255, 223, 94, 255);
            int n = 4 + (int)(rng.NextUInt() % 3u);
            for (int k = 0; k < n; k++)
            {
                var v = new Vector2(rng.NextFloat(-2.2f, 2.2f), rng.NextFloat(0.4f, 3.2f));
                shards.Burst(at + new Vector2(rng.NextFloat(-0.08f, 0.08f), rng.NextFloat(-0.08f, 0.08f)), v,
                    rng.NextFloat(0.05f, 0.085f), rng.NextFloat(0.3f, 0.55f), c);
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
            ui.SetGoldOverride(null);
            sfx.Win();
            int gold = convertedBalls + bonusGold + openStars * 10;
            var d = SaveSystem.Data;
            int g = GlobalIndex(levelIndex);
            d.gold += gold;
            d.stars[g] = Mathf.Max(d.stars[g], openStars);
            d.unlockedLevel = Mathf.Max(d.unlockedLevel, g + 1);
            SaveSystem.Save();
            ui.ShowWin(new WinInfo
            {
                stars = openStars, ballsAtOpen = ballsAtOpen, target = twoStarTarget, bricksLeft = grid.BricksLeft,
                converted = convertedBalls, gold = gold, s2 = openS2, s3 = openS3
            });
        }

        // +3: raketten 3 top çıkar. x3: ekrandaki her top üçe bölünür (sınırın üstü altın sayılır).
        void OnCapsule(CapsuleSystem.Kind kind, Vector2 at)
        {
            sfx.Capsule();
            Haptics.Light();
            float speed = levelSpeed * speedMul;
            if (kind == CapsuleSystem.Kind.Plus3)
            {
                for (int k = -1; k <= 1; k++)
                    AddBall(new float2(paddleX + k * 0.15f, paddleY + PaddleH * 0.5f + BallRadius + 0.01f), k * 0.35f, speed);
                return;
            }
            int n = ballCount;
            for (int i = 0; i < n; i++)
            {
                float2 v = math.normalizesafe(vel[i], new float2(0f, 1f));
                float baseA = math.atan2(v.x, v.y);
                AddBall(pos[i], baseA + 0.35f, speed);
                AddBall(pos[i], baseA - 0.35f, speed);
            }
        }

        void AddBall(float2 p, float angleFromUp, float speed)
        {
            if (ballCount >= MaxBalls) { bonusGold++; return; }
            int i = ballCount++;
            pos[i] = p;
            vel[i] = new float2(math.sin(angleFromUp), math.cos(angleFromUp)) * speed;
            lost[i] = 0;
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
            if (Time.time - lastPlusOne > 0.08f)
            {
                lastPlusOne = Time.time;
                plusOnes.Spawn(new Vector2(pos[i].x, pos[i].y + 0.15f));
            }
        }

        public void StressTest()
        {
            if (state != State.Aim && state != State.Play) return;
            if (state == State.Aim) Launch(new float2(0f, 1f));
            float speed = levelSpeed * speedMul;
            for (int k = 0; k < 1000 && ballCount < MaxBalls; k++)
            {
                int i = ballCount++;
                pos[i] = new float2(rng.NextFloat(0.3f, W - 0.3f), rng.NextFloat(paddleY + 0.6f, gridTop - 12f));
                float a = rng.NextFloat(-1f, 1f);
                vel[i] = new float2(math.sin(a), math.cos(a)) * speed;
                lost[i] = 0;
            }
        }

        void Launch(float2 dir)
        {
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
            if (shieldPending) { shieldLeft = ShieldSeconds; shieldPending = false; }
            sinceBreak = 0f;
            state = State.Play;
            sfx.Launch();
        }

        void EndGame(bool win)
        {
            state = State.End;
            dragging = false;
            caps.Clear();
            shieldLeft = 0f;
            shieldSr.enabled = false;
            lossStreak++;
            sfx.Lose();
            Haptics.Medium();
            int pct = grid.GoldTotal == 0 ? 0 : Mathf.RoundToInt(100f * (grid.GoldTotal - grid.GoldLeft) / grid.GoldTotal);
            ui.ShowLose(pct, lossStreak >= GiftAfterLosses);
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
            if (down && ui.IsOverHudButton(sp)) ignorePress = true;
            if (ignorePress)
            {
                if (!held || up) ignorePress = false;
                return;
            }

            switch (state)
            {
                case State.Aim:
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

        // ---------- arayüzün kullandığı işlemler ----------
        public int WorldNumber => world != null ? world.worldNumber : 1;
        public int LevelCount => world != null && world.levels != null ? world.levels.Length : 0;
        public bool IsPaused => paused;
        int GlobalIndex(int index) => (WorldNumber - 1) * 30 + index;
        public string LevelLabel(int index) => WorldNumber + "-" + (index + 1);
        public bool IsBoss(int index) => index >= 0 && index < LevelCount && world.levels[index].boss;
        public int TwoStarTarget(int index) => index >= 0 && index < LevelCount ? world.levels[index].twoStarBalls : 100;

        // Ana menüdeki OYNA: açılmış son bölüm.
        public int NextLevelIndex =>
            LevelCount == 0 ? 0 : Mathf.Clamp(SaveSystem.Data.unlockedLevel - (WorldNumber - 1) * 30, 0, LevelCount - 1);

        public void PlayLevel(int index, bool plus5, bool shield, bool wide)
        {
            field.gameObject.SetActive(true);
            StartLevel(index, false, plus5, shield, wide);
        }

        public void Restart() => StartLevel(levelIndex, false);

        public void NextLevel()
        {
            int next = levelIndex + 1;
            if (next >= LevelCount)
            {
                QuitLevel();
                ui.ShowMap(WorldNumber);
                ui.Toast(Loc.T("worldDone"));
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
        }

        public void QuitLevel()
        {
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
