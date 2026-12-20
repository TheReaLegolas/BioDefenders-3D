using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// One heartbeat clock for the whole game, so the heart wall, the low-health pulse and the heartbeat you hear
    /// all beat together. Faster with fever (AirwaySettings.feverHeartPerDegree).
    /// </summary>
    public static class Heartbeat
    {
        /// <summary>Set from FeverChanged by Ambience.</summary>
        public static float Temperature = 37f;
        static float t;
        static int frame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Temperature = 37f; t = 0f; frame = -1; }

        public static float BeatsPerMinute
        {
            get
            {
                var s = AirwaySettings.Current;
                float bpm = s.heartBeatsPerMinute;
                if (Temperature >= s.feverFrom) bpm += (Temperature - 37f) * s.feverHeartPerDegree;
                return Mathf.Max(20f, bpm);
            }
        }

        /// <summary>0-1 through the current beat ("lub" at 0.05, "dub" at 0.28).</summary>
        public static float T
        {
            get
            {
                if (Time.frameCount != frame)
                {
                    frame = Time.frameCount;
                    t += Time.deltaTime * BeatsPerMinute / 60f;
                    t -= Mathf.Floor(t);
                }
                return t;
            }
        }

        public const float Lub = 0.05f, Dub = 0.28f;

        /// <summary>0-1 swell of the heart now (two bumps, then a pause).</summary>
        public static float Pulse
        {
            get
            {
                float x = T;
                return Mathf.Exp(-Mathf.Pow((x - Lub) * 18f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((x - Dub) * 18f, 2f));
            }
        }
    }
}
