using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// A body cell on the airway wall. Once a virus gets in, it swells and releases new
    /// viruses every few seconds (a "factory"), until it has released its last batch.
    /// </summary>
    public class HostCell : MonoBehaviour
    {
        public static readonly List<HostCell> All = new List<HostCell>();

        public Material infectedMaterial;
        public float releaseInterval = 4f;
        public int maxReleases = 6;

        public bool Infected { get; private set; }
        public Vector3 FloorPoint { get; private set; }

        Renderer rend;
        Vector3 baseScale;
        float nextRelease;
        int released;

        public static int InfectedCount
        {
            get { int n = 0; foreach (var c in All) if (c.Infected) n++; return n; }
        }

        void Awake()
        {
            All.Add(this);
            rend = GetComponent<Renderer>();
            baseScale = transform.localScale;
            FloorPoint = transform.position;
        }

        void Start()
        {
            if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas))
                FloorPoint = hit.position;
        }

        void OnDestroy() => All.Remove(this);

        public void Infect()
        {
            if (Infected) return;
            Infected = true;
            rend.sharedMaterial = infectedMaterial;
            nextRelease = Time.time + releaseInterval;
        }

        void Update()
        {
            if (!Infected) return;

            float fullness = released / (float)maxReleases;
            float pulse = released < maxReleases ? 0.05f * Mathf.Sin(Time.time * 6f) : 0f;
            transform.localScale = baseScale * (1.15f + 0.25f * fullness + pulse);

            if (released >= maxReleases || Time.time < nextRelease) return;
            if (Unit.All.Count >= EngineTestBootstrap.Instance.factoryUnitCap) return;

            nextRelease = Time.time + releaseInterval;
            released++;
            EngineTestBootstrap.Instance.SpawnUnit(FloorPoint)?.SeekOrIdle();
        }
    }
}
