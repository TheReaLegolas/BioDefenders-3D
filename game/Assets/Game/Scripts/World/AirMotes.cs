using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Tiny specks (mucus droplets, dust) floating round the camera (roadmap #17). In the new map they drift with
    /// the breathing air, so you see Ali breathe in and out before anything pushes you. Fewer at Low graphics.
    /// </summary>
    public class AirMotes : MonoBehaviour
    {
        ParticleSystem ps;
        ParticleSystem.Particle[] buffer;
        int frame, made = -1;

        void OnEnable() => GraphicsQuality.Changed += Rebuild;
        void OnDisable() => GraphicsQuality.Changed -= Rebuild;
        void OnDestroy() { if (ps != null) Destroy(ps.gameObject); }

        void Rebuild() => made = -1;

        int Wanted
        {
            get
            {
                var e = EffectsSettings.Current;
                return GraphicsQuality.Level == 0 ? e.motesLow : GraphicsQuality.Level == 1 ? e.motesMedium : e.motesHigh;
            }
        }

        void Make()
        {
            if (ps != null) Destroy(ps.gameObject);
            ps = null;
            var e = EffectsSettings.Current;
            int n = Wanted;
            made = GraphicsQuality.Level;
            if (n <= 0) return;
            ps = ParticleKit.Make("Air specks", transform, n);
            if (ps == null) return;
            buffer = new ParticleSystem.Particle[n];
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
            main.startSize = new ParticleSystem.MinMaxCurve(e.moteSize * 0.5f, e.moteSize * 1.5f);
            main.startColor = e.moteColor;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.08f);
            var emission = ps.emission;
            emission.rateOverTime = n / 9f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(1f, e.moteRadius);
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.25f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            ps.Play();
            ps.Simulate(8f, true, false);   // start full, not empty
            ps.Play();
        }

        void LateUpdate()
        {
            if (made != GraphicsQuality.Level) Make();
            if (ps == null) return;
            var c = Commander.Instance;
            var cam = c != null && c.Eye != null ? c.Eye.transform : Camera.main != null ? Camera.main.transform : null;
            if (cam == null) return;
            ps.transform.position = cam.position;

            // The breathing air carries the specks (every third frame is plenty).
            var breath = BreathingCycle.Instance;
            if (breath == null || ++frame % 3 != 0) return;
            float follow = EffectsSettings.Current.moteBreathFollow, dt = Time.deltaTime * 3f;
            if (follow <= 0f || Mathf.Abs(breath.Flow) < 0.01f) return;
            int n = ps.GetParticles(buffer);
            for (int i = 0; i < n; i++)
                buffer[i].position += BreathingCycle.PushAt(buffer[i].position) * follow * dt;
            ps.SetParticles(buffer, n);
        }
    }
}
