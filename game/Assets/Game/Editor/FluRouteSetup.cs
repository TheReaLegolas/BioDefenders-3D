using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// Menu: Pathogen Commander → Flu → Create flu route scene.
    /// Builds the flu route's grey-box airway (design doc section 10.1): 9 areas in 3 acts,
    /// going downhill from the nostril to the air sacs.
    ///   Act 1, the nose:   Nostril (nose hairs) → Nasal cavity (turbinates, mucus) → Back of the nose
    ///   Act 2, the throat: Throat → Voice box (lead 14 viruses through) → Windpipe (mucus escalator)
    ///   Act 3, the lungs:  Bronchi (right one wider) → Bronchioles → Air sacs (alveolar macrophages)
    /// Everything is plain boxes so the team can reshape it in the editor; real models come later.
    /// Settings assets are only created if missing, so tuning is kept.
    /// </summary>
    public static partial class FluRouteSetup
    {
        const string ScenePath = "Assets/Game/Scenes/Flu.unity";
        const float H = 7f;          // wall height
        const float Y1 = 0f, Y2 = -4f, Y3 = -8f;   // floor height of acts 1, 2, 3: the airway goes down

        static CoreTestSetup.Mats mats;
        static Material warned;
        static Transform level, cellsRoot, regionsRoot;
        static System.Random rnd;

        // Greyed out in Play mode: Unity can't build or open scenes while the game runs.
        [MenuItem("Pathogen Commander/Flu/Create flu route scene", true)]
        static bool NotPlaying0() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Flu/Create flu route scene", priority = 10)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareMaterials();
            var config = CreateFluData();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rnd = new System.Random(2204);
            BuildAirway(config);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            CoreTestSetup.AddToBuild(ScenePath);
            TeachingTexts.FillUnitCards();   // step 2.3: field notes, only where empty
            AssetDatabase.SaveAssets();
            Debug.Log("Flu route scene created at " + ScenePath + ". Press Play.");
        }

        static void PrepareMaterials()
        {
            mats = CoreTestSetup.CreateMaterials();
            warned = CoreTestSetup.Mat("Warned cell (interferon)", new Color(0.3f, 0.7f, 1f));
            // A clear, glowing blue, so warned cells stand out from the pink ones even in the red light.
            // (Set every time: it's a look, not a tuning number.)
            var blue = new Color(0.3f, 0.7f, 1f);
            warned.color = blue;
            if (warned.HasProperty("_BaseColor")) warned.SetColor("_BaseColor", blue);
            if (warned.HasProperty("_EmissionColor"))
            {
                warned.EnableKeyword("_EMISSION");
                warned.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                warned.SetColor("_EmissionColor", new Color(0.1f, 0.35f, 0.8f));
            }
            EditorUtility.SetDirty(warned);
        }

        // Greyed out in Play mode: Unity can't build or open scenes while the game runs.
        [MenuItem("Pathogen Commander/Flu/Open flu route scene", true)]
        static bool NotPlaying1() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Flu/Open flu route scene", priority = 11)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { CreateScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        // ================= Data =================

        static GameConfig CreateFluData()
        {
            var core = CoreTestSetup.CreateData(mats);   // units, rules, waves (shared with the core test)
            string dir = CoreTestSetup.DataDir, units = CoreTestSetup.UnitDir;

            var flu = core.playerForms[0];
            var mutant = core.playerForms.Count > 1 ? core.playerForms[1] : null;
            var drifted = CoreTestSetup.Asset<UnitDefinition>($"{units}/Drifted flu virus.asset", u =>
            {
                u.displayName = "Drifted flu virus"; u.formId = "flu_drifted";
                u.team = Team.Red; u.microbeType = MicrobeType.Virus;
                u.color = new Color(0.55f, 0.95f, 0.3f); u.size = 0.55f;
                u.maxHealth = 10f; u.moveSpeed = 7f;
                u.damageMultipliers = CoreTestSetup.Multipliers((DamageType.Antibiotic, 0f));
                u.infectsCells = true; u.startsUnlocked = false;
                u.lockedReason = "Buy the Second drift mutation (Tab).";
            });
            var alveolar = CoreTestSetup.Asset<UnitDefinition>($"{units}/Alveolar macrophage.asset", u =>
            {
                u.displayName = "Alveolar macrophage"; u.formId = "alveolar_macrophage";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Phagocyte;
                u.color = new Color(1f, 0.98f, 0.9f); u.size = 2.2f;
                u.maxHealth = 120f; u.moveSpeed = 2.6f;
                u.damageType = DamageType.Phagocytosis; u.damage = 999f; u.attackRange = 2.3f; u.digestTime = 0.7f; u.aggroRadius = 12f;
                u.cardText = "Alveolar macrophage. It lives in the air sacs and swallows anything that gets this deep.";
            });

            CoreTestSetup.Upgrade(alveolar, u =>
            {
                u.attack = EnemyAttack.Grab; u.attackReach = 3.8f; u.attackWindup = 0.6f; u.attackRecharge = 5f;
                u.shotDamage = 10f; u.grabSeconds = 2.5f; u.pointsOnKill = 1f;
            });

            // The act 3 boss (step 2.2b): a giant alveolar macrophage that guards the air sacs and calls neutrophils.
            var boss = CoreTestSetup.Asset<UnitDefinition>($"{units}/Giant alveolar macrophage (boss).asset", u =>
            {
                u.displayName = "Giant alveolar macrophage"; u.formId = "boss_alveolar_macrophage";
                u.team = Team.Blue; u.microbeType = MicrobeType.Immune; u.behavior = ImmuneBehavior.Phagocyte;
                u.color = new Color(1f, 0.92f, 0.8f); u.size = 4.2f; u.isBoss = true;
                u.maxHealth = 800f; u.moveSpeed = 2.4f;
                u.damageType = DamageType.Phagocytosis; u.damage = 999f; u.attackRange = 3.6f; u.digestTime = 0.5f; u.aggroRadius = 20f;
                u.attack = EnemyAttack.Grab; u.attackReach = 4.8f; u.attackWindup = 0.7f; u.attackRecharge = 5f;
                u.shotDamage = 14f; u.grabSeconds = 2.5f;
                u.summonUnit = AssetDatabase.LoadAssetAtPath<UnitDefinition>($"{units}/Neutrophil.asset");
                u.summonCount = 3; u.summonInterval = 14f;
                u.pointsOnKill = 5f; u.dataVersion = 1;
                u.cardText = "Giant alveolar macrophage. The boss of the air sacs: it swallows viruses, grabs you, and calls neutrophils. The slam only hurts it.";
            });

            // The flu mutation tree (section 8.4, from v3). Effects are in MutationDefinition.
            string md = dir + "/Mutations";
            var mMutant = CoreTestSetup.Asset<MutationDefinition>($"{md}/Mutant virus.asset", m => { m.displayName = "Mutant virus"; m.id = "mutant_virus"; m.cost = 2; m.unlocksForm = mutant; });
            var mFaster = CoreTestSetup.Asset<MutationDefinition>($"{md}/Faster copying.asset", m =>
            {
                m.displayName = "Faster copying"; m.id = "faster_copying"; m.cost = 2; m.factorySpeedBonus = 0.3f;
                m.description = "Infected cells copy your virus 30% faster.";
            });
            var mNa = CoreTestSetup.Asset<MutationDefinition>($"{md}/Neuraminidase boost.asset", m =>
            {
                m.displayName = "Neuraminidase boost"; m.id = "neuraminidase"; m.cost = 2; m.mucusResistance = 0.6f;
                m.description = "More neuraminidase, the enzyme that cuts through mucus. Mucus pushes your viruses back much less.";
            });
            var mQuick = CoreTestSetup.Asset<MutationDefinition>($"{md}/Quick release.asset", m =>
            {
                m.displayName = "Quick release"; m.id = "quick_release"; m.cost = 2; m.requires = mNa; m.firstReleaseBonus = 0.6f;
                m.description = "Neuraminidase also frees new viruses from the cell surface. The first new virus comes out much sooner.";
            });
            var mNs1 = CoreTestSetup.Asset<MutationDefinition>($"{md}/NS1 blocker.asset", m =>
            {
                m.displayName = "NS1 blocker"; m.id = "ns1"; m.cost = 3; m.interferonBlock = 0.6f;
                m.description = "The NS1 protein blocks the cell's interferon alarm. Neighbouring cells get a weaker, shorter warning.";
            });
            var mPb1 = CoreTestSetup.Asset<MutationDefinition>($"{md}/PB1-F2.asset", m =>
            {
                m.displayName = "PB1-F2"; m.id = "pb1_f2"; m.cost = 3; m.damageToPhagocytes = 15f;
                m.description = "The PB1-F2 protein harms immune cells. A macrophage that swallows one of your viruses gets hurt.";
            });
            var mBurst = CoreTestSetup.Asset<MutationDefinition>($"{md}/Burst copying.asset", m =>
            {
                m.displayName = "Burst copying"; m.id = "burst_copying"; m.cost = 4; m.requires = mFaster; m.extraReleases = 2;
                m.description = "Every infected cell releases 2 more viruses before it bursts.";
            });
            var mDeep = CoreTestSetup.Asset<MutationDefinition>($"{md}/Deep-lung grip.asset", m =>
            {
                m.displayName = "Deep-lung grip"; m.id = "deep_lung_grip"; m.cost = 3; m.extraReleasesDeepLung = 3;
                m.description = "Your virus binds to receptors found deep in the lungs. Infected cells in the bronchi, bronchioles and air sacs release 3 more viruses.";
            });
            var mDrift = CoreTestSetup.Asset<MutationDefinition>($"{md}/Second drift.asset", m =>
            {
                m.displayName = "Second drift"; m.id = "second_drift"; m.cost = 3; m.requires = mMutant; m.unlocksForm = drifted;
                m.description = "Small changes keep piling up (antigenic drift): a third shape the antibodies don't know. Key 3.";
            });
            // Two ways to get more viruses per cell: everywhere, or deep in the lungs. Pick one.
            if (mBurst.excludes == null) { mBurst.excludes = mDeep; EditorUtility.SetDirty(mBurst); }

            // Short card lines (filled in when empty, so text the team edited is kept).
            Short(mMutant, "A new shape antibodies don't know yet.");
            Short(mFaster, "Infected cells copy you 30% faster.");
            Short(mNa, "Mucus barely slows you down.");
            Short(mQuick, "New viruses leave cells much sooner.");
            Short(mNs1, "Weakens the cells' interferon alarm.");
            Short(mPb1, "Macrophages that eat you get hurt.");
            Short(mBurst, "+2 viruses from every infected cell.");
            Short(mDeep, "+3 viruses from cells deep in the lungs.");
            Short(mDrift, "A third shape: antibodies lose track again.");

            // Armour (playtest 6): flu's own ways of taking more hits.
            var aM1 = CoreTestSetup.Asset<MutationDefinition>($"{md}/Armour - M1 matrix.asset", m =>
            {
                m.displayName = "M1 matrix"; m.id = "armour_m1"; m.cost = 2; m.category = MutationCategory.Armour;
                m.commanderHealthBonus = 40f; m.unitHealthBonus = 0.25f;
                m.shortText = "+40 health for you, +25% for your viruses.";
                m.description = "The M1 protein forms a sturdy layer just under the virus's envelope. You get 40 more health, and your viruses (also the ones you already have) are a quarter tougher.";
            });
            var aGlycan = CoreTestSetup.Asset<MutationDefinition>($"{md}/Armour - Glycan shield.asset", m =>
            {
                m.displayName = "Glycan shield"; m.id = "armour_glycan"; m.cost = 3; m.category = MutationCategory.Armour;
                m.antibodyShield = 0.4f;
                m.shortText = "Antibodies hurt you 40% less.";
                m.description = "Flu can add sugar chains (glycans) to its hemagglutinin. They cover the spots antibodies grab, so antibodies and plasma cell shots hurt you and your viruses 40% less.";
            });
            var aPax = CoreTestSetup.Asset<MutationDefinition>($"{md}/Armour - PA-X shutoff.asset", m =>
            {
                m.displayName = "PA-X shutoff"; m.id = "armour_pax"; m.cost = 2; m.category = MutationCategory.Armour;
                m.stealth = 0.3f;
                m.shortText = "Immune cells notice you 30% later.";
                m.description = "The flu protein PA-X shuts down the infected cell's own genes, so fewer alarm signals get out. Immune cells notice you and your viruses only from 30% closer.";
            });

            // Weapons (section 8.6): one settings asset with the four guns and their specials (right click).
            // Since playtest 6 the guns are open from the start (later: achievements), so there are no weapon cards.
            var weapons = CoreTestSetup.Asset<WeaponSettings>($"{dir}/Weapon settings.asset", w => { });
            // Which achievement opens which gun (8.6): Claude's pick, filled in only where nothing is set yet.
            // It does nothing until "Guns From Achievements" is ticked.
            bool weaponsChanged = false;
            for (int i = 1; i < weapons.guns.Length && i < WeaponSettings.SuggestedUnlocks.Length; i++)
            {
                if (!string.IsNullOrEmpty(weapons.guns[i].unlockAchievement)) continue;
                weapons.guns[i].unlockAchievement = WeaponSettings.SuggestedUnlocks[i];
                weapons.guns[i].startsUnlocked = false;
                weaponsChanged = true;
            }
            if (weaponsChanged) EditorUtility.SetDirty(weapons);
            // Step 2.3: Ali's patient log (news ticker lines), editable by the team.
            var news = CoreTestSetup.Asset<NewsSettings>($"{dir}/News settings.asset", n => { });
            // Defense mode (design 14, plan_step_4.md parts 1-3): your immune army, the shop and the flu waves.
            var defense = CoreTestSetup.Asset<DefenseSettings>($"{dir}/Defense settings.asset", d =>
            {
                UnitDefinition U(string file) => AssetDatabase.LoadAssetAtPath<UnitDefinition>($"{units}/{file}.asset");
                d.army = new List<DefenseRecruit>
                {
                    new DefenseRecruit { unit = U("Neutrophil"), count = 3, cost = 3, firstDay = 1 },
                    new DefenseRecruit { unit = U("Macrophage"), count = 2, cost = 5, firstDay = 1 },
                    // Adaptive cells come later (design 9.2), and only after a sample reached the lymph node (12.3).
                    new DefenseRecruit { unit = U("Killer T cell"), count = 2, cost = 8, firstDay = 5, needsCarry = true },
                    new DefenseRecruit { unit = U("Antibodies"), count = 6, cost = 6, firstDay = 6, needsCarry = true },
                };
                d.startingCounts = new[] { 10, 2 };
                d.waves = new List<DefenseWaveEntry>
                {
                    new DefenseWaveEntry { virus = flu, firstDay = 1, lastDay = 99, baseCount = 6, extraPerDay = 3f, maxCount = 30 },
                    new DefenseWaveEntry { virus = mutant, firstDay = 4, lastDay = 99, baseCount = 3, extraPerDay = 2f, maxCount = 16 },
                };
            });

            // After playtest 6b the HA hook became an item on E; gun 1's right click is now the budding burst.
            if (weapons.guns != null && weapons.guns.Length > 0 && weapons.guns[0].special == WeaponKind.Hook)
            {
                weapons.guns[0].special = WeaponKind.Budding;
                EditorUtility.SetDirty(weapons);
            }

            var config = CoreTestSetup.Asset<GameConfig>($"{dir}/Game config (flu).asset", g =>
            {
                g.routeId = "flu"; g.routeName = "Droplet: flu";
                g.commander = core.commander; g.rules = core.rules; g.waves = core.waves;
                g.playerForms = new List<UnitDefinition> { flu, mutant, drifted };
                g.mutations = new List<MutationDefinition> { mMutant, mFaster, mNa, mQuick, mNs1, mPb1, mBurst, mDeep, mDrift };
                g.unitMaterial = mats.unit; g.cellMaterial = mats.cell; g.infectedCellMaterial = mats.infected;
                g.deadCellMaterial = mats.dead; g.warnedCellMaterial = warned;
                g.actNames = new[] { "Getting in", "Spreading", "The body fights back" };
                g.actPlaces = new[] { "The nose", "The throat", "The lungs" };
            });
            // Bring an existing config up to date without touching what the team tuned: add what's missing.
            bool changed = false;
            if (config.weapons == null) { config.weapons = weapons; changed = true; }
            if (config.news == null) { config.news = news; changed = true; }
            if (config.defense == null) { config.defense = defense; changed = true; }
            if (config.transparentMaterial == null && mats.clear != null) { config.transparentMaterial = mats.clear; changed = true; }
            if (config.boss == null) { config.boss = boss; changed = true; }
            if (config.effects == null) { config.effects = EffectsAsset(); changed = true; }
            else if (config.effects.particleMaterial == null) { config.effects.particleMaterial = ParticleMaterial(); EditorUtility.SetDirty(config.effects); }
            // The old weapon cards (before playtest 6) come out of the mutation screen.
            if (config.mutations.RemoveAll(m => m == null || m.unlocksWeapon != WeaponKind.None) > 0) changed = true;
            foreach (var m in new[] { aM1, aGlycan, aPax })
                if (!config.mutations.Contains(m)) { config.mutations.Add(m); changed = true; }
            if (changed) EditorUtility.SetDirty(config);
            return config;
        }

        static void Short(MutationDefinition m, string text)
        {
            if (!string.IsNullOrEmpty(m.shortText)) return;
            m.shortText = text;
            EditorUtility.SetDirty(m);
        }

        // ================= Level =================

        static void BuildAirway(GameConfig config)
        {
            var acts = LightAndRoots();
            BuildOldAirway(config, acts);
        }

        /// <summary>The red airway light, fog, and the level / cells / regions roots with one child per act.</summary>
        static Transform[] LightAndRoots()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.22f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.22f, 0.07f, 0.1f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 95f;

            var sun = new GameObject("Soft light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.65f;
            sun.color = new Color(1f, 0.85f, 0.85f);
            sun.transform.rotation = Quaternion.Euler(60f, 30f, 0f);

            level = new GameObject("Level (floor and walls: the NavMesh is built from this)").transform;
            level.gameObject.AddComponent<RuntimeNavMesh>();
            cellsRoot = new GameObject("Body cells").transform;
            regionsRoot = new GameObject("Regions").transform;

            var acts = new[] { new GameObject("Act 1 - The nose").transform, new GameObject("Act 2 - The throat").transform, new GameObject("Act 3 - The lungs").transform };
            foreach (var a in acts) a.SetParent(level, false);
            return acts;
        }

        static void BuildOldAirway(GameConfig config, Transform[] acts)
        {
            // ---------- Act 1: the nose ----------
            var t = acts[0];
            Room(t, "Nostril", 0f, 24f, 12f, Y1, closedStart: true);
            for (int i = 0, tries = 0; i < 16 && tries < 400; tries++)
            {
                // Nose hairs: thin pillars with gaps to walk through. They catch viruses you fire through them.
                var p = new Vector3(Rand(-4.6f, 4.6f), Y1, Rand(7f, 17f));
                if (Physics.CheckSphere(p + Vector3.up * 3f, 1.1f)) continue;   // above the floor, so only other hairs count
                var hair = Cyl(t, mats.ridge, "Nose hair", p + Vector3.up * 3f, 0.45f, 6f);
                hair.AddComponent<NoseHair>();
                Physics.SyncTransforms();
                i++;
            }
            var gNostril = Passage(t, 24f, 28f, Y1);
            Room(t, "Nasal cavity", 28f, 68f, 24f, Y1);
            for (int i = 0; i < 3; i++)
                Box(t, mats.ridge, $"Turbinate {i + 1}", new Vector3(-6f + 6f * i, Y1 + 0.6f, 50f), new Vector3(1.6f, 1.2f, 14f));
            Mucus(t, "Mucus floor", new Vector3(0f, Y1, 37f), 22f, 10f, 2.5f);
            var gNasal = Passage(t, 68f, 72f, Y1);
            Room(t, "Back of the nose", 72f, 92f, 16f, Y1);
            Mucus(t, "Mucus floor", new Vector3(0f, Y1, 82f), 14f, 16f, 2f);
            var gBack = Passage(t, 92f, 96f, Y1);
            Ramp(t, 96f, 104f, Y1, Y2, 6f);

            // ---------- Act 2: the throat ----------
            t = acts[1];
            Room(t, "Throat", 104f, 134f, 18f, Y2);
            var gThroat = Passage(t, 134f, 138f, Y2);
            Room(t, "Voice box", 138f, 160f, 10f, Y2);
            Box(t, mats.ridge, "Vocal fold (left)", new Vector3(-3.2f, Y2 + 0.8f, 150f), new Vector3(2.5f, 1.6f, 3f));
            Box(t, mats.ridge, "Vocal fold (right)", new Vector3(3.2f, Y2 + 0.8f, 150f), new Vector3(2.5f, 1.6f, 3f));
            var gVoice = Passage(t, 160f, 164f, Y2);
            Room(t, "Windpipe", 164f, 214f, 12f, Y2);
            for (int i = 0; i < 7; i++)
                Box(t, mats.ridge, $"Cartilage ring {i + 1}", new Vector3(0f, Y2 + H - 0.5f, 169f + i * 7f), new Vector3(12f, 0.6f, 0.8f));
            Mucus(t, "Mucus escalator (carries you back up)", new Vector3(0f, Y2, 189f), 10f, 38f, 2.8f);
            var gWind = Passage(t, 214f, 218f, Y2);
            Ramp(t, 218f, 226f, Y2, Y3, 6f);

            // ---------- Act 3: the lungs (the airway splits in two) ----------
            t = acts[2];
            var j0 = new Vector3(0f, Y3, 232f);
            Corridor(t, "Trunk", new Vector3(0f, Y3, 226f), j0, 6f);
            var ra = new Vector3(10f, Y3, 256f); var rb = new Vector3(18f, Y3, 280f); var rc = new Vector3(24f, Y3, 302f);
            var la = new Vector3(-9f, Y3, 256f); var lb = new Vector3(-16f, Y3, 280f); var lc = new Vector3(-22f, Y3, 302f);
            const float wR = 8f, wL = 6f, wBr = 4.5f, sac = 16f;

            // Main bronchi: their inner walls start where the branches separate.
            var split = InnerWallStart(j0, ra, wR, la, wL);
            Corridor(t, "Right main bronchus (wider)", j0, ra, wR, innerFrom: split, innerSide: -1, capOpening: wBr);
            Corridor(t, "Left main bronchus", j0, la, wL, innerFrom: split, innerSide: +1, capOpening: wBr);
            // Close the tip of the V where the two inner walls meet (otherwise a small hole is left there).
            {
                var dr = (ra - j0); dr.y = 0f; dr.Normalize();
                var dl = (la - j0); dl.y = 0f; dl.Normalize();
                var tipR = j0 + dr * split - Vector3.Cross(Vector3.up, dr) * (wR / 2f + 0.5f);
                var tipL = j0 + dl * split + Vector3.Cross(Vector3.up, dl) * (wL / 2f + 0.5f);
                var tip = (tipR + tipL) / 2f;
                Cyl(t, mats.wall, "Carina (where the airway splits)", new Vector3(tip.x, Y3 + H / 2f, tip.z),
                    Vector3.Distance(tipR, tipL) + 2.2f, H);
                // The two corridor floors don't quite meet just in front of it: fill that with a floor disc.
                var patchAt = j0 + (dr + dl).normalized * (split - 2f);
                var patch = Cyl(t, mats.floor, "Floor (in front of the carina)", new Vector3(patchAt.x, Y3 - 0.25f, patchAt.z), 7f, 0.5f);
                Object.DestroyImmediate(patch.GetComponent<Collider>());
                patch.AddComponent<MeshCollider>();
            }
            Joint(t, j0, 4.6f, new[] { Vector3.back, (ra - j0).normalized, (la - j0).normalized }, new[] { 6f, wR, wL });
            var gBronchi = new GameObject("Gates to the bronchioles");
            gBronchi.transform.SetParent(t, false);
            Gate(gBronchi.transform, ra, (rb - ra).normalized, wBr);
            Gate(gBronchi.transform, la, (lb - la).normalized, wBr);

            Corridor(t, "Right bronchiole", ra, rb, wBr);
            Corridor(t, "Left bronchiole", la, lb, wBr);
            Joint(t, ra, 3f, new[] { (j0 - ra).normalized, (rb - ra).normalized }, new[] { wR, wBr });
            Joint(t, la, 3f, new[] { (j0 - la).normalized, (lb - la).normalized }, new[] { wL, wBr });
            var gBronchioles = new GameObject("Gates to the air sacs");
            gBronchioles.transform.SetParent(t, false);
            Gate(gBronchioles.transform, rb, (rc - rb).normalized, wBr);
            Gate(gBronchioles.transform, lb, (lc - lb).normalized, wBr);

            var rFront = Chamber(t, "Air sacs (right)", rb, rc, sac, wBr);
            var lFront = Chamber(t, "Air sacs (left)", lb, lc, sac, wBr);
            Corridor(t, "Right bronchiole end", rb, rFront, wBr);
            Corridor(t, "Left bronchiole end", lb, lFront, wBr);
            Joint(t, rb, 2.6f, new[] { (ra - rb).normalized, (rc - rb).normalized }, new[] { wBr, wBr });
            Joint(t, lb, 2.6f, new[] { (la - lb).normalized, (lc - lb).normalized }, new[] { wBr, wBr });

            // ---------- Body cells ----------
            CellsInRoom(0f + 28f, 68f, 24f, Y1, 16);
            CellsInRoom(72f, 92f, 16f, Y1, 10);
            CellsInRoom(104f, 134f, 18f, Y2, 12);
            CellsInRoom(164f, 214f, 12f, Y2, 14);
            CellsAlong(j0, ra, wR, 7, 3f); CellsAlong(j0, la, wL, 6, 3f);
            CellsAlong(ra, rb, wBr, 6, 1f); CellsAlong(la, lb, wBr, 5, 1f);
            CellsInChamber(rc, (rc - rb).normalized, sac, 10);
            CellsInChamber(lc, (lc - lb).normalized, sac, 10);

            // ---------- Regions (in route order) ----------
            var r = new List<Region>
            {
                MakeRegion("Nostril", 1, RegionKind.Cross, 0f, 26f, 14f, Y1, gNostril, "Ali sneezes. Then again.", "Walk viruses past the nose hairs"),
                MakeRegion("Nasal cavity", 1, RegionKind.InfectCells, 26f, 70f, 26f, Y1, gNasal, "Ali has a runny, stuffy nose.", "Infect cells in the nasal cavity"),
                MakeRegion("Back of the nose", 1, RegionKind.InfectCells, 70f, 94f, 18f, Y1, gBack, "Ali's nose is completely blocked.", "Infect cells at the back of the nose"),
                MakeRegion("Throat", 2, RegionKind.InfectCells, 94f, 136f, 20f, Y2, gThroat, "Ali's throat is sore.", "Infect cells in the throat"),
                MakeRegion("Voice box", 2, RegionKind.Cross, 136f, 162f, 12f, Y2, gVoice, "Ali's voice is hoarse.", "Get viruses through the voice box"),
                MakeRegion("Windpipe", 2, RegionKind.InfectCells, 162f, 226f, 14f, Y2, gWind, "Ali has a dry cough. He's staying home.", "Infect cells in the windpipe"),
                MakeRegion("Bronchi", 3, RegionKind.InfectCells, 226f, 258f, 70f, Y3, gBronchi, "Ali's chest feels tight.", "Infect cells in the bronchi"),
                MakeRegion("Bronchioles", 3, RegionKind.InfectCells, 258f, 285f, 70f, Y3, gBronchioles, "Ali is short of breath.", "Infect cells in the bronchioles"),
                MakeRegion("Air sacs", 3, RegionKind.InfectCells, 285f, 322f, 80f, Y3, null, "Ali is in bed with a high fever.", "Infect cells in the air sacs"),
            };
            for (int i = 0; i < r.Count; i++) r[i].order = i;
            for (int i = 6; i < 9; i++) r[i].lowerAirway = true;

            // Body map (HUD), front view: the person's right lung is on the viewer's left, and it's the bigger one.
            var map = new[]
            {
                new[] { new Vector2(0.5f, 0.29f) },                              // Nostril
                new[] { new Vector2(0.5f, 0.17f) },                              // Nasal cavity
                new[] { new Vector2(0.5f, 0.23f) },                              // Back of the nose
                new[] { new Vector2(0.5f, 0.36f) },                              // Throat
                new[] { new Vector2(0.5f, 0.43f) },                              // Voice box
                new[] { new Vector2(0.5f, 0.53f) },                              // Windpipe
                new[] { new Vector2(0.42f, 0.62f), new Vector2(0.58f, 0.62f) },  // Bronchi
                new[] { new Vector2(0.36f, 0.72f), new Vector2(0.65f, 0.72f) },  // Bronchioles
                new[] { new Vector2(0.33f, 0.83f), new Vector2(0.67f, 0.83f) },  // Air sacs
            };
            for (int i = 0; i < r.Count; i++) r[i].bodyMapPoints = map[i];

            Goal(r[0], new Vector3(0f, Y1, 21f), 10);
            Goal(r[4], new Vector3(0f, Y2, 156f), 14);

            Rally(r[0], new Vector3(0f, Y1, 3f)); Rally(r[1], new Vector3(0f, Y1, 31f)); Rally(r[2], new Vector3(0f, Y1, 75f));
            Rally(r[3], new Vector3(0f, Y2, 107f)); Rally(r[4], new Vector3(0f, Y2, 141f)); Rally(r[5], new Vector3(0f, Y2, 167f));
            Rally(r[6], new Vector3(0f, Y3, 229f)); Rally(r[7], ra + (rb - ra).normalized * 3f); Rally(r[8], rFront + (rc - rb).normalized * 2f);

            Spawns(r[0], new Vector3(-3f, Y1, 22f), new Vector3(3f, Y1, 22f));
            Spawns(r[1], new Vector3(-8f, Y1, 64f), new Vector3(8f, Y1, 64f), new Vector3(0f, Y1, 58f));
            Spawns(r[2], new Vector3(-5f, Y1, 89f), new Vector3(5f, Y1, 89f));
            Spawns(r[3], new Vector3(-6f, Y2, 131f), new Vector3(6f, Y2, 131f));
            Spawns(r[4], new Vector3(-2.5f, Y2, 158f), new Vector3(2.5f, Y2, 158f));
            Spawns(r[5], new Vector3(-4f, Y2, 210f), new Vector3(4f, Y2, 210f), new Vector3(0f, Y2, 195f));
            Spawns(r[6], ra, la);
            Spawns(r[7], rb, lb);
            Spawns(r[8], rc, lc);
            r[8].residentImmune = AssetDatabase.LoadAssetAtPath<UnitDefinition>($"{CoreTestSetup.UnitDir}/Alveolar macrophage.asset");
            r[8].residentCount = 4;

            MakeSession(config);
        }

        /// <summary>Step 5: the effects settings (screen effects, specks, background sound), only made if missing.</summary>
        static EffectsSettings EffectsAsset() =>
            CoreTestSetup.Asset<EffectsSettings>($"{CoreTestSetup.DataDir}/Effects settings.asset", e => e.particleMaterial = ParticleMaterial());

        /// <summary>
        /// A soft see-through URP particle material saved as an asset, so the shader is in the web build
        /// (Shader.Find alone can't find a shader the build left out).
        /// </summary>
        static Material ParticleMaterial()
        {
            const string path = CoreTestSetup.Root + "/Materials/Particles (soft).mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) { Debug.LogWarning("No URP particle shader found: specks and puffs stay off."); return null; }
            m = new Material(shader) { name = "Particles (soft)" };
            // Transparent, alpha-blended, no depth write (the URP particle shader's "Transparent / Alpha" choice).
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static GameSession MakeSession(GameConfig config)
        {
            var start = new GameObject("Commander start").transform;
            start.position = new Vector3(0f, Y1 + 0.1f, 3f);

            var sessionGo = new GameObject("Game session");
            var session = sessionGo.AddComponent<GameSession>();
            session.config = config;
            session.commanderStart = start;
            sessionGo.AddComponent<MatchLogger>();
            sessionGo.AddComponent<GameUI>();
            Selection.activeGameObject = sessionGo;
            return session;
        }

        // ================= Building blocks =================

        static float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        static GameObject Box(Transform parent, Material m, string name, Vector3 pos, Vector3 size, Quaternion? rot = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot ?? Quaternion.identity);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static GameObject Cyl(Transform parent, Material m, string name, Vector3 center, float diameter, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.isStatic = true;
            return go;
        }

        /// <summary>A straight room along +Z with 6 m openings in its end walls.</summary>
        static void Room(Transform parent, string name, float z0, float z1, float width, float y, bool closedStart = false)
        {
            var room = new GameObject(name).transform;
            room.SetParent(parent, false);
            float len = z1 - z0, cz = (z0 + z1) / 2f;
            Box(room, mats.floor, "Floor", new Vector3(0f, y - 0.25f, cz), new Vector3(width, 0.5f, len));
            Box(room, mats.wall, "Wall left", new Vector3(-width / 2f - 0.5f, y + H / 2f, cz), new Vector3(1f, H, len));
            Box(room, mats.wall, "Wall right", new Vector3(width / 2f + 0.5f, y + H / 2f, cz), new Vector3(1f, H, len));
            float side = (width - 6f) / 2f;
            foreach (float z in new[] { z0, z1 })
            {
                if (side > 0.1f)
                {
                    Box(room, mats.wall, "End wall", new Vector3(-(3f + side / 2f), y + H / 2f, z), new Vector3(side, H, 1f));
                    Box(room, mats.wall, "End wall", new Vector3(3f + side / 2f, y + H / 2f, z), new Vector3(side, H, 1f));
                }
            }
            if (closedStart) Box(room, mats.wall, "Back wall", new Vector3(0f, y + H / 2f, z0 - 0.5f), new Vector3(width + 2f, H, 1f));
        }

        /// <summary>A short 6 m wide passage along +Z with a gate in the middle. Returns the gate.</summary>
        static GameObject Passage(Transform parent, float z0, float z1, float y)
        {
            var p = new GameObject($"Passage {z0:0}-{z1:0}").transform;
            p.SetParent(parent, false);
            float cz = (z0 + z1) / 2f, len = z1 - z0;
            Box(p, mats.floor, "Floor", new Vector3(0f, y - 0.25f, cz), new Vector3(6f, 0.5f, len));
            Box(p, mats.wall, "Wall left", new Vector3(-3.5f, y + H / 2f, cz), new Vector3(1f, H, len));
            Box(p, mats.wall, "Wall right", new Vector3(3.5f, y + H / 2f, cz), new Vector3(1f, H, len));
            var gate = Box(p, mats.gate, "Gate (opens when the region before it is captured)", new Vector3(0f, y + H / 2f, cz), new Vector3(6f, H, 0.8f));
            gate.isStatic = false;
            return gate;
        }

        /// <summary>A downhill ramp along +Z between two floor heights.</summary>
        static void Ramp(Transform parent, float z0, float z1, float yFrom, float yTo, float width)
        {
            var p = new GameObject($"Ramp down {z0:0}-{z1:0}").transform;
            p.SetParent(parent, false);
            float len = z1 - z0, drop = yFrom - yTo;
            float slopeLen = Mathf.Sqrt(len * len + drop * drop);
            float angle = Mathf.Atan2(drop, len) * Mathf.Rad2Deg;
            var mid = new Vector3(0f, (yFrom + yTo) / 2f - 0.25f, (z0 + z1) / 2f);
            Box(p, mats.floor, "Slope", mid, new Vector3(width, 0.5f, slopeLen + 0.6f), Quaternion.Euler(angle, 0f, 0f));
            float wallH = H + drop;
            Box(p, mats.wall, "Wall left", new Vector3(-width / 2f - 0.5f, yTo + wallH / 2f, mid.z), new Vector3(1f, wallH, len));
            Box(p, mats.wall, "Wall right", new Vector3(width / 2f + 0.5f, yTo + wallH / 2f, mid.z), new Vector3(1f, wallH, len));
        }

        /// <summary>
        /// A corridor from a to b (any direction). innerFrom/innerSide shorten one wall so two branches can split.
        /// capOpening: closes the end around an opening of that width (where a narrower corridor continues).
        /// </summary>
        static void Corridor(Transform parent, string name, Vector3 a, Vector3 b, float width,
            float innerFrom = 0f, int innerSide = 0, float capOpening = 0f)
        {
            var c = new GameObject(name).transform;
            c.SetParent(parent, false);
            var d = b - a; d.y = 0f;
            float len = d.magnitude; d /= len;
            var rot = Quaternion.LookRotation(d);
            var right = Vector3.Cross(Vector3.up, d);
            var mid = (a + b) / 2f;
            // A corridor can slope (the new map's steep right bronchus): the floor tilts, the walls get taller.
            float drop = a.y - b.y, low = Mathf.Min(a.y, b.y), wallH = H + Mathf.Abs(drop);
            var floorRot = Mathf.Abs(drop) < 0.01f ? rot : rot * Quaternion.Euler(Mathf.Atan2(drop, len) * Mathf.Rad2Deg, 0f, 0f);
            float floorLen = Mathf.Sqrt(len * len + drop * drop);
            Box(c, mats.floor, "Floor", new Vector3(mid.x, (a.y + b.y) / 2f - 0.25f, mid.z), new Vector3(width, 0.5f, floorLen + 1f), floorRot);
            for (int side = -1; side <= 1; side += 2)
            {
                float from = side == innerSide ? innerFrom : -0.5f;
                float wl = len + 0.5f - from;
                if (wl <= 0.2f) continue;
                var wc = a + d * (from + wl / 2f) + right * side * (width / 2f + 0.5f);
                Box(c, mats.wall, side < 0 ? "Wall left" : "Wall right", new Vector3(wc.x, low + wallH / 2f, wc.z), new Vector3(1f, wallH, wl), rot);
            }
            if (capOpening > 0f && capOpening < width)
            {
                float piece = (width + 2f - capOpening) / 2f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var pc = b + right * side * (capOpening / 2f + piece / 2f);
                    Box(c, mats.wall, "End wall", new Vector3(pc.x, b.y + H / 2f, pc.z), new Vector3(piece, H, 1f), rot);
                }
            }
        }

        /// <summary>Where the inner walls of two branches leaving the same point meet (distance along each branch).</summary>
        static float InnerWallStart(Vector3 j, Vector3 rTo, float wR, Vector3 lTo, float wL)
        {
            var dr = (rTo - j); dr.y = 0; dr.Normalize();
            var dl = (lTo - j); dl.y = 0; dl.Normalize();
            float angle = Vector3.Angle(dr, dl) * Mathf.Deg2Rad;
            float s = Mathf.Sin(angle);
            return s < 0.05f ? 0f : (wR / 2f + wL / 2f + 1f) / s;
        }

        /// <summary>Floor disc and posts at a bend or split, so no gaps open between corridors.</summary>
        static void Joint(Transform parent, Vector3 p, float radius, Vector3[] openings, float[] widths)
        {
            var j = new GameObject("Joint").transform;
            j.SetParent(parent, false);
            var disc = Cyl(j, mats.floor, "Floor", new Vector3(p.x, p.y - 0.25f, p.z), (radius + 1f) * 2f, 0.5f);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.AddComponent<MeshCollider>();   // a flat capsule would be a bump; use the real disc shape
            const int posts = 16;
            for (int i = 0; i < posts; i++)
            {
                float a = i * Mathf.PI * 2f / posts;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                bool blocked = false;
                for (int k = 0; k < openings.Length; k++)
                {
                    var o = openings[k]; o.y = 0; o.Normalize();
                    float half = Mathf.Atan2(widths[k] / 2f + 0.9f, radius) * Mathf.Rad2Deg;
                    if (Vector3.Angle(dir, o) < half) { blocked = true; break; }
                }
                if (blocked) continue;
                Cyl(j, mats.wall, "Post", p + dir * (radius + 0.5f) + Vector3.up * H / 2f, 1.2f, H);
            }
        }

        static void Gate(Transform parent, Vector3 at, Vector3 dir, float width)
        {
            var pos = at + dir * 1.8f;
            Box(parent, mats.gate, "Gate (opens when the region before it is captured)", new Vector3(pos.x, at.y + H / 2f, pos.z),
                new Vector3(width + 0.4f, H, 0.8f), Quaternion.LookRotation(dir)).isStatic = false;
        }

        /// <summary>A square air-sac chamber at c, entered from 'from'. Returns the centre of its entrance.</summary>
        static Vector3 Chamber(Transform parent, string name, Vector3 from, Vector3 c, float size, float opening)
        {
            var ch = new GameObject(name).transform;
            ch.SetParent(parent, false);
            var d = c - from; d.y = 0; d.Normalize();
            var rot = Quaternion.LookRotation(d);
            var right = Vector3.Cross(Vector3.up, d);
            float y = c.y, half = size / 2f;
            Box(ch, mats.floor, "Floor", new Vector3(c.x, y - 0.25f, c.z), new Vector3(size, 0.5f, size), rot);
            var back = c + d * (half + 0.5f);
            Box(ch, mats.wall, "Back wall", new Vector3(back.x, y + H / 2f, back.z), new Vector3(size + 2f, H, 1f), rot);
            for (int side = -1; side <= 1; side += 2)
            {
                var sw = c + right * side * (half + 0.5f);
                Box(ch, mats.wall, "Side wall", new Vector3(sw.x, y + H / 2f, sw.z), new Vector3(1f, H, size), rot);
                float piece = (size + 2f - opening) / 2f;
                var fw = c - d * (half + 0.5f) + right * side * (opening / 2f + piece / 2f);
                Box(ch, mats.wall, "Front wall", new Vector3(fw.x, y + H / 2f, fw.z), new Vector3(piece, H, 1f), rot);
            }
            // Round sacs inside the chamber (the alveoli), just for the look: low bumps along the walls.
            for (int i = 0; i < 4; i++)
            {
                var bump = c + right * ((i % 2 == 0 ? -1 : 1) * (half - 1.8f)) + d * ((i < 2 ? -1 : 1) * (half - 1.8f));
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "Alveolus";
                s.transform.SetParent(ch, false);
                s.transform.position = new Vector3(bump.x, y + 0.3f, bump.z);
                s.transform.localScale = new Vector3(3f, 1.2f, 3f);
                s.GetComponent<Renderer>().sharedMaterial = mats.ridge;
                s.isStatic = true;
            }
            return c - d * half;
        }

        static void Mucus(Transform parent, string name, Vector3 center, float width, float length, float push)
        {
            var go = new GameObject(name + " (cilia push toward the nose)");
            go.transform.SetParent(parent, false);
            go.transform.position = center + Vector3.up * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(Vector3.back);
            go.AddComponent<BoxCollider>().size = new Vector3(width, 1f, length);
            go.AddComponent<MucusZone>().pushSpeed = push;
            Box(parent, mats.mucus, name + " (look)", center + Vector3.up * 0.02f, new Vector3(width, 0.04f, length), collider: false);
        }

        // ---------- Cells ----------

        static void Cell(Vector3 p)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Body cell";
            go.transform.SetParent(cellsRoot, false);
            go.transform.position = p + Vector3.up * 0.8f;
            go.transform.localScale = Vector3.one * 1.6f;
            go.GetComponent<Renderer>().sharedMaterial = mats.cell;
            go.AddComponent<HostCell>();
        }

        static void CellsInRoom(float z0, float z1, float width, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                bool left = i % 2 == 0;
                float z = Mathf.Lerp(z0 + 3f, z1 - 3f, (i + 0.5f) / count);
                float x = (width / 2f - 1.4f - Rand(0f, Mathf.Min(2.5f, width / 2f - 2.5f))) * (left ? -1f : 1f);
                Cell(new Vector3(x, y, z));
            }
        }

        static void CellsAlong(Vector3 a, Vector3 b, float width, int count, float startAt)
        {
            var d = b - a; d.y = 0; float len = d.magnitude; d /= len;
            var right = Vector3.Cross(Vector3.up, d);
            for (int i = 0; i < count; i++)
            {
                float s = Mathf.Lerp(startAt, len - 2f, (i + 0.5f) / count);
                float side = i % 2 == 0 ? -1f : 1f;
                var p = a + d * s + right * side * Mathf.Max(0.3f, width / 2f - 1.2f);
                p.y = Mathf.Lerp(a.y, b.y, s / len);   // follows a sloped corridor's floor
                Cell(p);
            }
        }

        static void CellsInChamber(Vector3 c, Vector3 d, float size, int count)
        {
            var right = Vector3.Cross(Vector3.up, d);
            float half = size / 2f - 1.6f;
            for (int i = 0; i < count; i++)
            {
                // Around the edge of the chamber, leaving the middle free to walk.
                float t = (i + 0.5f) / count;
                float a = Mathf.Lerp(-150f, 150f, t) * Mathf.Deg2Rad;
                var p = c + d * Mathf.Cos(a) * half + right * Mathf.Sin(a) * half;
                Cell(p);
            }
        }

        // ---------- Regions ----------

        static Region MakeRegion(string name, int act, RegionKind kind, float z0, float z1, float width, float y,
            GameObject gate, string symptom, string goal, float below = 3f, float height = 12f)
        {
            var go = new GameObject($"Region: {name}");
            go.transform.SetParent(regionsRoot, false);
            // The box reaches 'below' metres under the floor and is 'height' tall (the old map: 3 and 12).
            go.transform.position = new Vector3(0f, y - below + height / 2f, (z0 + z1) / 2f);
            go.AddComponent<BoxCollider>().size = new Vector3(width, height, z1 - z0);
            var r = go.AddComponent<Region>();
            r.displayName = name; r.act = act; r.kind = kind;
            r.gateToNext = gate; r.symptomLine = symptom; r.goalText = goal;
            return r;
        }

        static void Goal(Region r, Vector3 p, int required)
        {
            var g = new GameObject("Cross goal (far side)").transform;
            g.SetParent(r.transform, false);
            g.position = p;
            r.crossGoal = g; r.crossRadius = 4f; r.crossRequired = required;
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
    }
}
