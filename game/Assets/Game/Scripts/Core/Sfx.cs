using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>Every sound the game plays. Placeholders are made in code (Sfx); real sounds can replace them later.</summary>
    public enum SfxId
    {
        Rifle, Shotgun, Sniper, Lobber, Hit, Kill, CellPop, Infect, Windup, Hurt, Death,
        Hook, Slam, Budding, Silencer, Spray, Cough, WaveStart, Calm, Banner, Achievement, Blip,
    }

    /// <summary>
    /// Placeholder sound (design section 19, step 5): short sounds made in code when the game starts, so playtests
    /// have feedback before real sounds exist. Listens to game events; a few systems call Play/PlayAt directly.
    /// Volume is saved per computer (GameUI slider). To use a real sound later, drop an AudioClip into
    /// GameConfig → Sounds with the same name as the SfxId (e.g. "Rifle"); it replaces the made-up one.
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class Sfx : MonoBehaviour
    {
        const int Rate = 22050;
        const int Voices2D = 10, Voices3D = 14;

        static Sfx instance;
        readonly Dictionary<SfxId, AudioClip> clips = new Dictionary<SfxId, AudioClip>();
        readonly Dictionary<SfxId, float> lastPlayed = new Dictionary<SfxId, float>();
        AudioSource[] voices2D, voices3D;
        int next2D, next3D;
        System.Random rnd = new System.Random(7);

        /// <summary>0-1, saved on this computer.</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat("volume", 0.8f);
            set { PlayerPrefs.SetFloat("volume", Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
        }

        void Awake()
        {
            instance = this;
            AudioListener.volume = Volume;
            voices2D = MakeVoices("Sound 2D", Voices2D, false);
            voices3D = MakeVoices("Sound 3D", Voices3D, true);
            BuildClips();
            var cfg = GetComponent<GameSession>().Config;
            if (cfg != null && cfg.sounds != null)
                foreach (var clip in cfg.sounds)
                    if (clip != null && System.Enum.TryParse(clip.name, true, out SfxId id)) clips[id] = clip;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        AudioSource[] MakeVoices(string name, int n, bool spatial)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var list = new AudioSource[n];
            for (int i = 0; i < n; i++)
            {
                var a = new GameObject("Voice").AddComponent<AudioSource>();
                a.transform.SetParent(root, false);
                a.playOnAwake = false;
                a.spatialBlend = spatial ? 1f : 0f;
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = 4f;
                a.maxDistance = 45f;
                list[i] = a;
            }
            return list;
        }

        // ---------- Playing ----------

        /// <summary>A sound with no place (UI, your own gun). minGap stops the same sound stacking up.</summary>
        public static void Play(SfxId id, float volume = 1f, float pitch = 1f, float minGap = 0.03f)
        {
            if (instance == null || !instance.Ready(id, minGap)) return;
            var a = instance.voices2D[instance.next2D++ % Voices2D];
            instance.Begin(a, id, volume, pitch);
        }

        /// <summary>A sound somewhere in the airway; it gets quieter with distance.</summary>
        public static void PlayAt(SfxId id, Vector3 position, float volume = 1f, float pitch = 1f, float minGap = 0.05f)
        {
            if (instance == null || !instance.Ready(id, minGap)) return;
            var a = instance.voices3D[instance.next3D++ % Voices3D];
            a.transform.position = position;
            instance.Begin(a, id, volume, pitch);
        }

        bool Ready(SfxId id, float minGap)
        {
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float t) && now - t < minGap) return false;
            lastPlayed[id] = now;
            return clips.ContainsKey(id);
        }

        void Begin(AudioSource a, SfxId id, float volume, float pitch)
        {
            a.Stop();
            a.clip = clips[id];
            a.volume = Mathf.Clamp01(volume);
            a.pitch = pitch * (0.96f + 0.08f * (float)rnd.NextDouble());   // a little variety
            a.Play();
        }

        // ---------- Events ----------

        void OnEnable()
        {
            EventBus.Subscribe<GunFired>(OnGun);
            EventBus.Subscribe<SpecialUsed>(OnSpecial);
            EventBus.Subscribe<UnitDied>(OnUnitDied);
            EventBus.Subscribe<CellInfected>(OnInfected);
            EventBus.Subscribe<CoughHappened>(OnCough);
            EventBus.Subscribe<WaveStarted>(OnWave);
            EventBus.Subscribe<CalmStarted>(OnCalm);
            EventBus.Subscribe<BannerMessage>(OnBanner);
            EventBus.Subscribe<TickerMessage>(OnTicker);
            EventBus.Subscribe<CommanderDied>(OnDied);
            EventBus.Subscribe<BossAppeared>(OnBoss);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<GunFired>(OnGun);
            EventBus.Unsubscribe<SpecialUsed>(OnSpecial);
            EventBus.Unsubscribe<UnitDied>(OnUnitDied);
            EventBus.Unsubscribe<CellInfected>(OnInfected);
            EventBus.Unsubscribe<CoughHappened>(OnCough);
            EventBus.Unsubscribe<WaveStarted>(OnWave);
            EventBus.Unsubscribe<CalmStarted>(OnCalm);
            EventBus.Unsubscribe<BannerMessage>(OnBanner);
            EventBus.Unsubscribe<TickerMessage>(OnTicker);
            EventBus.Unsubscribe<CommanderDied>(OnDied);
            EventBus.Unsubscribe<BossAppeared>(OnBoss);
        }

        static readonly SfxId[] GunSounds = { SfxId.Rifle, SfxId.Shotgun, SfxId.Sniper, SfxId.Lobber };

        void OnGun(GunFired e) => Play(GunSounds[Mathf.Clamp(e.gun, 0, 3)], 0.55f, 1f, 0.02f);

        void OnSpecial(SpecialUsed e)
        {
            switch (e.kind)
            {
                case WeaponKind.Hook: Play(SfxId.Hook, 0.7f); break;
                case WeaponKind.Budding: Play(SfxId.Budding, 0.7f); break;
                case WeaponKind.Silencer: Play(SfxId.Silencer, 0.7f); break;
                case WeaponKind.Spray: Play(SfxId.Spray, 0.6f); break;
                // The slam plays when it lands (Commander.SlamLanded → CommanderWeapons).
            }
        }

        void OnUnitDied(UnitDied e)
        {
            if (e.unit == null) return;
            if (e.unit.Team == Team.Blue) PlayAt(SfxId.CellPop, e.unit.transform.position, 0.8f, 1.1f - 0.1f * e.unit.Definition.size, 0.04f);
            else PlayAt(SfxId.CellPop, e.unit.transform.position, 0.35f, 1.8f, 0.08f);
        }

        void OnInfected(CellInfected e) { if (e.cell != null) PlayAt(SfxId.Infect, e.cell.transform.position, 0.5f, 1f, 0.12f); }
        void OnCough(CoughHappened e) => Play(SfxId.Cough, 0.9f);
        void OnWave(WaveStarted e) => Play(SfxId.WaveStart, 0.8f);
        void OnCalm(CalmStarted e) { if (e.day > 1) Play(SfxId.Calm, 0.6f); }
        void OnBanner(BannerMessage e) => Play(e.main == "Achievement!" ? SfxId.Achievement : SfxId.Banner, 0.6f, 1f, 0.5f);
        void OnTicker(TickerMessage e) => Play(SfxId.Blip, 0.25f, 0.8f, 0.5f);
        void OnDied(CommanderDied e) => Play(SfxId.Death, 0.8f);
        void OnBoss(BossAppeared e) => Play(SfxId.WaveStart, 1f, 0.6f);

        // ---------- Making the placeholder sounds ----------

        enum Wave { Sine, Square, Saw, Noise }

        void BuildClips()
        {
            clips[SfxId.Rifle] = Make("Rifle", 0.07f, Wave.Square, 900, 420, 0.002f, noise: 0.25f, lowpass: 0.5f);
            clips[SfxId.Shotgun] = Make("Shotgun", 0.16f, Wave.Noise, 300, 120, 0.002f, noise: 1f, lowpass: 0.25f, body: 120);
            clips[SfxId.Sniper] = Make("Sniper", 0.2f, Wave.Saw, 1500, 250, 0.001f, noise: 0.35f, lowpass: 0.6f);
            clips[SfxId.Lobber] = Make("Lobber", 0.16f, Wave.Sine, 280, 620, 0.01f);
            clips[SfxId.Hit] = Make("Hit", 0.035f, Wave.Sine, 1900, 1700, 0.001f);
            clips[SfxId.Kill] = Make("Kill", 0.09f, Wave.Sine, 1300, 2100, 0.002f);
            clips[SfxId.CellPop] = Make("CellPop", 0.14f, Wave.Sine, 520, 140, 0.002f, noise: 0.5f, lowpass: 0.3f);
            clips[SfxId.Infect] = Make("Infect", 0.13f, Wave.Sine, 210, 90, 0.005f, noise: 0.3f, lowpass: 0.2f);
            clips[SfxId.Windup] = Make("Windup", 0.4f, Wave.Sine, 380, 950, 0.05f, tremolo: 18f);
            clips[SfxId.Hurt] = Make("Hurt", 0.16f, Wave.Square, 170, 110, 0.002f, noise: 0.6f, lowpass: 0.25f);
            clips[SfxId.Death] = Make("Death", 0.7f, Wave.Saw, 420, 70, 0.01f, lowpass: 0.3f);
            clips[SfxId.Hook] = Make("Hook", 0.26f, Wave.Saw, 260, 1300, 0.005f, noise: 0.3f, lowpass: 0.45f);
            clips[SfxId.Slam] = Make("Slam", 0.55f, Wave.Sine, 95, 38, 0.002f, noise: 0.7f, lowpass: 0.08f, body: 60);
            clips[SfxId.Budding] = Bubbles("Budding", 0.35f, 9);
            clips[SfxId.Silencer] = Make("Silencer", 0.32f, Wave.Sine, 900, 220, 0.01f, tremolo: 30f);
            clips[SfxId.Spray] = Make("Spray", 0.45f, Wave.Noise, 0, 0, 0.03f, noise: 1f, lowpass: 0.9f);
            clips[SfxId.Cough] = Cough();
            clips[SfxId.WaveStart] = Notes("WaveStart", new[] { 110f, 110f, 82f }, 0.16f, Wave.Square, 0.25f);
            clips[SfxId.Calm] = Chord("Calm", new[] { 392f, 494f, 587f }, 0.9f);
            clips[SfxId.Banner] = Notes("Banner", new[] { 660f, 880f }, 0.11f, Wave.Sine, 1f);
            clips[SfxId.Achievement] = Notes("Achievement", new[] { 523f, 659f, 784f, 1047f }, 0.09f, Wave.Sine, 1f);
            clips[SfxId.Blip] = Make("Blip", 0.05f, Wave.Sine, 1200, 1200, 0.002f);
        }

        float Osc(Wave w, float phase)
        {
            switch (w)
            {
                case Wave.Square: return Mathf.Sin(phase) >= 0f ? 0.6f : -0.6f;
                case Wave.Saw: return 0.8f * (phase / Mathf.PI % 2f - 1f);
                case Wave.Noise: return (float)rnd.NextDouble() * 2f - 1f;
                default: return Mathf.Sin(phase);
            }
        }

        /// <summary>One sweep from f0 to f1 Hz with a quick attack and a falling tail.</summary>
        AudioClip Make(string name, float seconds, Wave w, float f0, float f1, float attack,
                       float noise = 0f, float lowpass = 1f, float body = 0f, float tremolo = 0f)
        {
            int n = Mathf.Max(1, (int)(seconds * Rate));
            var data = new float[n];
            float phase = 0f, bodyPhase = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = i / (float)n;
                float f = Mathf.Lerp(f0, f1, k);
                phase += 2f * Mathf.PI * f / Rate;
                float s = w == Wave.Noise ? 0f : Osc(w, phase);
                if (noise > 0f) s = Mathf.Lerp(s, (float)rnd.NextDouble() * 2f - 1f, noise);
                if (body > 0f) { bodyPhase += 2f * Mathf.PI * body * (1f - 0.5f * k) / Rate; s += 0.6f * Mathf.Sin(bodyPhase); }
                lp += (s - lp) * lowpass;   // simple one-pole low-pass: smaller = duller
                float env = (t < attack ? t / attack : 1f) * Mathf.Pow(1f - k, 2f);
                if (tremolo > 0f) env *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * tremolo * t);
                data[i] = Mathf.Clamp(lp * env, -1f, 1f) * 0.8f;
            }
            return Clip(name, data);
        }

        AudioClip Bubbles(string name, float seconds, int count)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            for (int b = 0; b < count; b++)
            {
                int start = (int)(n * b / (float)count);
                int len = Rate / 30;
                float f = 500f + 90f * b, phase = 0f;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float k = i / (float)len;
                    phase += 2f * Mathf.PI * (f + 600f * k) / Rate;
                    data[start + i] += Mathf.Sin(phase) * (1f - k) * 0.5f;
                }
            }
            return Clip(name, data);
        }

        AudioClip Cough()
        {
            int n = (int)(0.45f * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                // Two bursts: "khh-HUH".
                float env = k < 0.3f ? Mathf.Sin(k / 0.3f * Mathf.PI) * 0.6f : Mathf.Sin((k - 0.3f) / 0.7f * Mathf.PI) * Mathf.Pow(1f - (k - 0.3f) / 0.7f, 0.5f);
                float s = (float)rnd.NextDouble() * 2f - 1f;
                lp += (s - lp) * 0.18f;
                data[i] = lp * env * 1.4f + 0.25f * Mathf.Sin(2f * Mathf.PI * 140f * i / Rate) * env;
            }
            return Clip("Cough", data);
        }

        AudioClip Notes(string name, float[] freqs, float each, Wave w, float lowpass)
        {
            int per = (int)(each * Rate), n = per * freqs.Length;
            var data = new float[n];
            float phase = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                int note = i / per;
                float k = (i % per) / (float)per;
                phase += 2f * Mathf.PI * freqs[note] / Rate;
                lp += (Osc(w, phase) - lp) * lowpass;
                data[i] = lp * Mathf.Min(1f, k * 40f) * (1f - k) * 0.6f;
            }
            return Clip(name, data);
        }

        AudioClip Chord(string name, float[] freqs, float seconds)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n, s = 0f;
                foreach (var f in freqs) s += Mathf.Sin(2f * Mathf.PI * f * i / Rate);
                data[i] = s / freqs.Length * Mathf.Min(1f, k * 10f) * (1f - k) * 0.5f;
            }
            return Clip(name, data);
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
