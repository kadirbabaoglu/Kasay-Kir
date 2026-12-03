using UnityEngine;

namespace KasayiKir
{
    // Efekt sesleri (aynı anda en çok 20 ses) ve müzik. Müzik ve efekt ayrı ayrı kapatılabilir.
    public sealed class AudioFx
    {
        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt("muzik", 1) == 1;
            set => PlayerPrefs.SetInt("muzik", value ? 1 : 0);
        }

        public static bool SfxOn
        {
            get => PlayerPrefs.GetInt("efekt", 1) == 1;
            set => PlayerPrefs.SetInt("efekt", value ? 1 : 0);
        }

        const int Voices = 20;
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly AudioSource music;
        readonly AudioClip tick, coin, vault, win, lose, capsule, launch;
        int next, hitsThisFrame;
        float combo = 1f, lastHit = -10f, lastCoin = -10f, coinPitch = 1f;
        readonly bool sfxOn;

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
            sfxOn = SfxOn;
        }

        static AudioClip Load(string name) => Resources.Load<AudioClip>("Audio/" + name);

        public void FrameStart() => hitsThisFrame = 0;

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

        public void Vault() => Play(vault, 1f, 0.9f);
        public void Win() => Play(win, 1f, 0.8f);
        public void Lose() => Play(lose, 1f, 0.7f);
        public void Capsule() => Play(capsule, 1f, 0.7f);
        public void Launch() => Play(launch, 1f, 0.5f);

        public void PlayMusic(string name)
        {
            if (!MusicOn) return;
            var clip = Load(name);
            if (clip == null) return;
            music.clip = clip;
            music.Play();
        }

        void Play(AudioClip clip, float pitch, float volume)
        {
            if (!sfxOn || clip == null) return;
            var s = voices[next];
            next = (next + 1) % Voices;
            s.clip = clip;
            s.pitch = pitch;
            s.volume = volume;
            s.Play();
        }
    }
}
