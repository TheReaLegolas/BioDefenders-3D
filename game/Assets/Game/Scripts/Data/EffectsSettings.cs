using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Step 5 polish (roadmap #16 sound, #17 effects): the screen effects, the specks floating in the air,
    /// particle puffs and the body's background sound. Every number here is a look/feel choice, not biology.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Effects settings", fileName = "Effects settings")]
    public class EffectsSettings : ScriptableObject
    {
        static EffectsSettings fallback;

        /// <summary>The match's effects settings, or the defaults when the game config has none.</summary>
        public static EffectsSettings Current
        {
            get
            {
                var s = GameSession.Instance;
                if (s != null && s.Config != null && s.Config.effects != null) return s.Config.effects;
                if (fallback == null) fallback = CreateInstance<EffectsSettings>();
                return fallback;
            }
        }

        [Header("Screen (Medium and High graphics only)")]
        [Tooltip("Glow around bright things (the gun's flash, sparks). 0 = off.")]
        public float bloomIntensity = 0.6f;
        public float bloomThreshold = 1f;
        [Tooltip("A soft dark edge round the screen all the time (0-1).")]
        [Range(0f, 1f)] public float vignette = 0.2f;
        [Tooltip("How much darker/redder the edge gets for a moment when you're hit, and while your health is low.")]
        [Range(0f, 1f)] public float hurtVignette = 0.35f;
        public Color hurtColor = new Color(0.55f, 0f, 0.05f);
        [Tooltip("Seconds the hit flash takes to fade.")]
        public float hurtFlashSeconds = 0.6f;
        [Tooltip("Below this share of your health the edge pulses red with the heartbeat (0.35 = 35%).")]
        [Range(0f, 1f)] public float lowHealthFrom = 0.35f;
        [Tooltip("Colour split for a moment when you're hit (0-1). Follows the Shake slider, so 0% shake turns it off.")]
        [Range(0f, 1f)] public float hurtAberration = 0.35f;
        [Tooltip("The screen's tint at full fever: warmer.")]
        public Color feverTint = new Color(1f, 0.88f, 0.78f);
        [Tooltip("Temperature at which the fever tint is full.")]
        public float feverFullAt = 39.5f;
        [Tooltip("Colour boost at full fever (-100 to 100).")]
        public float feverSaturation = 12f;
        [Tooltip("Colour taken away while the commander is down (-100 = grey).")]
        public float downSaturation = -70f;

        [Header("Floating specks (mucus droplets and dust in the air)")]
        [Tooltip("A URP Particles material (made by the Flu setup menu). Empty = look it up by shader name, which may not exist in a build.")]
        public Material particleMaterial;
        [Tooltip("How many specks float around you at Low / Medium / High graphics.")]
        public int motesLow = 30, motesMedium = 110, motesHigh = 220;
        [Tooltip("Metres round the camera where specks live.")]
        public float moteRadius = 12f;
        public float moteSize = 0.06f;
        public Color moteColor = new Color(1f, 0.95f, 0.85f, 0.35f);
        [Tooltip("How strongly the specks follow the breathing air (1 = the same push as units get). You see Ali breathe.")]
        public float moteBreathFollow = 1.2f;
        [Tooltip("A puff of particles on pops and kills (Medium/High). How many per puff.")]
        public int puffCount = 10;

        [Header("Background sound (made in code; the Sound slider controls it too)")]
        [Range(0f, 1f)] public float droneVolume = 0.12f;
        [Range(0f, 1f)] public float breathVolume = 0.16f;
        [Range(0f, 1f)] public float heartVolume = 0.22f;
        [Tooltip("A low pulse under the fight while a wave is on.")]
        [Range(0f, 1f)] public float waveLayerVolume = 0.12f;
        [Tooltip("Seconds the wave layer takes to fade in and out.")]
        public float waveLayerFade = 3f;
    }
}
