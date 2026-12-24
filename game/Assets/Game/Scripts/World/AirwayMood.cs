using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Changes the light and the haze as you go deeper (LookSettings: nose, throat, lungs), and tells the tissue
    /// shader how full of air the airway is, so the walls swell with Ali's breath. Low graphics: plain tissue.
    /// </summary>
    public class AirwayMood : MonoBehaviour
    {
        public LookSettings look;
        public Light above;
        [Tooltip("The throat starts at this Z, the lungs at that one.")]
        public float throatFromZ = 100f, lungsFromZ = 222f;

        static readonly int Fill = Shader.PropertyToID("_AirwayFill"), Low = Shader.PropertyToID("_TissueLow");

        void OnEnable() { GraphicsQuality.Changed += OnQuality; OnQuality(); }

        void OnDisable()
        {
            GraphicsQuality.Changed -= OnQuality;
            Shader.SetGlobalFloat(Fill, 0f);
            Shader.SetGlobalFloat(Low, 0f);
        }

        static void OnQuality() => Shader.SetGlobalFloat(Low, GraphicsQuality.Level == 0 ? 1f : 0f);

        void Update()
        {
            var breath = BreathingCycle.Instance;
            Shader.SetGlobalFloat(Fill, breath != null ? breath.Fill01 : 0f);
            var cam = Camera.main;
            if (look == null || cam == null) return;
            float z = cam.transform.position.z, b = Mathf.Max(0.1f, look.blend);
            float toThroat = Mathf.SmoothStep(0f, 1f, (z - throatFromZ) / b + 0.5f), toLungs = Mathf.SmoothStep(0f, 1f, (z - lungsFromZ) / b + 0.5f);
            cam.clearFlags = CameraClearFlags.SolidColor;   // past the haze there's only haze
            Apply(cam, Mix(Mix(look.nose, look.throat, toThroat), look.lungs, toLungs));
        }

        static LookSettings.Mood Mix(LookSettings.Mood a, LookSettings.Mood b, float k) => new LookSettings.Mood
        {
            ambient = Color.Lerp(a.ambient, b.ambient, k), fog = Color.Lerp(a.fog, b.fog, k),
            fogStart = Mathf.Lerp(a.fogStart, b.fogStart, k), fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, k),
            above = Color.Lerp(a.above, b.above, k), aboveIntensity = Mathf.Lerp(a.aboveIntensity, b.aboveIntensity, k),
        };

        void Apply(Camera cam, LookSettings.Mood m)
        {
            cam.backgroundColor = m.fog;
            RenderSettings.ambientLight = m.ambient;
            RenderSettings.fogColor = m.fog;
            RenderSettings.fogStartDistance = m.fogStart;
            RenderSettings.fogEndDistance = m.fogEnd;
            if (above != null) { above.color = m.above; above.intensity = m.aboveIntensity; }
        }
    }
}
