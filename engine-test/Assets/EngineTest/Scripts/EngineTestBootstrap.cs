using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// Builds the whole engine test when the scene starts: the airway tube, its NavMesh,
    /// the commander, host cells, macrophages, the starting army and the performance HUD.
    /// The scene itself only holds this one object (made by the "Pathogen Commander" menu).
    /// </summary>
    public class EngineTestBootstrap : MonoBehaviour
    {
        public static EngineTestBootstrap Instance { get; private set; }

        [Header("Materials (filled in by the setup menu)")]
        public Material tubeMaterial;
        public Material mucusMaterial;
        public Material cellMaterial;
        public Material infectedCellMaterial;
        public Material unitMaterial;
        public Material macrophageMaterial;

        [Header("Airway")]
        public float tubeLength = 160f;
        public float tubeRadius = 6f;
        public float bendAmplitude = 8f;
        public float bendWavelength = 80f;
        [Tooltip("Stretch of the tube (from z to z) with a mucus floor that the cilia sweep back toward the start.")]
        public Vector2 mucusRange = new Vector2(60f, 80f);
        public float mucusPush = 3f;

        [Header("Population")]
        public int startingUnits = 30;
        public int cellCount = 36;
        public int macrophageCount = 6;
        [Tooltip("Infected cells stop releasing new viruses once this many units exist.")]
        public int factoryUnitCap = 300;

        // How far from straight down the floor is walkable (the NavMesh allows up to 40° slopes).
        public const float FloorHalfAngle = 32f;

        Mesh sphereMesh;
        readonly List<MeshFilter> airwayPieces = new List<MeshFilter>();
        NavMeshDataInstance navMeshInstance;
        Transform unitRoot, cellRoot, enemyRoot;

        void Awake()
        {
            Instance = this;
            // Clear leftovers in case Unity keeps static values between Play sessions.
            Unit.All.Clear();
            HostCell.All.Clear();
            Macrophage.Eaten = 0;
            Macrophage.Paused = false;

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            unitRoot = new GameObject("Units").transform;
            cellRoot = new GameObject("Cells").transform;
            enemyRoot = new GameObject("Immune cells").transform;

            SetupLookAndLight();
            BuildAirway();
            BuildNavMesh();
            SpawnCommander();
            SpawnCells();
            SpawnMacrophages();
            SpawnStartingArmy();
            gameObject.AddComponent<PerfHud>();
        }

        void OnDestroy()
        {
            if (navMeshInstance.valid) navMeshInstance.Remove();
            Unit.All.Clear();
            HostCell.All.Clear();
        }

        // ---------- airway shape ----------

        public Vector3 Center(float z) =>
            new Vector3(bendAmplitude * Mathf.Sin(z * 2f * Mathf.PI / bendWavelength), tubeRadius, z);

        public Vector3 Tangent(float z)
        {
            float dx = bendAmplitude * (2f * Mathf.PI / bendWavelength) * Mathf.Cos(z * 2f * Mathf.PI / bendWavelength);
            return new Vector3(dx, 0f, 1f).normalized;
        }

        public Vector3 Right(float z) => Vector3.Cross(Vector3.up, Tangent(z)).normalized;

        /// Point on the tube wall at height z, at an angle from straight down (0 = bottom).
        public Vector3 WallPoint(float z, float degreesFromBottom, float radiusFactor)
        {
            float t = (-90f + degreesFromBottom) * Mathf.Deg2Rad;
            return Center(z) + tubeRadius * radiusFactor * (Mathf.Cos(t) * Right(z) + Mathf.Sin(t) * Vector3.up);
        }

        /// Finds the walkable floor nearest to any point inside the tube (never the ceiling).
        public bool TryFloorPoint(Vector3 p, out Vector3 result)
        {
            float z = Mathf.Clamp(p.z, 2f, tubeLength - 2f);
            Vector3 d = p - Center(z);
            float angle = Mathf.Atan2(Vector3.Dot(d, Vector3.up), Vector3.Dot(d, Right(z))) * Mathf.Rad2Deg;
            float fromBottom = Mathf.Clamp(Mathf.DeltaAngle(-90f, angle), -FloorHalfAngle, FloorHalfAngle);
            Vector3 q = WallPoint(z, fromBottom, 0.97f);
            if (NavMesh.SamplePosition(q, out var hit, 3f, NavMesh.AllAreas)) { result = hit.position; return true; }
            result = q;
            return false;
        }

        public Vector3 RandomFloorPoint() => RandomFloorPointNear(new Vector3(0f, 0f, tubeLength * 0.5f), tubeLength);

        public Vector3 RandomFloorPointNear(Vector3 pos, float range)
        {
            float z = Mathf.Clamp(pos.z + Random.Range(-range, range), 4f, tubeLength - 4f);
            TryFloorPoint(WallPoint(z, Random.Range(-FloorHalfAngle, FloorHalfAngle), 0.9f), out var p);
            return p;
        }

        /// Cilia move mucus back toward the start of the airway (out of the body).
        public Vector3 MucusPushAt(Vector3 pos)
        {
            if (pos.z < mucusRange.x || pos.z > mucusRange.y) return Vector3.zero;
            return -Tangent(pos.z) * mucusPush;
        }

        // ---------- world building ----------

        void SetupLookAndLight()
        {
            var fogColor = new Color(0.22f, 0.06f, 0.09f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.36f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 95f;

            var sun = new GameObject("Soft light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.7f;
            sun.color = new Color(1f, 0.9f, 0.88f);
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(65f, 25f, 0f);
        }

        void BuildAirway()
        {
            var root = new GameObject("Airway").transform;
            float a = Mathf.Clamp(mucusRange.x, 1f, tubeLength - 2f);
            float b = Mathf.Clamp(mucusRange.y, a + 1f, tubeLength - 1f);
            AddAirwayPiece(root, "Airway start", 0f, a, tubeMaterial, true, false);
            AddAirwayPiece(root, "Mucus stretch", a, b, mucusMaterial, false, false);
            AddAirwayPiece(root, "Airway end", b, tubeLength, tubeMaterial, false, true);
        }

        void AddAirwayPiece(Transform root, string name, float z0, float z1, Material mat, bool capStart, bool capEnd)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = AirwayTube.Build(Center, Right, z0, z1, tubeRadius, 2f, 28, capStart, capEnd);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            airwayPieces.Add(mf);
        }

        void BuildNavMesh()
        {
            if (TryBuildNavMesh(false)) return;
            Debug.Log("[EngineTest] NavMesh was empty with inward faces; trying again with the faces flipped.");
            if (!TryBuildNavMesh(true))
                Debug.LogError("[EngineTest] Could not build a NavMesh inside the airway. Units won't be able to move.");
        }

        bool TryBuildNavMesh(bool flipped)
        {
            if (navMeshInstance.valid) navMeshInstance.Remove();

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.3f;
            settings.agentHeight = 1f;
            settings.agentSlope = 40f;
            settings.agentClimb = 0.5f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.15f;

            var sources = new List<NavMeshBuildSource>();
            foreach (var mf in airwayPieces)
            {
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = flipped ? AirwayTube.Flipped(mf.sharedMesh) : mf.sharedMesh,
                    transform = mf.transform.localToWorldMatrix,
                    area = 0
                });
            }

            var bounds = new Bounds(
                new Vector3(0f, tubeRadius, tubeLength * 0.5f),
                new Vector3(2f * (bendAmplitude + tubeRadius) + 4f, 2f * tubeRadius + 4f, tubeLength + 4f));
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data == null) return false;
            navMeshInstance = NavMesh.AddNavMeshData(data);

            // Check that the floor (not just the ceiling) can be walked on.
            Vector3 floor = WallPoint(tubeLength * 0.25f, 0f, 1f);
            return NavMesh.SamplePosition(floor, out _, 1f, NavMesh.AllAreas);
        }

        void SpawnCommander()
        {
            var player = new GameObject("Commander");
            TryFloorPoint(WallPoint(6f, 0f, 1f), out var start);
            player.transform.SetPositionAndRotation(start + Vector3.up * 1.05f, Quaternion.LookRotation(Tangent(6f)));

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.4f;

            var pivot = new GameObject("Eyes").transform;
            pivot.SetParent(player.transform, false);
            pivot.localPosition = new Vector3(0f, 0.7f, 0f);

            var cam = pivot.gameObject.AddComponent<Camera>();
            pivot.gameObject.tag = "MainCamera";
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 140f;
            cam.fieldOfView = 75f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            pivot.gameObject.AddComponent<AudioListener>();

            var lamp = new GameObject("Head lamp").AddComponent<Light>();
            lamp.transform.SetParent(pivot, false);
            lamp.type = LightType.Point;
            lamp.range = 30f;
            lamp.intensity = 2.2f;
            lamp.color = new Color(1f, 0.93f, 0.85f);
            lamp.shadows = LightShadows.None;

            // A simple launcher you can see in the corner of the screen.
            var launcher = MakeVisual(pivot, unitMaterial, new Vector3(0.12f, 0.28f, 0.12f), PrimitiveType.Cylinder);
            launcher.localPosition = new Vector3(0.32f, -0.28f, 0.6f);
            launcher.localRotation = Quaternion.Euler(80f, 0f, 0f);

            var commander = player.AddComponent<FirstPersonCommander>();
            commander.cameraPivot = pivot;
        }

        void SpawnCells()
        {
            for (int i = 0; i < cellCount; i++)
            {
                float z = Mathf.Lerp(14f, tubeLength - 8f, i / Mathf.Max(1f, cellCount - 1f)) + Random.Range(-2f, 2f);
                Vector3 pos = WallPoint(z, Random.Range(-28f, 28f), 0.93f);
                var go = new GameObject("Host cell");
                go.transform.SetParent(cellRoot, false);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * 1.6f;
                go.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = cellMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                var cell = go.AddComponent<HostCell>();
                cell.infectedMaterial = infectedCellMaterial;
            }
        }

        void SpawnMacrophages()
        {
            for (int i = 0; i < macrophageCount; i++)
            {
                float z = Mathf.Lerp(30f, tubeLength - 10f, i / Mathf.Max(1f, macrophageCount - 1f));
                if (!TryFloorPoint(WallPoint(z, 0f, 1f), out var pos)) continue;
                var go = new GameObject("Macrophage");
                go.transform.SetParent(enemyRoot, false);
                go.transform.position = pos;
                var vis = MakeVisual(go.transform, macrophageMaterial, Vector3.one * 2.2f, PrimitiveType.Sphere);
                vis.localPosition = new Vector3(0f, 1.1f, 0f);
                var agent = go.AddComponent<NavMeshAgent>();
                agent.radius = 0.9f;
                agent.height = 2.2f;
                agent.speed = 3.2f;
                agent.acceleration = 10f;
                agent.angularSpeed = 240f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                go.AddComponent<Macrophage>();
            }
        }

        void SpawnStartingArmy()
        {
            Vector3 p = FirstPersonCommander.Instance.transform.position;
            for (int i = 0; i < startingUnits; i++)
            {
                Vector2 r = Random.insideUnitCircle * 3f;
                SpawnUnit(p + new Vector3(r.x, 0f, r.y))?.Follow();
            }
        }

        // ---------- spawning (used by cells and the benchmark) ----------

        public Unit SpawnUnit(Vector3 near)
        {
            if (!NavMesh.SamplePosition(near, out var hit, 4f, NavMesh.AllAreas)) return null;
            var go = new GameObject("Virus");
            go.transform.SetParent(unitRoot, false);
            go.transform.position = hit.position;
            var vis = MakeVisual(go.transform, unitMaterial, Vector3.one * 0.45f, PrimitiveType.Sphere);
            vis.localPosition = new Vector3(0f, 0.25f, 0f);

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.25f;
            agent.height = 0.5f;
            agent.speed = 5.5f;
            agent.acceleration = 25f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = 0.3f;
            agent.autoBraking = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            return go.AddComponent<Unit>();
        }

        /// Spawns wandering units all over the airway. Returns how many were made.
        public int SpawnWanderers(int count)
        {
            int made = 0;
            for (int i = 0; i < count; i++)
            {
                var u = SpawnUnit(RandomFloorPoint());
                if (u == null) continue;
                u.Wander();
                made++;
            }
            return made;
        }

        public void ClearUnits()
        {
            foreach (var u in Unit.All.ToArray()) Destroy(u.gameObject);
        }

        Transform MakeVisual(Transform parent, Material mat, Vector3 scale, PrimitiveType shape)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            Mesh mesh = sphereMesh;
            if (shape != PrimitiveType.Sphere)
            {
                var tmp = GameObject.CreatePrimitive(shape);
                mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }
    }
}
