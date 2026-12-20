using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The moving airway of the map redesign (design 19.3.5, docs/map_redesign_proposal.md): breathing, swallowing,
    /// the vocal folds, the heartbeat and the air sacs. Only scenes that have those parts use it (Flu v2).
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Airway settings", fileName = "Airway settings")]
    public class AirwaySettings : ScriptableObject
    {
        static AirwaySettings fallback;

        /// <summary>The match's airway settings, or the defaults when the game config has none.</summary>
        public static AirwaySettings Current
        {
            get
            {
                var s = GameSession.Instance;
                if (s != null && s.Config != null && s.Config.airway != null) return s.Config.airway;
                if (fallback == null) fallback = CreateInstance<AirwaySettings>();
                return fallback;
            }
        }

        [Header("Breathing (the whole airway)")]
        [Tooltip("Seconds of breathing in. Real breathing is about 2 s; slower here so it's playable (Builder's choice).")]
        public float inSeconds = 4f;
        public float outSeconds = 4f;
        [Tooltip("Breathing in pushes you and your viruses deeper (metres per second at the strongest moment).")]
        public float pushIn = 1.6f;
        [Tooltip("Breathing out pushes back toward the nose.")]
        public float pushOut = 1.1f;
        [Tooltip("With a fever Ali breathes faster: the cycle runs this many times as fast.")]
        public float feverBreathing = 1.4f;
        [Tooltip("Temperature from which the fever counts for breathing.")]
        public float feverFrom = 38f;

        [Header("Swallowing (the epiglottis closes the way into the voice box)")]
        public float swallowEveryMin = 20f;
        public float swallowEveryMax = 30f;
        [Tooltip("The warning (a sound and a shadow) before the flap closes.")]
        public float swallowWarning = 1.5f;
        public float swallowClosed = 2f;
        [Tooltip("While the flap is closed, everything in front of it slides toward the food pipe this fast.")]
        public float swallowSlide = 6f;

        [Header("Vocal folds (voice box)")]
        [Tooltip("The gap between the folds while breathing in (metres).")]
        public float foldGapIn = 5f;
        [Tooltip("The gap while breathing out.")]
        public float foldGapOut = 2.2f;
        [Tooltip("Ali tries to talk this often (seconds): the folds snap shut.")]
        public float talkEveryMin = 30f;
        public float talkEveryMax = 45f;
        public float talkSeconds = 3f;

        [Header("Heart (next to the left main bronchus)")]
        public float heartBeatsPerMinute = 80f;
        [Tooltip("A beat shoves the commander away from the heart wall when this close (metres).")]
        public float heartReach = 3f;
        public float heartShove = 5f;
        [Tooltip("Extra heartbeats per minute for each degree of fever above 37 C (the heart speeds up with fever; " +
                 "about 10 per degree is the usual rule of thumb, biology fact 120). Heard in every map.")]
        public float feverHeartPerDegree = 10f;

        [Header("Air sacs")]
        [Tooltip("How much the air sacs swell on a full breath in (0.25 = 25% bigger).")]
        public float sacSwell = 0.25f;
    }
}
