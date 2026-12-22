using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>The air sacs swell and shrink with every breath (look only: the floor stays put for the NavMesh).</summary>
    public class InflatingRoom : MonoBehaviour
    {
        public List<Transform> parts = new List<Transform>();
        readonly List<Vector3> baseScales = new List<Vector3>();

        void Start() { foreach (var p in parts) baseScales.Add(p != null ? p.localScale : Vector3.one); }

        void Update()
        {
            var b = BreathingCycle.Instance;
            if (b == null) return;
            float k = 1f + AirwaySettings.Current.sacSwell * b.Fill01;
            for (int i = 0; i < parts.Count; i++) if (parts[i] != null) parts[i].localScale = baseScales[i] * k;
        }
    }
}
