using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PathogenCommander
{
    /// <summary>
    /// Screen effects made in code (roadmap #17): a soft glow, a dark edge that flashes red when you're hit and
    /// pulses with the heartbeat when your health is low, a warm tint with fever, grey while you're down.
    /// You feel what happens without reading anything (design 0: no reading tutorial). Off at Low graphics.
    /// </summary>
    public class ScreenEffects : MonoBehaviour
    {
        Volume volume;
        VolumeProfile profile;
        Bloom bloom;
        Vignette vignette;
        ColorAdjustments colour;
        ChromaticAberration split;
        Camera setFor;
        int setLevel = -1;
        float temperature = 37f, fever, down;

        void Awake()
        {
            var go = new GameObject("Screen effects (made in code)");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;   // above the project's default volume
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            bloom = profile.Add<Bloom>(true);
            vignette = profile.Add<Vignette>(true);
            colour = profile.Add<ColorAdjustments>(true);
            split = profile.Add<ChromaticAberration>(true);
            GraphicsQuality.Changed += Refresh;
        }

        void OnDestroy()
        {
            GraphicsQuality.Changed -= Refresh;
            if (profile != null) Destroy(profile);
        }

        void OnEnable() => EventBus.Subscribe<FeverChanged>(OnFever);
        void OnDisable() => EventBus.Unsubscribe<FeverChanged>(OnFever);
        void OnFever(FeverChanged e) => temperature = e.temperature;

        void Refresh() => setLevel = -1;

        void Update()
        {
            var e = EffectsSettings.Current;
            var c = Commander.Instance;
            bool on = GraphicsQuality.ScreenEffects;
            volume.weight = on ? 1f : 0f;

            // The camera is made in code, so switch its post-processing and shadows on/off when it (or the setting) changes.
            var cam = c != null && c.Eye != null ? c.Eye : Camera.main;
            if (cam != null && (cam != setFor || setLevel != GraphicsQuality.Level))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null)
                {
                    data.renderPostProcessing = on;
                    data.renderShadows = GraphicsQuality.Shadows;
                }
                setFor = cam;
                setLevel = GraphicsQuality.Level;
            }
            if (!on) return;

            bloom.intensity.value = Mathf.Max(0f, e.bloomIntensity);
            bloom.threshold.value = Mathf.Max(0f, e.bloomThreshold);

            float hurt = 0f, low = 0f;
            bool alive = true;
            if (c != null)
            {
                alive = c.IsAlive;
                hurt = 1f - Mathf.Clamp01((Time.time - c.LastHurtTime) / Mathf.Max(0.05f, e.hurtFlashSeconds));
                float share = c.MaxHealth > 0f ? c.Health / c.MaxHealth : 1f;
                if (alive && e.lowHealthFrom > 0f && share < e.lowHealthFrom)
                    low = Mathf.Clamp01((e.lowHealthFrom - share) / e.lowHealthFrom) * (0.45f + 0.55f * Mathf.Clamp01(Heartbeat.Pulse));
            }
            float red = Mathf.Max(hurt, low);
            vignette.intensity.value = Mathf.Clamp01(e.vignette + e.hurtVignette * red);
            vignette.smoothness.value = 0.45f;
            vignette.color.value = Color.Lerp(Color.black, e.hurtColor, red);
            split.intensity.value = Mathf.Clamp01(e.hurtAberration * hurt * CameraShake.Strength);

            float feverTarget = Mathf.Clamp01((temperature - 37.5f) / Mathf.Max(0.1f, e.feverFullAt - 37.5f));
            fever = Mathf.MoveTowards(fever, feverTarget, Time.deltaTime * 0.5f);   // the tint creeps in over ~2 s
            down = Mathf.MoveTowards(down, alive ? 0f : 1f, Time.deltaTime * 2f);
            colour.colorFilter.value = Color.Lerp(Color.white, e.feverTint, fever);
            colour.saturation.value = e.feverSaturation * fever * (1f - down) + e.downSaturation * down;
        }
    }
}
