using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The body's background sound, made in code (roadmap #16): a low hum, the breath going in and out,
    /// the heartbeat (faster with fever, one clock with the heart wall) and a low pulse under the fight
    /// while a wave is on. Volumes in EffectsSettings; the Sound slider controls everything.
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class Ambience : MonoBehaviour
    {
        const int Rate = 22050;
        AudioSource drone, breath, heart, waveLayer;
        AudioClip lub, dub;
        GameSession session;
        float lastT, breathPhase, waveMix;
        bool inhaling = true;
        int beatStep;
        System.Random rnd = new System.Random(11);
        Transform heartWall;

        void Awake()
        {
            session = GetComponent<GameSession>();
            var root = new GameObject("Ambience").transform;
            root.SetParent(transform, false);
            drone = Loop(root, "Hum", MakeDrone());
            breath = Loop(root, "Breath", MakeBreath());
            waveLayer = Loop(root, "Wave pulse", MakeWavePulse());
            heart = new GameObject("Heart").AddComponent<AudioSource>();
            heart.transform.SetParent(root, false);
            heart.playOnAwake = false;
            heart.spatialBlend = 0f;
            lub = Thump("Lub", 62f, 0.13f);
            dub = Thump("Dub", 74f, 0.1f);
        }

        void Start()
        {
            var wall = FindAnyObjectByType<HeartWall>();
            if (wall != null) heartWall = wall.transform;
        }

        void OnEnable() => EventBus.Subscribe<FeverChanged>(OnFever);
        void OnDisable() => EventBus.Unsubscribe<FeverChanged>(OnFever);
        void OnFever(FeverChanged e) => Heartbeat.Temperature = e.temperature;

        static AudioSource Loop(Transform root, string name, AudioClip clip)
        {
            var a = new GameObject(name).AddComponent<AudioSource>();
            a.transform.SetParent(root, false);
            a.clip = clip;
            a.loop = true;
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.volume = 0f;
            a.Play();
            return a;
        }

        void Update()
        {
            var e = EffectsSettings.Current;
            bool playing = session.Phase == MatchPhase.Calm || session.Phase == MatchPhase.Wave;
            float dt = Time.deltaTime;

            drone.volume = Mathf.MoveTowards(drone.volume, e.droneVolume * (playing ? 1f : 0.6f), dt * 0.2f);

            // Breath: follows the moving airway when the map has one, else its own slow rhythm.
            var b = BreathingCycle.Instance;
            float air;
            if (b != null) { air = b.Inhaling ? Mathf.Sin(b.Fill01 * Mathf.PI) : Mathf.Sin(b.Fill01 * Mathf.PI) * 0.8f; inhaling = b.Inhaling; }
            else
            {
                var s = AirwaySettings.Current;
                breathPhase += dt / Mathf.Max(0.5f, inhaling ? s.inSeconds : s.outSeconds);
                if (breathPhase >= 1f) { breathPhase -= 1f; inhaling = !inhaling; }
                air = Mathf.Sin(breathPhase * Mathf.PI);
            }
            breath.volume = e.breathVolume * air;
            breath.pitch = inhaling ? 1.1f : 0.85f;

            // The wave layer fades in during a wave and out in the calm.
            waveMix = Mathf.MoveTowards(waveMix, session.Phase == MatchPhase.Wave ? 1f : 0f, dt / Mathf.Max(0.1f, e.waveLayerFade));
            waveLayer.volume = e.waveLayerVolume * waveMix;

            // Heartbeat: louder near the heart wall, and when your health is low.
            float t = Heartbeat.T;
            if (t < lastT) beatStep = 0;
            lastT = t;
            if (beatStep == 0 && t >= Heartbeat.Lub) { beatStep = 1; Beat(e, lub, 1f); }
            else if (beatStep == 1 && t >= Heartbeat.Dub) { beatStep = 2; Beat(e, dub, 0.7f); }
        }

        void Beat(EffectsSettings e, AudioClip clip, float strength)
        {
            float v = e.heartVolume * strength;
            var c = Commander.Instance;
            if (c != null)
            {
                if (heartWall != null) v *= Mathf.Lerp(1.8f, 0.6f, Mathf.Clamp01(Vector3.Distance(c.Position, heartWall.position) / 40f));
                if (c.IsAlive && c.MaxHealth > 0f && c.Health / c.MaxHealth < e.lowHealthFrom) v *= 1.8f;
            }
            if (Heartbeat.Temperature >= AirwaySettings.Current.feverFrom) v *= 1.3f;
            heart.PlayOneShot(clip, Mathf.Clamp01(v));
        }

        // ---------- The sounds, made once at start ----------

        float Noise() => (float)rnd.NextDouble() * 2f - 1f;

        /// <summary>A 4 s loop: two low hums (whole cycles in 4 s, so no click at the loop) and soft rumble.</summary>
        AudioClip MakeDrone()
        {
            const float seconds = 4f;
            int n = (int)(seconds * Rate), fade = Rate / 4;
            var data = new float[n];
            var tail = new float[fade];
            float lp = 0f;
            for (int i = 0; i < n + fade; i++)
            {
                lp += (Noise() - lp) * 0.02f;
                float tt = i / (float)Rate;
                float v = 0.45f * Mathf.Sin(2f * Mathf.PI * 55f * tt) * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * tt))
                        + 0.2f * Mathf.Sin(2f * Mathf.PI * 82.5f * tt) + 1.6f * lp;
                if (i < n) data[i] = v * 0.5f; else tail[i - n] = v * 0.5f;
            }
            // Blend the extra bit over the start so the rumble loops smoothly.
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] = data[i] * k + tail[i] * (1f - k); }
            return Clip("Hum", data);
        }

        /// <summary>A 2 s loop of soft airy noise; its volume and pitch follow the breath.</summary>
        AudioClip MakeBreath()
        {
            int n = 2 * Rate, fade = Rate / 5;
            var data = new float[n];
            var tail = new float[fade];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n + fade; i++)
            {
                lp += (Noise() - lp) * 0.35f;
                lp2 += (lp - lp2) * 0.08f;
                float v = (lp - lp2) * 0.9f;   // band-passed: "hhhh"
                if (i < n) data[i] = v; else tail[i - n] = v;
            }
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] = data[i] * k + tail[i] * (1f - k); }
            return Clip("Breath", data);
        }

        /// <summary>A 4 s loop: a low pulse twice a second, falling from A to E every other bar.</summary>
        AudioClip MakeWavePulse()
        {
            int n = 4 * Rate;
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tt = i / (float)Rate;
                float f = tt < 2f ? 110f : 82.5f;   // whole cycles per half: no click
                float beat = (tt * 2f) % 1f;
                float env = Mathf.Exp(-beat * 6f);
                float sq = Mathf.Sin(2f * Mathf.PI * f * tt) > 0f ? 1f : -1f;
                lp += (sq - lp) * 0.06f;
                data[i] = lp * env * 0.5f;
            }
            return Clip("Wave pulse", data);
        }

        AudioClip Thump(string name, float freq, float seconds)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                phase += 2f * Mathf.PI * freq * (1f - 0.35f * k) / Rate;
                data[i] = Mathf.Sin(phase) * Mathf.Min(1f, k * 60f) * Mathf.Pow(1f - k, 2f);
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
