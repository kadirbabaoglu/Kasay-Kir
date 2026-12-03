using UnityEngine;

namespace KasayiKir
{
    // Efekt sesleri (aynı anda en çok 20 ses) ve müzik. Müzik ve efekt ayrı ayrı kapatılabilir.
    public sealed class AudioFx
    {
        // Ayarlar kayıt dosyasından okunur (Ayarlar penceresi değiştirir).
        public static bool MusicOn => SaveSystem.Data == null || SaveSystem.Data.music;
        public static bool SfxOn => SaveSystem.Data == null || SaveSystem.Data.sfx;

        const int Voices = 20;
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly AudioSource music;
        readonly AudioClip tick, coin, vault, win, lose, capsule, launch, clink, boom, gem, door, split;
        int next, hitsThisFrame, clinksThisFrame;
        float lastGem = -10f, lastSplit = -10f;
        float combo = 1f, lastHit = -10f, lastCoin = -10f, coinPitch = 1f;
        string musicName;

        public AudioFx(Transform parent)
        {
            var go = new GameObject("Sesler");
            go.transform.SetParent(parent, false);
            for (int i = 0; i < Voices; i++)
            {
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                voices[i] = s;
            }
            music = go.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.35f;
            tick = Load("tick"); coin = Load("coin"); vault = Load("vault_open");
            win = Load("win"); lose = Load("lose"); capsule = Load("capsule"); launch = Load("launch");
            clink = Load("clink"); boom = Load("boom"); gem = Load("gem"); door = Load("door"); split = Load("split");
        }

        static AudioClip Load(string name) => Resources.Load<AudioClip>("Audio/" + name);

        public void FrameStart() { hitsThisFrame = 0; clinksThisFrame = 0; }

        // Arka arkaya gelen vuruşlarda perde yavaşça yükselir; karede en çok 2 tık çalınır.
        public void Hit()
        {
            float now = Time.unscaledTime;
            combo = now - lastHit < 0.2f ? Mathf.Min(1.7f, combo + 0.012f) : Mathf.Max(1f, combo - (now - lastHit) * 0.8f);
            lastHit = now;
            if (hitsThisFrame >= 2) return;
            hitsThisFrame++;
            Play(tick, combo * Random.Range(0.97f, 1.03f), 0.45f);
        }

        public void Coin()
        {
            float now = Time.unscaledTime;
            if (now - lastCoin < 0.035f) return;
            coinPitch = now - lastCoin < 0.3f ? Mathf.Min(2f, coinPitch + 0.02f) : 1f;
            lastCoin = now;
            Play(coin, coinPitch, 0.5f);
        }

        // Sert tuğla kırılmadan çatlayınca metalik tın (karede en çok 2).
        public void Clink()
        {
            if (clinksThisFrame >= 2) return;
            clinksThisFrame++;
            Play(clink, Random.Range(0.94f, 1.08f), 0.4f);
        }

        public void Boom() => Play(boom, Random.Range(0.92f, 1.06f), 0.75f);
        public void Door() => Play(door, 1f, 0.8f);

        public void Gem()
        {
            if (Time.unscaledTime - lastGem < 0.05f) return;
            lastGem = Time.unscaledTime;
            Play(gem, Random.Range(0.97f, 1.1f), 0.5f);
        }

        public void Split()
        {
            if (Time.unscaledTime - lastSplit < 0.06f) return;
            lastSplit = Time.unscaledTime;
            Play(split, Random.Range(0.95f, 1.15f), 0.35f);
        }

        public void Vault() => Play(vault, 1f, 0.9f);
        public void Win() => Play(win, 1f, 0.8f);
        public void Lose() => Play(lose, 1f, 0.7f);
        public void Capsule() => Play(capsule, 1f, 0.7f);
        public void Launch() => Play(launch, 1f, 0.5f);

        // Dünyanın müziği yoksa çalan parça sürer.
        public void PlayMusic(string name)
        {
            if (name == musicName) { RefreshMusic(); return; }
            if (musicName != null && Load(name) == null) return;
            musicName = name;
            if (music.isPlaying) music.Stop();
            RefreshMusic();
        }

        // Müzik ayarı değişince çağrılır: kapalıysa durur, açıksa kaldığı parçayı çalar.
        public void RefreshMusic()
        {
            if (!MusicOn) { if (music.isPlaying) music.Stop(); return; }
            if (musicName == null || music.isPlaying) return;
            var clip = Load(musicName);
            if (clip == null) return;
            music.clip = clip;
            music.Play();
        }

        void Play(AudioClip clip, float pitch, float volume)
        {
            if (!SfxOn || clip == null) return;
            var s = voices[next];
            next = (next + 1) % Voices;
            s.clip = clip;
            s.pitch = pitch;
            s.volume = volume;
            s.Play();
        }
    }
}
