using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// Builds the NavMesh (where units can walk) from the level when the match starts,
    /// and rebuilds it when a gate opens or closes. Put this on the level's root object:
    /// every mesh under it counts as floor or wall. Units and body cells must NOT be under it.
    /// (Runtime building avoids needing the AI Navigation package and a baked asset per level.)
    /// </summary>
    public class RuntimeNavMesh : MonoBehaviour
    {
        public static RuntimeNavMesh Instance { get; private set; }

        [Tooltip("Steepest slope units can walk up.")]
        public float maxSlope = 40f;
        public float agentRadius = 0.3f;
        public float agentHeight = 1f;
        public float stepHeight = 0.4f;
        [Tooltip("Smaller = more exact but slower to build.")]
        public float voxelSize = 0.15f;

        NavMeshData data;
        NavMeshDataInstance instance;
        bool rebuildRequested;
        AsyncOperation pending;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (instance.valid) instance.Remove();
            if (Instance == this) Instance = null;
        }

        NavMeshBuildSettings Settings()
        {
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = agentRadius;
            s.agentHeight = agentHeight;
            s.agentSlope = maxSlope;
            s.agentClimb = stepHeight;
            s.overrideVoxelSize = true;
            s.voxelSize = voxelSize;
            return s;
        }

        List<NavMeshBuildSource> CollectSources(out Bounds bounds)
        {
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(transform, ~0, NavMeshCollectGeometry.RenderMeshes, 0, new List<NavMeshBuildMarkup>(), sources);
            bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var r in GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            bounds.Expand(2f);
            return sources;
        }

        /// <summary>Build right now (used once at match start, before any unit spawns).</summary>
        public void BuildNow()
        {
            var sources = CollectSources(out var bounds);
            data = NavMeshBuilder.BuildNavMeshData(Settings(), sources, bounds, Vector3.zero, Quaternion.identity);
            if (instance.valid) instance.Remove();
            instance = NavMesh.AddNavMeshData(data);
        }

        /// <summary>Rebuild in the background soon (gates opening or closing).</summary>
        public static void RequestRebuild()
        {
            if (Instance != null) Instance.rebuildRequested = true;
        }

        void Update()
        {
            if (!rebuildRequested || data == null) return;
            if (pending != null && !pending.isDone) return;
            rebuildRequested = false;
            var sources = CollectSources(out var bounds);
            pending = NavMeshBuilder.UpdateNavMeshDataAsync(data, Settings(), sources, bounds);
        }
    }
}
