using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// Peristalsis: a squeezing wave pushes everything one way along the food pipe and the gut (it helps you along).
    /// Sets its MucusZone's push from GutSettings, in pulses. Ring look-parts pinch in time with it.
    /// </summary>
    [RequireComponent(typeof(MucusZone))]
    public class Peristalsis : MonoBehaviour
    {
        public List<Transform> rings = new List<Transform>();
        MucusZone zone;
        readonly List<Vector3> baseScales = new List<Vector3>();

        void Awake() => zone = GetComponent<MucusZone>();
        void Start() { foreach (var r in rings) baseScales.Add(r != null ? r.localScale : Vector3.one); }

        void Update()
        {
            var s = GutSettings.Current;
            float every = Mathf.Max(0.5f, s.peristalsisEvery);
            float wave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 2f * Mathf.PI / every)), 2f);
            zone.pushSpeed = AirwayClock.Running ? s.peristalsisPush * (0.25f + 0.75f * wave) : 0f;
            for (int i = 0; i < rings.Count && i < baseScales.Count; i++)
            {
                if (rings[i] == null) continue;
                // The squeeze travels along the rings, one after the other.
                float local = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 2f * Mathf.PI / every - i * 0.6f)), 4f);
                var b = baseScales[i];
                rings[i].localScale = new Vector3(b.x * (1f - 0.25f * local), b.y, b.z * (1f - 0.25f * local));
            }
        }
    }
}
