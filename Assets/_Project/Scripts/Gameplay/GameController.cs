using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace KasayiKir
{
    // Oyun çekirdeği: raket, nişan, toplar, tuğla ızgarası, +1 top kuralı, kayıp, sayaçlar,
    // PNG'den bölüm, kazanma/kaybetme, yıldızlar ve uyarlanan zorluk.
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
        const float HudFrac = 0.145f;
        const int GiftAfterLosses = 3;
        const float CapsuleChance = 0.006f;   // kırılan tuğla başına kapsül olasılığı
        const float Times3Share = 0.25f;      // kapsüllerin ne kadarı x3
        const int EveryNthSpawns = 3;

        enum State { Aim, Play, End }

        State state;
        Camera cam;
        float screenTop, gridTop, paddleY, paddleX, paddleHalf;

        BrickGrid grid;
        NativeArray<float2> pos, vel;
        NativeArray<byte> lost;
        NativeArray<float3> ballVerts;
        NativeQueue<int> hits;
        int ballCount, lostCount, brokenCount, bonusGold;
        float speedMul = 1f, sinceBreak, endedAt;
        float levelSpeed = 10f;
        int levelIndex, lossStreak, startBalls = 1, twoStarTarget;
        bool won;
        int[] bestStars = new int[0];
        Unity.Mathematics.Random rng;

        Mesh ballMesh;
        Transform paddle;
        SpriteRenderer paddleSr;
        LineRenderer aimLine;
        Hud hud;
        CapsuleSystem caps;

        bool aiming, dragging, ignorePress;
        float lastPointerX;
        float2 aimDir = new float2(0f, 1f);
        double simMs;
        readonly System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            if (unlitMaterial == null)
                unlitMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));

            cam = Camera.main;
            SetupCamera();
            rng = new Unity.Mathematics.Random(20261203u);

            pos = new NativeArray<float2>(MaxBalls, Allocator.Persistent);
            vel = new NativeArray<float2>(MaxBalls, Allocator.Persistent);
            lost = new NativeArray<byte>(MaxBalls, Allocator.Persistent);
            ballVerts = new NativeArray<float3>(MaxBalls * 4, Allocator.Persistent);
            hits = new NativeQueue<int>(Allocator.Persistent);

            var brickMesh = new Mesh { name = "Tuglalar" };
            brickMesh.MarkDynamic();
            grid = new BrickGrid(brickMesh);
            MakeMeshObject("Tuglalar", brickMesh, new Material(unlitMaterial) { mainTexture = ProcTex.BrickAtlas() }, 0);

            ballMesh = BuildBallMesh();
            MakeMeshObject("Toplar", ballMesh, new Material(unlitMaterial) { mainTexture = ProcTex.Circle(32) }, 10);

            BuildPaddle();
            caps = new CapsuleSystem(transform, new Material(unlitMaterial));
            BuildAimLine();
            BuildFrame();
            hud = new Hud(StressTest, () => StartLevel(levelIndex - 1, true), () => StartLevel(levelIndex + 1, true));
            if (world != null) bestStars = new int[world.levels.Length];
            StartLevel(0, true);
        }

        void OnDestroy()
        {
            if (pos.IsCreated) pos.Dispose();
            if (vel.IsCreated) vel.Dispose();
            if (lost.IsCreated) lost.Dispose();
            if (ballVerts.IsCreated) ballVerts.Dispose();
            if (hits.IsCreated) hits.Dispose();
            grid?.Dispose();
        }

        void SetupCamera()
        {
            // Ekran genişliği 10 birim; ızgara 15 birim yüksek. Kısa ekranlarda yanlarda boşluk kalır.
            float minTop = (BrickGrid.Rows * BrickGrid.CellSize + 2.2f) / (1f - HudFrac - 0.075f);
            screenTop = Mathf.Max(W / cam.aspect, minTop);
            cam.orthographic = true;
            cam.orthographicSize = screenTop * 0.5f;
            cam.transform.position = new Vector3(W * 0.5f, screenTop * 0.5f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(11, 18, 48, 255);
            gridTop = screenTop * (1f - HudFrac);
            paddleY = screenTop * 0.075f;
        }

        int LevelCount => world != null && world.levels != null ? world.levels.Length : 0;

        void StartLevel(int index, bool resetStreak)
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
                label = world.worldNumber + "-" + (index + 1) + (lv.boss ? " P" : "");
            }
            else
            {
                grid.LoadTestVault(gridTop);
                levelSpeed = 10f;
                startBalls = 1;
                twoStarTarget = 100;
                label = "Deneme";
            }

            if (gift) { startBalls += 3; paddlePct *= 1.5f; }
            paddleHalf = W * paddlePct * 0.005f;
            paddleSr.size = new Vector2(paddleHalf * 2f, PaddleH);

            caps.Clear();
            ballCount = startBalls;
            for (int i = 0; i < ballCount; i++) { vel[i] = float2.zero; lost[i] = 0; }
            lostCount = brokenCount = bonusGold = 0;
            speedMul = 1f;
            sinceBreak = 0f;
            paddleX = W * 0.5f;
            aiming = dragging = false;
            aimLine.enabled = false;
            won = false;
            state = State.Aim;
            hud.SetLevel(label);
            hud.ShowMessage(null);
            hud.ShowHint(gift ? "Hediye: +3 top ve geniş raket!\nBasılı tut, nişan al, bırak" : "Basılı tut, nişan al, bırak");
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            HandleInput();
            if (state == State.Aim)
            {
                for (int k = 0; k < ballCount; k++)
                    pos[k] = new float2(paddleX + (k - (ballCount - 1) * 0.5f) * 0.15f, paddleY + PaddleH * 0.5f + BallRadius + 0.01f);
            }
            else if (state == State.Play)
                Simulate(dt);

            RenderBalls();
            grid.Upload();
            paddle.position = new Vector3(paddleX, paddleY, 0f);
            hud.Tick(Time.unscaledDeltaTime, ballCount, lostCount, grid.BricksLeft, grid.GoldLeft, grid.GoldTotal, simMs);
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
            while (hits.TryDequeue(out int c))
            {
                if (grid.Break(c) == BrickGrid.Empty) continue;
                brokenCount++;
                sinceBreak = 0f;
                speedMul = 1f;
                if (brokenCount % EveryNthSpawns == 0) SpawnFromCell(c);
                if (rng.NextFloat() < CapsuleChance)
                {
                    int col = c % BrickGrid.Cols, row = c / BrickGrid.Cols;
                    var cp = new Vector2((col + 0.5f) * BrickGrid.CellSize, gridTop - (row + 0.5f) * BrickGrid.CellSize);
                    caps.Spawn(cp, rng.NextFloat() < Times3Share ? CapsuleSystem.Kind.Times3 : CapsuleSystem.Kind.Plus3);
                }
            }
            caps.Tick(dt, paddleX, paddleY + PaddleH * 0.5f, paddleHalf, OnCapsule);
            sw.Stop();
            simMs = sw.Elapsed.TotalMilliseconds;

            if (grid.GoldLeft == 0) EndGame(true);
            else if (ballCount == 0) EndGame(false);
        }

        // +3: raketten 3 top çıkar. x3: ekrandaki her top üçe bölünür (sınırın üstü altın sayılır).
        void OnCapsule(CapsuleSystem.Kind kind, Vector2 at)
        {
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
        }

        void StressTest()
        {
            if (state == State.End) return;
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
            hud.ShowHint(null);
            sinceBreak = 0f;
            state = State.Play;
        }

        void EndGame(bool win)
        {
            state = State.End;
            dragging = false;
            endedAt = Time.time;
            caps.Clear();
            won = win;
            if (win)
            {
                bool s2 = ballCount >= twoStarTarget;
                bool s3 = grid.BricksLeft == 0;
                int stars = 1 + (s2 ? 1 : 0) + (s3 ? 1 : 0);
                if (levelIndex < bestStars.Length) bestStars[levelIndex] = Mathf.Max(bestStars[levelIndex], stars);
                lossStreak = 0;
                int gold = ballCount + bonusGold + stars * 10;
                hud.ShowMessage("KASA AÇILDI!\n<color=#FFC83D>" + stars + " / 3 yıldız</color>\n+" + Hud.Num(gold) + " altın\n\n<size=32>" +
                    "1. yıldız: kasa açıldı\n" +
                    "2. yıldız: " + Hud.Num(ballCount) + " / " + Hud.Num(twoStarTarget) + " top" + (s2 ? "  (tamam)" : "") + "\n" +
                    "3. yıldız: " + (s3 ? "bütün tuğlalar kırıldı" : Hud.Num(grid.BricksLeft) + " tuğla kaldı") +
                    "\n\n" + Hud.Num(ballCount) + " top altına döndü, yıldız başına 10 altın</size>\n\n<size=36>Sonraki bölüm için dokun</size>");
            }
            else
            {
                lossStreak++;
                int pct = grid.GoldTotal == 0 ? 0 : Mathf.RoundToInt(100f * (grid.GoldTotal - grid.GoldLeft) / grid.GoldTotal);
                string gift = lossStreak >= GiftAfterLosses
                    ? "\n<size=34><color=#FFD66B>Sonraki denemede hediye: +3 top ve geniş raket</color></size>"
                    : "";
                hud.ShowMessage("Toplar bitti\nKasa %" + pct + " açıldı" + gift + "\n\n<size=36>Yeniden denemek için dokun</size>");
            }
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

            if (down && hud.IsOverButton(sp)) ignorePress = true;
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

                case State.End:
                    if (down && Time.time - endedAt > 0.6f) StartLevel(won ? levelIndex + 1 : levelIndex, false);
                    break;
            }
        }

        void RenderBalls()
        {
            new BallMeshJob { Pos = pos, Verts = ballVerts, Count = ballCount, Half = BallRadius * 1.25f }
                .Schedule(MaxBalls, 128).Complete();
            ballMesh.SetVertices(ballVerts, 0, ballVerts.Length,
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
        }

        Mesh BuildBallMesh()
        {
            var m = new Mesh { name = "Toplar" };
            m.MarkDynamic();
            int vc = MaxBalls * 4;
            m.SetVertices(ballVerts);
            var uv = new Vector2[vc];
            var col = new Color32[vc];
            var idx = new int[MaxBalls * 6];
            for (int i = 0; i < MaxBalls; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = new Vector2(0f, 0f); uv[v + 1] = new Vector2(0f, 1f);
                uv[v + 2] = new Vector2(1f, 1f); uv[v + 3] = new Vector2(1f, 0f);
                for (int k = 0; k < 4; k++) col[v + k] = new Color32(255, 255, 255, 255);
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
            go.transform.SetParent(transform, false);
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
            go.transform.SetParent(transform, false);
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
            go.transform.SetParent(transform, false);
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
                go.transform.SetParent(transform, false);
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
