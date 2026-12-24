using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// Menu: Pathogen Commander → Core → Create core test scene.
    /// Makes the settings assets (only the ones that don't exist yet, so your tuning is kept)
    /// and a grey-box test map: three regions in a row, like the first part of the flu route.
    /// The map is ordinary GameObjects: move, resize and add things in the editor as you like.
    /// </summary>
    public static class CoreTestSetup
    {
        internal const string Root = "Assets/Game";
        internal const string DataDir = Root + "/Data";
        internal const string UnitDir = DataDir + "/Units";
        internal const string MatDir = Root + "/Materials";
        const string ScenePath = Root + "/Scenes/CoreTest.unity";

        // Greyed out in Play mode: Unity can't build or open scenes while the game runs.
        [MenuItem("Pathogen Commander/Core/Create core test scene", true)]
        static bool NotPlaying0() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Core/Create core test scene", priority = 20)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var mats = CreateMaterials();
            var config = CreateData(mats);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildLevel(config, mats);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(ScenePath);
            TeachingTexts.FillUnitCards();   // step 2.3: field notes, only where empty
            AssetDatabase.SaveAssets();
            Debug.Log("Core test scene created at " + ScenePath + ". Press Play.");
        }

        // Greyed out in Play mode: Unity can't build or open scenes while the game runs.
        [MenuItem("Pathogen Commander/Core/Open core test scene", true)]
        static bool NotPlaying1() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Core/Open core test scene", priority = 21)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { CreateScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        // ---------- Materials ----------

        internal class Mats { public Material unit, cell, infected, dead, floor, wall, ridge, mucus, gate, clear; }

        internal static Mats CreateMaterials()
        {
            Directory.CreateDirectory(MatDir);
            return new Mats
            {
                unit = Mat("Unit", Color.white, true),
                cell = Mat("Body cell", new Color(0.98f, 0.62f, 0.62f)),
                infected = Mat("Infected cell", new Color(0.62f, 0.22f, 0.7f)),
                dead = Mat("Dead cell", new Color(0.45f, 0.3f, 0.32f)),
                floor = Mat("Airway floor", new Color(0.85f, 0.42f, 0.48f)),
                wall = Mat("Airway wall", new Color(0.72f, 0.3f, 0.38f)),
                ridge = Mat("Turbinate ridge", new Color(0.8f, 0.36f, 0.44f)),
                mucus = Mat("Mucus", new Color(0.65f, 0.85f, 0.55f)),
                gate = Mat("Closed passage", new Color(0.35f, 0.12f, 0.2f)),
                clear = ClearMat("See-through"),
            };
        }

        internal static Material Mat(string name, Color color, bool instancing = false)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader) { color = color, enableInstancing = instancing };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>
        /// A transparent URP Lit material saved as an asset. Materials made only at runtime can lose
        /// their transparent shader variant in a web build (Unity strips variants nothing uses).
        /// </summary>
        internal static Material ClearMat(string name)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader) { color = new Color(1f, 1f, 1f, 0.3f) };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.5f);
            UnitVisuals.MakeTransparent(m);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------- Data assets ----------

        internal static T Asset<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;   // keep the team's tuning
            a = ScriptableObject.CreateInstance<T>();
            init(a);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        /// <summary>
        /// Brings a unit made before playtest 6 up to date once (its attack style, points), then never touches it again,
        /// so the team's later tuning in the Inspector is kept.
        /// </summary>
        internal static void Upgrade(UnitDefinition u, System.Action<UnitDefinition> apply)
        {
            if (u == null || u.dataVersion >= 1) return;
            apply(u);
            u.dataVersion = 1;
            EditorUtility.SetDirty(u);
        }

        internal static List<DamageMultiplier> Multipliers(params (DamageType, float)[] list)
        {
            var l = new List<DamageMultiplier>();
            foreach (var (t, m) in list) l.Add(new DamageMultiplier { type = t, multiplier = m });
            return l;
        }

        internal static GameConfig CreateData(Mats mats)
        {
            // Viruses: antibiotics do nothing to them (section 9.5).
            var flu = Asset<UnitDefinition>($"{UnitDir}/Flu virus.asset", u =>
            {
                u.displayName = "Flu virus"; u.formId = "flu_normal";
                u.team = Team.Red; u.microbeType = MicrobeType.Virus;
                u.color = new Color(0.95f, 0.3f, 0.55f); u.size = 0.55f;
                u.maxHealth = 10f; u.moveSpeed = 7f;
                u.damageMultipliers = Multipliers((DamageType.Antibiotic, 0f));
                u.infectsCells = true; u.startsUnlocked = true;
            });
            var mutant = Asset<UnitDefinition>($"{UnitDir}/Mutant flu virus.asset", u =>
            {
                u.displayName = "Mutant flu virus"; u.formId = "flu_mutant";
                u.team = Team.Red; u.microbeType = MicrobeType.Virus;
                u.color = new Color(1f, 0.62f, 0.15f); u.size = 0.55f;
                u.maxHealth = 10f; u.moveSpeed = 7f;
                u.damageMultipliers = Multipliers((DamageType.Antibiotic, 0f));
                u.infectsCells = true; u.startsUnlocked = false;
                u.lockedReason = "Buy the Mutant virus mutation (Tab).";
            });
            var macrophage = Asset<UnitDefinition>($"{UnitDir}/Macrophage.asset", u =>
            {
                u.displayName = "Macrophage"; u.formId = "macrophage";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Phagocyte;
                u.color = new Color(0.96f, 0.95f, 0.85f); u.size = 1.7f;
                u.maxHealth = 60f; u.moveSpeed = 3.2f;
                u.damageType = DamageType.Phagocytosis; u.damage = 999f; u.attackRange = 1.9f; u.digestTime = 0.8f; u.aggroRadius = 14f;
                u.cardText = "Macrophage. Big and slow, but it swallows any pathogen it reaches (phagocytosis).";
            });
            var neutrophil = Asset<UnitDefinition>($"{UnitDir}/Neutrophil.asset", u =>
            {
                u.displayName = "Neutrophil"; u.formId = "neutrophil";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Attacker;
                u.color = new Color(0.6f, 0.85f, 1f); u.size = 0.9f;
                u.maxHealth = 18f; u.moveSpeed = 7.5f;
                u.damageType = DamageType.Physical; u.damage = 6f; u.attackCooldown = 0.7f; u.attackRange = 1.6f; u.aggroRadius = 16f;
                u.lifetime = 35f; u.commanderDamage = 5f;
                u.cardText = "Neutrophil. The first responder: fast and many, but it dies within a short time.";
            });
            var killerT = Asset<UnitDefinition>($"{UnitDir}/Killer T cell.asset", u =>
            {
                u.displayName = "Killer T cell"; u.formId = "killer_t";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.KillerT;
                u.color = new Color(0.3f, 0.9f, 0.5f); u.size = 1.1f;
                u.maxHealth = 40f; u.moveSpeed = 5f;
                u.damageType = DamageType.KillerT; u.damage = 10f; u.attackCooldown = 1f; u.attackRange = 2f; u.aggroRadius = 30f;
                u.cardText = "Killer T cell. It ignores free viruses and destroys infected cells: your factories.";
            });
            var antibody = Asset<UnitDefinition>($"{UnitDir}/Antibodies.asset", u =>
            {
                u.displayName = "Antibodies"; u.formId = "antibody";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Antibody;
                u.color = new Color(1f, 0.95f, 0.35f); u.size = 0.45f;
                u.maxHealth = 6f; u.moveSpeed = 8f;
                u.damageType = DamageType.Antibody; u.damage = 10f; u.attackCooldown = 0.6f; u.attackRange = 1.4f; u.aggroRadius = 18f;
                u.lifetime = 40f;
                u.cardText = "Antibodies. Each kind fits one shape: they hit the form they were made for hard, and others barely at all.";
            });

            // New in playtest 6: immune cells that fight like enemies in a shooter, each based on the real cell.
            var plasma = Asset<UnitDefinition>($"{UnitDir}/Plasma cell.asset", u =>
            {
                u.displayName = "Plasma cell"; u.formId = "plasma_cell";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Shooter;
                u.color = new Color(0.68f, 0.5f, 1f); u.size = 1.2f;
                u.maxHealth = 35f; u.moveSpeed = 3.5f; u.aggroRadius = 40f;
                u.damageType = DamageType.Antibody; u.damage = 0f;
                u.cardText = "Plasma cell. A B cell that turned into an antibody factory. It fires antibodies from far away: watch for the yellow aim line and step aside.";
            });
            var mast = Asset<UnitDefinition>($"{UnitDir}/Mast cell.asset", u =>
            {
                u.displayName = "Mast cell"; u.formId = "mast_cell";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Shooter;
                u.color = new Color(1f, 0.55f, 0.45f); u.size = 1.1f;
                u.maxHealth = 30f; u.moveSpeed = 3.2f; u.aggroRadius = 26f;
                u.damage = 0f;
                u.cardText = "Mast cell. It sits in the airway lining and releases histamine: the tissue swells and throws you back. Keep moving.";
            });

            // Step 2.2b: the dendritic cell carries a sample to the lymph node (section 12.3).
            var dendritic = Asset<UnitDefinition>($"{UnitDir}/Dendritic cell.asset", u =>
            {
                u.displayName = "Dendritic cell"; u.formId = "dendritic_cell";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Carrier;
                u.color = new Color(1f, 0.78f, 0.95f); u.size = 1.1f;
                u.maxHealth = 30f; u.moveSpeed = 6f; u.aggroRadius = 45f; u.attackRange = 1.6f;
                u.damage = 0f; u.pointsOnKill = 1f; u.dataVersion = 1;
                u.cardText = "Dendritic cell. It grabs a piece of the virus and runs to the lymph node, where the body learns your shape. Catch it to delay the antibodies.";
            });

            Upgrade(neutrophil, u =>
            {
                u.attack = EnemyAttack.GranuleBurst; u.attackReach = 9f; u.attackWindup = 0.45f; u.attackRecharge = 2.6f;
                u.shotDamage = 4f; u.shotSpeed = 26f; u.shotCount = 5; u.shotSpread = 8f;
                u.netChance = 0.25f; u.netRadius = 3.5f; u.netDuration = 6f; u.netSlow = 0.4f;
                u.pointsOnKill = 0.2f;
                u.cardText = "Neutrophil. The first responder: it bursts out granules at close range, and throws NETs (sticky webs) that slow you and trap viruses.";
            });
            Upgrade(macrophage, u =>
            {
                u.attack = EnemyAttack.Grab; u.attackReach = 3.2f; u.attackWindup = 0.6f; u.attackRecharge = 6f;
                u.shotDamage = 8f; u.grabSeconds = 2f; u.pointsOnKill = 0.5f;
                u.cardText = "Macrophage. Big and slow. It swallows any virus it reaches and grabs you too: hit it (Q) to break free.";
            });
            Upgrade(killerT, u =>
            {
                u.attack = EnemyAttack.Assassin; u.dashMultiplier = 2.2f; u.damage = 20f; u.pointsOnKill = 0.75f;
                u.cardText = "Killer T cell. An assassin: it ignores free viruses, dashes to infected cells (your factories) and kills them.";
            });
            Upgrade(antibody, u => { u.pointsOnKill = 0.05f; });
            Upgrade(plasma, u =>
            {
                u.attack = EnemyAttack.AntibodySniper; u.attackReach = 34f; u.attackWindup = 1.1f; u.attackRecharge = 3.2f;
                u.shotDamage = 14f; u.shotSpeed = 55f; u.pointsOnKill = 0.75f;
            });
            Upgrade(mast, u =>
            {
                u.attack = EnemyAttack.HistamineBlast; u.attackReach = 20f; u.attackWindup = 0.8f; u.attackRecharge = 4.5f;
                u.shotDamage = 12f; u.shotSpeed = 16f; u.blastRadius = 4f; u.blastKnockback = 12f; u.pointsOnKill = 0.5f;
            });

            var mutantMutation = Asset<MutationDefinition>($"{DataDir}/Mutations/Mutant virus.asset", m =>
            {
                m.displayName = "Mutant virus"; m.id = "mutant_virus"; m.cost = 2; m.unlocksForm = mutant;
                m.description = "A change in the surface shape. Antibodies made for the old shape barely recognise it. Key 2.";
            });

            var commander = Asset<CommanderSettings>($"{DataDir}/Commander settings.asset", c => { });
            var rules = Asset<MatchRules>($"{DataDir}/Match rules.asset", r => { });
            var waves = Asset<WaveSettings>($"{DataDir}/Wave settings.asset", w =>
            {
                w.entries = new List<WaveEntry>
                {
                    new WaveEntry { unit = neutrophil, firstDay = 1, baseCount = 6, extraPerDay = 2.5f, maxCount = 40 },
                    new WaveEntry { unit = macrophage, firstDay = 1, baseCount = 3, extraPerDay = 1f, maxCount = 14 },
                    // Adaptive immunity takes days to develop (section 7.4).
                    new WaveEntry { unit = killerT, firstDay = 5, baseCount = 3, extraPerDay = 1.5f, maxCount = 14 },
                    new WaveEntry { unit = antibody, firstDay = 6, baseCount = 8, extraPerDay = 3f, maxCount = 40 },
                };
                w.vaccineAntibody = antibody;
            });
            // Add the playtest 6 cells to existing wave settings. Mast cells live in the airway lining from the start;
            // plasma cells come with the adaptive response, like antibodies.
            bool wavesChanged = false;
            if (!waves.entries.Exists(e => e.unit == mast))
            { waves.entries.Add(new WaveEntry { unit = mast, firstDay = 2, baseCount = 1, extraPerDay = 0.5f, maxCount = 6 }); wavesChanged = true; }
            if (!waves.entries.Exists(e => e.unit == plasma))
            { waves.entries.Add(new WaveEntry { unit = plasma, firstDay = 6, baseCount = 2, extraPerDay = 0.7f, maxCount = 8 }); wavesChanged = true; }
            if (waves.dendriticUnit == null) { waves.dendriticUnit = dendritic; wavesChanged = true; }
            if (wavesChanged) EditorUtility.SetDirty(waves);
            // F switches strain now (playtest 6), not key 2.
            if (mutantMutation.description != null && mutantMutation.description.Contains("Key 2."))
            {
                mutantMutation.description = mutantMutation.description.Replace("Key 2.", "Press F to switch to it.");
                EditorUtility.SetDirty(mutantMutation);
            }

            var coreConfig = Asset<GameConfig>($"{DataDir}/Game config (core test).asset", g =>
            {
                g.routeId = "flu"; g.routeName = "Droplet: flu";
                g.commander = commander; g.rules = rules; g.waves = waves;
                g.playerForms = new List<UnitDefinition> { flu, mutant };
                g.mutations = new List<MutationDefinition> { mutantMutation };
                g.unitMaterial = mats.unit; g.cellMaterial = mats.cell; g.infectedCellMaterial = mats.infected; g.deadCellMaterial = mats.dead;
            });
            if (coreConfig.transparentMaterial == null && mats.clear != null)
            {
                coreConfig.transparentMaterial = mats.clear;
                EditorUtility.SetDirty(coreConfig);
            }
            return coreConfig;
        }

        // ---------- The grey-box level ----------

        const float WallHeight = 7f;

        static void BuildLevel(GameConfig config, Mats mats)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.24f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.25f, 0.08f, 0.12f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 110f;

            var sun = new GameObject("Soft light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.7f;
            sun.color = new Color(1f, 0.85f, 0.85f);
            sun.transform.rotation = Quaternion.Euler(60f, 30f, 0f);

            var level = new GameObject("Level (floor and walls: the NavMesh is built from this)");
            level.AddComponent<RuntimeNavMesh>();
            var cellsRoot = new GameObject("Body cells").transform;
            var regionsRoot = new GameObject("Regions").transform;

            // Region 0: nasal cavity. Wide, with three ridges (the turbinates) and a mucus floor.
            Room(level.transform, mats, "Nasal cavity", 0f, 40f, 24f);
            for (int i = 0; i < 3; i++)
                Box(level.transform, mats.ridge, $"Turbinate ridge {i + 1}", new Vector3(-6f + i * 6f, 0.6f, 24f), new Vector3(1.6f, 1.2f, 14f));
            var mucus = new GameObject("Mucus floor (cilia push toward the nostril)");
            mucus.transform.position = new Vector3(0f, 0.5f, 10f);
            mucus.transform.rotation = Quaternion.LookRotation(Vector3.back);
            mucus.AddComponent<BoxCollider>().size = new Vector3(20f, 1f, 8f);
            mucus.AddComponent<MucusZone>();
            Box(level.transform, mats.mucus, "Mucus (look)", new Vector3(0f, 0.02f, 10f), new Vector3(20f, 0.04f, 8f), collider: false);

            var gate0 = Passage(level.transform, mats, 40f, 46f, 6f);

            // Region 1: voice box. Narrow: lead 14 viruses through (a "cross" region).
            Room(level.transform, mats, "Voice box", 46f, 70f, 10f);
            Box(level.transform, mats.ridge, "Vocal fold (left)", new Vector3(-3.2f, 0.8f, 58f), new Vector3(2.5f, 1.6f, 3f));
            Box(level.transform, mats.ridge, "Vocal fold (right)", new Vector3(3.2f, 0.8f, 58f), new Vector3(2.5f, 1.6f, 3f));
            var gate1 = Passage(level.transform, mats, 70f, 76f, 6f);

            // Region 2: windpipe. Long, ringed.
            Room(level.transform, mats, "Windpipe", 76f, 120f, 14f);
            for (int i = 0; i < 6; i++)
                Box(level.transform, mats.ridge, $"Cartilage ring {i + 1}", new Vector3(0f, WallHeight - 0.5f, 82f + i * 6.5f), new Vector3(14f, 0.6f, 0.8f));

            // Cells along the walls of the infect regions.
            Cells(cellsRoot, mats, 0f, 40f, 24f, 16, 5f);
            Cells(cellsRoot, mats, 76f, 120f, 14f, 20, 80f);

            var r0 = MakeRegion(regionsRoot, "Nasal cavity", 0, RegionKind.InfectCells, 0f, 43f, 24f, gate0,
                "Ali is sneezing.", "Infect cells in the nasal cavity");
            var r1 = MakeRegion(regionsRoot, "Voice box", 1, RegionKind.Cross, 43f, 73f, 10f, gate1,
                "Ali's voice is hoarse.", "Get viruses through the voice box");
            var r2 = MakeRegion(regionsRoot, "Windpipe", 2, RegionKind.InfectCells, 73f, 120f, 14f, null,
                "Ali has a dry cough and a sore throat. He's staying home.", "Infect cells in the windpipe");

            var goal = new GameObject("Far side of the voice box (cross goal)").transform;
            goal.SetParent(r1.transform, false);
            goal.position = new Vector3(0f, 0f, 66f);
            r1.crossGoal = goal; r1.crossRadius = 4f; r1.crossRequired = 14;

            Rally(r0, new Vector3(0f, 0f, 5f));
            Rally(r1, new Vector3(0f, 0f, 49f));
            Rally(r2, new Vector3(0f, 0f, 79f));
            Spawns(r0, new Vector3(-8f, 0f, 37f), new Vector3(8f, 0f, 37f), new Vector3(0f, 0f, 30f));
            Spawns(r1, new Vector3(-3f, 0f, 68f), new Vector3(3f, 0f, 68f));
            Spawns(r2, new Vector3(-4f, 0f, 116f), new Vector3(4f, 0f, 116f), new Vector3(0f, 0f, 100f));

            var start = new GameObject("Commander start").transform;
            start.position = new Vector3(0f, 0.1f, 3f);

            var sessionGo = new GameObject("Game session");
            var session = sessionGo.AddComponent<GameSession>();
            session.config = config;
            session.commanderStart = start;
            // (GameSession adds its WaveDirector by itself.)
            sessionGo.AddComponent<MatchLogger>();
            sessionGo.AddComponent<GameUI>();
            Selection.activeGameObject = sessionGo;
        }

        static GameObject Box(Transform parent, Material m, string name, Vector3 pos, Vector3 size, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static void Room(Transform level, Mats mats, string name, float z0, float z1, float width)
        {
            var room = new GameObject(name).transform;
            room.SetParent(level, false);
            float len = z1 - z0, cz = (z0 + z1) / 2f;
            Box(room, mats.floor, "Floor", new Vector3(0f, -0.25f, cz), new Vector3(width, 0.5f, len));
            Box(room, mats.wall, "Wall left", new Vector3(-width / 2f - 0.5f, WallHeight / 2f, cz), new Vector3(1f, WallHeight, len));
            Box(room, mats.wall, "Wall right", new Vector3(width / 2f + 0.5f, WallHeight / 2f, cz), new Vector3(1f, WallHeight, len));
            // End walls with an opening in the middle (6 m) for the passages.
            float side = (width - 6f) / 2f;
            if (side > 0.1f)
            {
                foreach (float z in new[] { z0, z1 })
                {
                    Box(room, mats.wall, "End wall", new Vector3(-(3f + side / 2f), WallHeight / 2f, z), new Vector3(side, WallHeight, 1f));
                    Box(room, mats.wall, "End wall", new Vector3(3f + side / 2f, WallHeight / 2f, z), new Vector3(side, WallHeight, 1f));
                }
            }
            if (z0 <= 0.01f) Box(room, mats.wall, "Back wall (nostril)", new Vector3(0f, WallHeight / 2f, z0 - 0.5f), new Vector3(width, WallHeight, 1f));
            if (z1 >= 119.9f) Box(room, mats.wall, "Far wall (to the bronchi, later)", new Vector3(0f, WallHeight / 2f, z1 + 0.5f), new Vector3(width, WallHeight, 1f));
        }

        static GameObject Passage(Transform level, Mats mats, float z0, float z1, float width)
        {
            var p = new GameObject($"Passage {z0:0}-{z1:0}").transform;
            p.SetParent(level, false);
            float cz = (z0 + z1) / 2f, len = z1 - z0;
            Box(p, mats.floor, "Floor", new Vector3(0f, -0.25f, cz), new Vector3(width, 0.5f, len));
            Box(p, mats.wall, "Wall left", new Vector3(-width / 2f - 0.5f, WallHeight / 2f, cz), new Vector3(1f, WallHeight, len));
            Box(p, mats.wall, "Wall right", new Vector3(width / 2f + 0.5f, WallHeight / 2f, cz), new Vector3(1f, WallHeight, len));
            var gate = Box(p, mats.gate, "Gate (opens when the region before it is captured)", new Vector3(0f, WallHeight / 2f, cz), new Vector3(width, WallHeight, 0.8f));
            gate.isStatic = false;
            return gate;
        }

        static void Cells(Transform root, Mats mats, float z0, float z1, float width, int count, float seedZ)
        {
            var rnd = new System.Random(Mathf.RoundToInt(seedZ * 31));
            for (int i = 0; i < count; i++)
            {
                bool left = i % 2 == 0;
                float z = Mathf.Lerp(z0 + 3f, z1 - 3f, (i + 0.5f) / count);
                float x = (width / 2f - 1.6f - (float)rnd.NextDouble() * 2.5f) * (left ? -1f : 1f);
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Body cell";
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x, 0.8f, z);
                go.transform.localScale = Vector3.one * 1.6f;
                go.GetComponent<Renderer>().sharedMaterial = mats.cell;
                go.AddComponent<HostCell>();
            }
        }

        static Region MakeRegion(Transform root, string name, int order, RegionKind kind, float z0, float z1, float width,
            GameObject gate, string symptom, string goal)
        {
            var go = new GameObject($"Region {order}: {name}");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, 3f, (z0 + z1) / 2f);
            go.AddComponent<BoxCollider>().size = new Vector3(width + 2f, 10f, z1 - z0);
            var r = go.AddComponent<Region>();
            r.displayName = name; r.order = order; r.kind = kind;
            r.gateToNext = gate; r.symptomLine = symptom; r.goalText = goal;
            return r;
        }

        static void Rally(Region r, Vector3 p)
        {
            var t = new GameObject("Rally point").transform;
            t.SetParent(r.transform, false);
            t.position = p;
            r.rallyPoint = t;
        }

        static void Spawns(Region r, params Vector3[] points)
        {
            foreach (var p in points)
            {
                var t = new GameObject("Immune spawn").transform;
                t.SetParent(r.transform, false);
                t.position = p;
                r.immuneSpawnPoints.Add(t);
            }
        }

        internal static void AddToBuild(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
