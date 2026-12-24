using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The living airway's light, one mood per act (docs/superpowers/specs/2026-12-24-living-airway-design.md).
    /// Look choices, not biology. The tissue's own colours are in the materials "Tissue - ..." and "Mucus (wet)".
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Look settings", fileName = "Look settings")]
    public class LookSettings : ScriptableObject
    {
        [System.Serializable]
        public struct Mood
        {
            [Tooltip("Light that reaches everything.")] public Color ambient;
            [Tooltip("The colour things fade into.")] public Color fog;
            [Tooltip("Metres: where the fade starts and where it's complete.")] public float fogStart, fogEnd;
            [Tooltip("The soft light from above.")] public Color above;
            public float aboveIntensity;
        }

        [Header("Act 1: the nose (warm, daylight behind you)")]
        public Mood nose = new Mood
        {
            ambient = new Color(0.50f, 0.32f, 0.33f), fog = new Color(0.36f, 0.13f, 0.14f), fogStart = 14f, fogEnd = 75f,
            above = new Color(1f, 0.86f, 0.80f), aboveIntensity = 0.45f,
        };

        [Header("Act 2: the throat and windpipe (deep red)")]
        public Mood throat = new Mood
        {
            ambient = new Color(0.42f, 0.22f, 0.24f), fog = new Color(0.22f, 0.05f, 0.07f), fogStart = 14f, fogEnd = 80f,
            above = new Color(1f, 0.78f, 0.74f), aboveIntensity = 0.55f,
        };

        [Header("Act 3: the lungs (dark, purple)")]
        public Mood lungs = new Mood
        {
            ambient = new Color(0.33f, 0.21f, 0.34f), fog = new Color(0.13f, 0.05f, 0.15f), fogStart = 12f, fogEnd = 75f,
            above = new Color(0.92f, 0.78f, 1f), aboveIntensity = 0.5f,
        };

        [Tooltip("Metres over which one mood turns into the next.")]
        public float blend = 14f;
    }
}
