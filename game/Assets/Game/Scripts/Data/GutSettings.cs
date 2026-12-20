using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The gut routes' moving parts (step 6, norovirus; docs/plan_step_6_norovirus.md): hand washing on the hand,
    /// stomach acid, the churning stomach and its exit valve, peristalsis and vomiting. Times are shortened for play.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Gut settings", fileName = "Gut settings")]
    public class GutSettings : ScriptableObject
    {
        static GutSettings fallback;

        public static GutSettings Current
        {
            get
            {
                var s = GameSession.Instance;
                if (s != null && s.Config != null && s.Config.gut != null) return s.Config.gut;
                if (fallback == null) fallback = CreateInstance<GutSettings>();
                return fallback;
            }
        }

        [Header("Hand washing (act 1)")]
        [Tooltip("Seconds between washes (random in this range). The first one comes after the first gap too.")]
        public float washEveryMin = 35f, washEveryMax = 50f;
        [Tooltip("Seconds of warning (the tap runs) before the water comes.")]
        public float washWarning = 4f;
        [Tooltip("How long the water takes to sweep over the hand: a quick rinse, and a proper wash with soap (the start screen box).")]
        public float rinseSeconds = 3f, properWashSeconds = 7f;
        [Tooltip("Chance that a virus the water passes over is washed off: a quick rinse with water, and soap for 20 s.")]
        [Range(0f, 1f)] public float rinseShare = 0.5f, properWashShare = 0.95f;
        [Tooltip("Metres either side of the water's edge that it reaches at once.")]
        public float washBand = 2f;

        [Header("Stomach (act 2)")]
        [Tooltip("Damage per second in acid to units that don't survive it (not norovirus; for the bacteria routes).")]
        public float acidDamagePerSecond = 8f;
        [Tooltip("The stomach churns: its push swaps side every this many seconds.")]
        public float churnEvery = 5f;
        public float churnPush = 2.2f;
        [Tooltip("The pyloric sphincter (the stomach's exit) opens every this many seconds, for this long.")]
        public float pylorusEvery = 12f, pylorusOpenSeconds = 4.5f;

        [Header("Peristalsis (food pipe and small intestine)")]
        [Tooltip("The squeezing wave's push at its strongest (m/s). It helps you along: it only goes one way.")]
        public float peristalsisPush = 3f;
        [Tooltip("Seconds from one squeeze to the next.")]
        public float peristalsisEvery = 4f;

        [Header("Vomiting (once the small intestine is infected)")]
        [Tooltip("Vomiting starts when the front reaches this act (norovirus: the small intestine, act 3).")]
        public int vomitFromAct = 3;
        public float vomitEveryMin = 55f, vomitEveryMax = 85f;
        [Tooltip("Seconds of warning (Ali feels sick) before it happens.")]
        public float vomitWarning = 3f;
        [Tooltip("Share of your viruses in the stomach and food pipe that are thrown out.")]
        [Range(0f, 1f)] public float vomitShare = 0.7f;
        [Tooltip("How hard it throws you back toward the mouth.")]
        public float vomitPush = 14f;
    }
}
