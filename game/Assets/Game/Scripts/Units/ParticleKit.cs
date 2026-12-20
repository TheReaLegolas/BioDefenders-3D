using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Particle systems made in code (roadmap #17): the specks in the air (AirMotes) and coloured puffs on pops
    /// and kills (Effects.Burst). Uses EffectsSettings.particleMaterial with a soft round dot made at start.
    /// </summary>
    public static class ParticleKit
    {
        static Material material;
        static Texture2D dot;
        static bool looked;
        static ParticleSystem puffs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { material = null; dot = null; looked = false; puffs = null; }

        /// <summary>The shared particle material, or null when there is none (then no particles are made).</summary>
        public static Material Material
        {
            get
            {
                if (looked) return material;
                looked = true;
                var template = EffectsSettings.Current.particleMaterial;
                if (template == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (shader == null) return null;
                    template = new Material(shader);
                }
                material = new Material(template) { name = "Particles (made in code)" };
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", Dot);
                return material;
            }
        }

        /// <summary>A soft white dot, so a speck is round, not a square.</summary>
        static Texture2D Dot
        {
            get
            {
                if (dot != null) return dot;
                const int n = 32;
                dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Soft dot" };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                    }
                dot.SetPixels32(px);
                dot.Apply();
                return dot;
            }
        }

        /// <summary>A particle system with nothing switched on but the basics; the caller emits into it.</summary>
        public static ParticleSystem Make(string name, Transform parent, int max)
        {
            var mat = Material;
            if (mat == null) return null;
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(1, max);
            main.startSpeed = 0f;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        /// <summary>A coloured puff that spreads and fades (Medium/High graphics only).</summary>
        public static void Puff(Vector3 position, Color color, float size)
        {
            if (!GraphicsQuality.Puffs) return;
            if (puffs == null)
            {
                puffs = Make("Puffs", null, 400);
                if (puffs == null) return;
                var main = puffs.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
                main.gravityModifier = -0.05f;
                var fade = puffs.colorOverLifetime;
                fade.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                fade.color = g;
                var grow = puffs.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
                var drag = puffs.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.drag = 3f;
                puffs.Play();
            }
            int n = Mathf.Max(1, EffectsSettings.Current.puffCount);
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                p.position = position + Random.insideUnitSphere * size * 0.3f;
                p.velocity = Random.insideUnitSphere * (1.5f + size * 2f);
                p.startSize = size * Random.Range(0.25f, 0.5f);
                p.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
                puffs.Emit(p, 1);
            }
        }
    }
}
