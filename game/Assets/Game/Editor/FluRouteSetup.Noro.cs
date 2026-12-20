using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// Step 6, route 2: dirty hands, norovirus (design 10, docs/plan_step_6_norovirus.md). A grey-box map built from
    /// the same building blocks as the flu map (FluRouteSetup holds them, so this is another part of that class):
    /// door handle → palm → fingertips (hand washing) → mouth → food pipe → stomach (acid, churning, the exit valve)
    /// → duodenum → jejunum → ileum (villi, the cells norovirus infects). Not in the web build until it's playtested.
    /// </summary>
    public static partial class FluRouteSetup
    {
        const string NoroScenePath = "Assets/Game/Scenes/Noro.unity";
        const float YH = 0f, YM = -4f, YS = -10f, YI = -14f;   // hand, mouth, stomach, small intestine

        [MenuItem("Pathogen Commander/Norovirus/Create norovirus scene", true)]
        static bool NotPlayingN0() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Norovirus/Create norovirus scene", priority = 20)]
        public static void CreateNoroScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareMaterials();
            CreateFluData();   // the shared units and effects exist first
            var config = CreateNoroData();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rnd = new System.Random(2205);
            BuildGut(config);
            Directory.CreateDirectory(Path.GetDirectoryName(NoroScenePath));
            EditorSceneManager.SaveScene(scene, NoroScenePath);
            TeachingTexts.FillUnitCards();
            AssetDatabase.SaveAssets();
            Debug.Log("Norovirus scene created at " + NoroScenePath + ". Press Play. (Not in the web build yet.)");
        }

        [MenuItem("Pathogen Commander/Norovirus/Open norovirus scene", true)]
        static bool NotPlayingN1() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Norovirus/Open norovirus scene", priority = 21)]
        public static void OpenNoroScene()
        {
            if (!File.Exists(NoroScenePath)) { CreateNoroScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(NoroScenePath);
        }

        // ================= Data =================

        static GameConfig CreateNoroData()
        {
            string dir = CoreTestSetup.DataDir, units = CoreTestSetup.UnitDir, md = dir + "/Mutations (norovirus)";
            UnitDefinition U(string file) => AssetDatabase.LoadAssetAtPath<UnitDefinition>($"{units}/{file}.asset");
            var flu = AssetDatabase.LoadAssetAtPath<GameConfig>($"{dir}/Game config (flu).asset");

            // ---------- Your viruses ----------
            var noro = CoreTestSetup.Asset<UnitDefinition>($"{units}/Norovirus.asset", u =>
            {
                u.displayName = "Norovirus"; u.formId = "noro_normal";
                u.team = Team.Red; u.microbeType = MicrobeType.Virus;
                u.color = new Color(0.35f, 0.85f, 0.75f); u.size = 0.5f;
                u.maxHealth = 10f; u.moveSpeed = 7f;
                // Antibiotics don't touch viruses; stomach acid doesn't break norovirus's shell (facts 124-125).
                u.damageMultipliers = CoreTestSetup.Multipliers((DamageType.Antibiotic, 0f), (DamageType.Acid, 0f));
                u.infectsCells = true; u.startsUnlocked = true;
                u.cardText = "Norovirus. A tiny shell of protein with no fatty envelope: it survives soap-less rinsing, stomach acid and days on a door handle.";
            });
            var variant = CoreTestSetup.Asset<UnitDefinition>($"{units}/Norovirus (new variant).asset", u =>
            {
                u.displayName = "New norovirus variant"; u.formId = "noro_variant";
                u.team = Team.Red; u.microbeType = MicrobeType.Virus;
                u.color = new Color(0.95f, 0.85f, 0.3f); u.size = 0.5f;
                u.maxHealth = 10f; u.moveSpeed = 7f;
                u.damageMultipliers = CoreTestSetup.Multipliers((DamageType.Antibiotic, 0f), (DamageType.Acid, 0f));
                u.infectsCells = true; u.startsUnlocked = false;
                u.lockedReason = "Buy the New variant mutation (Tab).";
                u.cardText = "A new norovirus variant. The tip of its shell has changed, so antibodies made against the old one barely grip it.";
            });

            // ---------- Mutations (Claude's picks, plan part 4; facts 131-134) ----------
            var mVariant = CoreTestSetup.Asset<MutationDefinition>($"{md}/New variant.asset", m =>
            {
                m.displayName = "New variant"; m.id = "noro_variant"; m.cost = 2; m.unlocksForm = variant;
                m.shortText = "A new shape antibodies don't know yet.";
                m.description = "The tip of the shell (the P2 part) changes, like the new norovirus variants that appear every few years. Antibodies made for the old shape barely recognise it. Press F to switch to it.";
            });
            var mFaster = CoreTestSetup.Asset<MutationDefinition>($"{md}/Fast copying.asset", m =>
            {
                m.displayName = "Fast copying"; m.id = "noro_fast"; m.cost = 2; m.factorySpeedBonus = 0.3f;
                m.shortText = "Infected cells copy you 30% faster.";
                m.description = "Infected gut cells copy your virus 30% faster.";
            });
            var mBile = CoreTestSetup.Asset<MutationDefinition>($"{md}/Bile boost.asset", m =>
            {
                m.displayName = "Bile boost"; m.id = "noro_bile"; m.cost = 3; m.requires = mFaster; m.extraReleases = 2;
                m.shortText = "+2 viruses from every infected cell.";
                m.description = "Bile flows into the small intestine to help digest fat. Some norovirus strains copy themselves better with bile around: every infected cell releases 2 more viruses.";
            });
            var mGrip = CoreTestSetup.Asset<MutationDefinition>($"{md}/Sugar grip.asset", m =>
            {
                m.displayName = "Sugar grip"; m.id = "noro_hbga"; m.cost = 2; m.firstReleaseBonus = 0.5f;
                m.shortText = "New viruses leave cells sooner.";
                m.description = "Norovirus holds on to sugars on the gut cells (HBGAs) to get in. A firmer grip gets it inside sooner, so the first new virus comes out much sooner.";
            });
            var mAlarm = CoreTestSetup.Asset<MutationDefinition>($"{md}/Quiet alarm.asset", m =>
            {
                m.displayName = "Quiet alarm"; m.id = "noro_ifn"; m.cost = 3; m.interferonBlock = 0.6f;
                m.shortText = "Weakens the cells' interferon alarm.";
                m.description = "Norovirus proteins can slow down what an infected cell sends out, including its interferon alarm. Neighbouring cells get a weaker, shorter warning.";
            });
            var aCapsid = CoreTestSetup.Asset<MutationDefinition>($"{md}/Armour - Tough shell.asset", m =>
            {
                m.displayName = "Tough shell"; m.id = "noro_capsid"; m.cost = 2; m.category = MutationCategory.Armour;
                m.commanderHealthBonus = 40f; m.unitHealthBonus = 0.25f;
                m.shortText = "+40 health for you, +25% for your viruses.";
                m.description = "Norovirus's protein shell (capsid) is tough enough to last days to weeks on a door handle. You get 40 more health, and your viruses are a quarter tougher.";
            });
            var aTip = CoreTestSetup.Asset<MutationDefinition>($"{md}/Armour - Changing tip.asset", m =>
            {
                m.displayName = "Changing tip"; m.id = "noro_p2"; m.cost = 3; m.category = MutationCategory.Armour;
                m.antibodyShield = 0.4f;
                m.shortText = "Antibodies hurt you 40% less.";
                m.description = "The P2 tip of the shell is where antibodies grab, and it changes easily. Antibodies and plasma cell shots hurt you and your viruses 40% less.";
            });
            // Bile boost and Quiet alarm together would make the gut too easy: pick one.
            if (mBile.excludes == null) { mBile.excludes = mAlarm; EditorUtility.SetDirty(mBile); }

            // ---------- Immune system in the gut (waves start in the small intestine) ----------
            var fluWaves = flu != null ? flu.waves : null;
            var waves = CoreTestSetup.Asset<WaveSettings>($"{dir}/Wave settings (norovirus).asset", w =>
            {
                if (fluWaves != null) { EditorUtility.CopySerialized(fluWaves, w); w.name = "Wave settings (norovirus)"; }
                w.entries = new List<WaveEntry>
                {
                    new WaveEntry { unit = U("Macrophage"), firstDay = 1, baseCount = 3, extraPerDay = 1f, maxCount = 14 },
                    new WaveEntry { unit = U("Neutrophil"), firstDay = 1, baseCount = 3, extraPerDay = 1.5f, maxCount = 20 },
                    new WaveEntry { unit = U("Killer T cell"), firstDay = 5, baseCount = 3, extraPerDay = 1.5f, maxCount = 14 },
                    // In the gut most antibodies are IgA, made by plasma cells in the gut wall (fact 128).
                    new WaveEntry { unit = U("Antibodies"), firstDay = 6, baseCount = 8, extraPerDay = 3f, maxCount = 40 },
                    new WaveEntry { unit = U("Plasma cell"), firstDay = 6, baseCount = 2, extraPerDay = 0.7f, maxCount = 8 },
                };
                w.vaccineAntibody = null;   // there's no norovirus vaccine; the start screen box is hand washing
                w.dendriticUnit = U("Dendritic cell");
                w.wavesFromRegion = 6;      // the duodenum: no immune cells on the hand, in the mouth or the stomach
                w.feverFromAct = 3;
                w.feverStartTemperature = 37.9f; w.feverRisePerDay = 0.2f; w.feverMaxTemperature = 38.6f;   // a low fever (fact 127)
                w.coughEnabled = true; w.coughFromDay = 2;   // here it's diarrhea (config.expelLine)
            });
            var fluRules = flu != null ? flu.rules : null;
            var rules = CoreTestSetup.Asset<MatchRules>($"{dir}/Match rules (norovirus).asset", r =>
            {
                if (fluRules != null) { EditorUtility.CopySerialized(fluRules, r); r.name = "Match rules (norovirus)"; }
                r.startingUnits = 18;   // as few as about 18 particles can make someone sick (fact 121)
                r.crossNeedsAtMostWholeArmy = true;
            });
            var fluWeapons = flu != null ? flu.weapons : null;
            var weapons = CoreTestSetup.Asset<WeaponSettings>($"{dir}/Weapon settings (norovirus).asset", w =>
            {
                if (fluWeapons != null) { EditorUtility.CopySerialized(fluWeapons, w); w.name = "Weapon settings (norovirus)"; }
                if (w.guns.Length >= 4)
                {
                    w.guns[0].displayName = "Shells"; w.guns[0].biology = "Norovirus is a tiny round shell of protein around its genes, with no fatty envelope.";
                    w.guns[1].displayName = "Vesicle cluster"; w.guns[1].biology = "Norovirus can leave a cell in clusters wrapped in a little bubble (a vesicle), so several arrive together.";
                    w.guns[2].displayName = "Hard shell"; w.guns[2].biology = "The shell is tough enough to get through stomach acid and many cleaning sprays.";
                    w.guns[3].displayName = "Empty shells"; w.guns[3].biology = "Infected cells also make empty shells with no genes inside. They can't infect anything.";
                }
                w.hookName = "P-domain hook";
                w.buddingName = "Burst release";
                w.slamName = "Shell slam";
                w.silencerName = "Alarm blocker";
                w.sprayName = "Mucus slip";
            });
            var news = CoreTestSetup.Asset<NewsSettings>($"{dir}/News settings (norovirus).asset", n =>
            {
                n.dayStarted = new[]
                {
                    "Day {day}. Ali's mum made plain rice and toast. Ali managed two bites.",
                    "Day {day}. Ali stays home: he's not allowed back at school until two days after the last time he was sick.",
                    "Day {day}. Ali's family cleans the bathroom with bleach. Norovirus shrugs off many other cleaners.",
                    "Day {day}. Ali drinks small sips of water all day, so he doesn't dry out.",
                };
                n.quietCalm = new[]
                {
                    "Ali is drinking water with a little salt and sugar in it. Losing water is the real danger with norovirus.",
                    "Ali's little brother washes his hands with soap. Gel alone works less well against norovirus.",
                    "Ali lies still. Every time he moves, his stomach complains.",
                    "Ali's friends cancelled the sleepover. Good call: norovirus spreads fast in groups.",
                };
                n.mutationBought = new[] { "The virus in Ali changed a little ({mutation}). Norovirus changes too: new variants come every few years." };
                n.regionLost = new[] { "Ali feels a little better and ate a cracker. Bad sign for you." };
                n.bossAppeared = new string[0];
                n.bossDefeated = new string[0];
                n.dendriticEscaped = new[] { "Deep in Ali's gut wall, the Peyer's patches are learning your shape." };
                n.dendriticCaught = new[] { "Ali's gut lymph tissue didn't get the message. Yet." };
                n.milestoneLines = new[]
                {
                    "Ali has stomach cramps.",
                    "Ali can't even look at pizza.",
                    "Ali has chills and aches all over.",
                };
            });
            var gut = CoreTestSetup.Asset<GutSettings>($"{dir}/Gut settings.asset", g => { });

            var config = CoreTestSetup.Asset<GameConfig>($"{dir}/Game config (norovirus).asset", g =>
            {
                g.routeId = "noro"; g.routeName = "Dirty hands: norovirus";
                g.playerForms = new List<UnitDefinition> { noro, variant };
                g.mutations = new List<MutationDefinition> { mVariant, mFaster, mBile, mGrip, mAlarm, aCapsid, aTip };
                g.actNames = new[] { "Getting in", "Going down", "The body fights back" };
                g.actPlaces = new[] { "The hand", "The mouth and stomach", "The small intestine" };
                g.microbeName = "norovirus";
                g.startLine = "Ali has just come out of the school toilets. He didn't wash his hands.";
                g.preventionToggle = "Ali washes his hands properly: soap, 20 seconds (harder)";
                g.preventionStartLine = "Ali has learned to wash his hands properly: soap, and 20 seconds.";
                g.introRadio = "18 viruses. That's all it takes to make someone sick. Nothing copies you until the small intestine, so every shot counts.";
                g.expelLine = "*GURGLE* Ali runs to the toilet: diarrhea. {n} viruses are flushed out.";
                g.expelSoftLine = "Ali's stomach rumbles loudly.";
                g.expelCardId = "event:diarrhea";
                g.doctorWinEnd = "Ali will spend the next two days close to a bathroom.";
                g.doctorPreventionLine = "Ali washed his hands with soap for 20 seconds, which takes most viruses off. Hand gel alone works less well against norovirus.";
                g.doctorRecoveryLine = "Most people get over norovirus in 1 to 3 days. Washing hands with soap after the toilet and before eating is the best protection: there is no norovirus vaccine yet.";
                g.doctorPlace = "gut";
                g.bodyMap = BodyMapStyle.Gut;
                g.reinforcementsOnlyFromCells = true;
            });
            // Shared parts, filled in where missing (so the team's later changes are kept).
            bool changed = false;
            void Fill<T>(ref T field, T value) where T : Object { if (field == null && value != null) { field = value; changed = true; } }
            Fill(ref config.commander, flu != null ? flu.commander : null);
            Fill(ref config.rules, rules);
            Fill(ref config.waves, waves);
            Fill(ref config.weapons, weapons);
            Fill(ref config.news, news);
            Fill(ref config.gut, gut);
            Fill(ref config.effects, flu != null ? flu.effects : null);
            Fill(ref config.unitMaterial, mats.unit);
            Fill(ref config.cellMaterial, mats.cell);
            Fill(ref config.infectedCellMaterial, mats.infected);
            Fill(ref config.deadCellMaterial, mats.dead);
            Fill(ref config.warnedCellMaterial, warned);
            Fill(ref config.transparentMaterial, mats.clear);
            if (changed) EditorUtility.SetDirty(config);
            return config;
        }

        // ================= Level =================

        static void BuildGut(GameConfig config)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.27f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.2f, 0.09f, 0.08f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 95f;
            var sun = new GameObject("Soft light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.7f;
            sun.color = new Color(1f, 0.9f, 0.82f);
            sun.transform.rotation = Quaternion.Euler(60f, 30f, 0f);

            level = new GameObject("Level (floor and walls: the NavMesh is built from this)").transform;
            level.gameObject.AddComponent<RuntimeNavMesh>();
            cellsRoot = new GameObject("Body cells").transform;
            regionsRoot = new GameObject("Regions").transform;
            moving = new GameObject("Moving gut parts (outside the level: not baked into the NavMesh)").transform;
            var acts = new[] { new GameObject("Act 1 - The hand").transform, new GameObject("Act 2 - Mouth, food pipe, stomach").transform, new GameObject("Act 3 - The small intestine").transform };
            foreach (var a in acts) a.SetParent(level, false);

            var baseMats = mats;
            Material M(string n, Color c) => CoreTestSetup.Mat(n, c);
            var skin = M("Skin", new Color(0.95f, 0.78f, 0.66f));
            var skinFold = M("Skin fold", new Color(0.84f, 0.64f, 0.54f));
            var nail = M("Fingernail", new Color(0.98f, 0.9f, 0.88f));
            var metal = M("Door handle (metal)", new Color(0.66f, 0.68f, 0.72f));
            var grime = M("Grime", new Color(0.35f, 0.33f, 0.25f));
            var tongue = M("Tongue", new Color(0.9f, 0.45f, 0.5f));
            var cheek = M("Cheek", new Color(0.8f, 0.38f, 0.44f));
            var tooth = M("Tooth", new Color(0.97f, 0.96f, 0.9f));
            var stomachMat = M("Stomach lining", new Color(0.84f, 0.48f, 0.43f));
            var acidMat = M("Stomach acid", new Color(0.75f, 0.9f, 0.25f));
            var gutMat = M("Gut lining", new Color(0.9f, 0.56f, 0.55f));
            var villusMat = M("Villus", new Color(0.96f, 0.64f, 0.62f));
            var patchMat = M("Peyer's patch", new Color(0.95f, 0.85f, 0.75f));
            var water = CoreTestSetup.ClearMat("Hand-wash water");
            var blue = new Color(0.45f, 0.75f, 1f, 0.45f);
            water.color = blue;
            if (water.HasProperty("_BaseColor")) water.SetColor("_BaseColor", blue);
            EditorUtility.SetDirty(water);
            void Use(Material floor, Material wall, Material ridge) => mats = new CoreTestSetup.Mats
            {
                unit = baseMats.unit, cell = baseMats.cell, infected = baseMats.infected, dead = baseMats.dead,
                floor = floor, wall = wall, ridge = ridge, mucus = baseMats.mucus, gate = baseMats.gate, clear = baseMats.clear,
            };

            // ---------- Act 1: the hand ----------
            var t = acts[0];
            Use(metal, metal, grime);
            Room(t, "Door handle", 0f, 24f, 10f, YH, closedStart: true);
            for (int i = 0; i < 6; i++)
                Box(t, grime, "Grime", new Vector3(Rand(-3.5f, 3.5f), YH + 0.02f, Rand(4f, 20f)), new Vector3(Rand(1f, 2.5f), 0.04f, Rand(1f, 2.5f)), collider: false);
            var gHandle = Passage(t, 24f, 28f, YH);

            Use(skin, skinFold, skinFold);
            Room(t, "Palm", 28f, 68f, 24f, YH);
            for (int i = 0; i < 4; i++)   // palm creases: low lines you walk over
                Box(t, skinFold, "Palm crease", new Vector3(Rand(-4f, 4f), YH + 0.12f, 34f + i * 8f), new Vector3(Rand(10f, 16f), 0.24f, 0.5f),
                    Quaternion.Euler(0f, Rand(-25f, 25f), 0f));
            // The thumb and the gaps between the fingers: the spots a quick rinse misses (fact 123).
            Shelter(t, skinFold, "Thumb fold", new Vector3(-9.5f, YH, 42f), new Vector3(4f, 2.5f, 6f), false);
            Shelter(t, skinFold, "Between the fingers", new Vector3(9.5f, YH, 62f), new Vector3(4f, 2.5f, 5f), false);
            var gPalm = Passage(t, 68f, 72f, YH);

            Room(t, "Fingertips", 72f, 96f, 16f, YH);
            // Three fingers: lanes split by two low walls, each ending under a nail.
            Box(t, skinFold, "Between two fingers", new Vector3(-2.8f, YH + 1f, 82f), new Vector3(0.6f, 2f, 14f));
            Box(t, skinFold, "Between two fingers", new Vector3(2.8f, YH + 1f, 82f), new Vector3(0.6f, 2f, 14f));
            foreach (float x in new[] { -5.4f, 0f, 5.4f })
                Shelter(t, nail, "Under the nail", new Vector3(x, YH, 92f), new Vector3(4.6f, 2.5f, 4f), true);
            var gFinger = Passage(t, 96f, 100f, YH);
            Use(tongue, cheek, tooth);
            Ramp(t, 100f, 108f, YH, YM, 6f);

            var wash = new GameObject("Hand washing (water sweeps over the palm and fingers)");
            wash.transform.position = new Vector3(0f, YH, 62f);
            var hw = wash.AddComponent<HandWash>();
            hw.areaSize = new Vector3(26f, 8f, 68f);
            hw.lastHandRegion = 2;
            var waterLook = Box(moving, water, "Hand-wash water", new Vector3(0f, YH + 0.6f, 62f), new Vector3(26f, 1.2f, 4f), collider: false);
            waterLook.isStatic = false;
            hw.water = waterLook.transform;
            var sendBack = new GameObject("Washed off: back to the door handle").transform;
            sendBack.position = new Vector3(0f, YH + 0.1f, 18f);
            hw.sendBackTo = sendBack;

            // ---------- Act 2: mouth, food pipe, stomach ----------
            t = acts[1];
            Room(t, "Mouth", 108f, 132f, 18f, YM);
            for (int i = 0; i < 5; i++)
                foreach (float side in new[] { -1f, 1f })
                    Box(t, tooth, "Tooth", new Vector3(side * 7.6f, YM + 0.8f, 111f + i * 4.5f), new Vector3(1.6f, 1.6f, 2.6f));
            Box(t, tongue, "Tongue", new Vector3(0f, YM + 0.15f, 120f), new Vector3(8f, 0.3f, 16f));
            Flow(t, "Saliva (carries food back to swallow)", new Vector3(0f, YM, 121f), Vector3.forward, 10f, 20f, 1.2f, null);
            var gMouth = Passage(t, 132f, 136f, YM);

            Use(stomachMat, stomachMat, stomachMat);
            var pipeA = new Vector3(0f, YM, 136f); var pipeB = new Vector3(0f, YS, 176f);
            Corridor(t, "Food pipe", pipeA, pipeB, 6f);
            var pipeDir = (pipeB - pipeA).normalized;
            Flow(t, "Food pipe peristalsis (pushes down)", (pipeA + pipeB) / 2f, pipeDir, 5f, Vector3.Distance(pipeA, pipeB) - 2f, 0f, typeof(Peristalsis));
            Card(t, "event:peristalsis", new Vector3(0f, YM - 1f, 140f), new Vector3(8f, 8f, 8f),
                "Peristalsis: the food pipe squeezes everything down, one way only. Ride the wave.");
            var gPipe = Passage(t, 176f, 180f, YS);

            Room(t, "Stomach", 180f, 220f, 26f, YS);
            for (int i = 0; i < 5; i++)   // rugae: the stomach lining's folds
                Box(t, stomachMat, "Stomach fold", new Vector3(-10f + i * 5f, YS + 0.15f, 200f), new Vector3(0.8f, 0.3f, 34f));
            foreach (var (x, z) in new[] { (-6f, 190f), (6f, 200f), (-4f, 211f) })
            {
                var pool = new GameObject("Acid pool");
                pool.transform.SetParent(t, false);
                pool.transform.position = new Vector3(x, YS, z);
                pool.AddComponent<AcidPool>().size = new Vector3(7f, 2f, 6f);
                Box(t, acidMat, "Acid (look)", new Vector3(x, YS + 0.03f, z), new Vector3(7f, 0.06f, 6f), collider: false);
            }
            Flow(t, "Stomach churning (swaps side)", new Vector3(0f, YS, 200f), Vector3.right, 24f, 38f, 0f, typeof(Churn));
            var gStomach = Passage(t, 220f, 224f, YS);
            Use(gutMat, gutMat, villusMat);
            var pyA = new Vector3(0f, YS, 224f); var pyB = new Vector3(0f, YI, 236f);
            Corridor(t, "Duodenal bulb (down from the stomach)", pyA, pyB, 6f);
            var valve = new GameObject("Pyloric sphincter (the stomach's exit valve)");
            valve.transform.position = new Vector3(0f, YS, 225.5f);
            var door = Box(moving, baseMats.gate, "Pyloric sphincter (door)", new Vector3(0f, YS + H / 2f, 225.5f), new Vector3(6f, H, 0.8f));
            door.isStatic = false;
            Obstacle(door);
            var py = valve.AddComponent<Pylorus>();
            py.door = door.transform;
            py.closedPosition = door.transform.position;
            py.openPosition = door.transform.position + Vector3.up * (H - 0.3f);

            // ---------- Act 3: the small intestine ----------
            t = acts[2];
            Room(t, "Duodenum", 236f, 266f, 18f, YI);
            Villi(t, villusMat, 236f, 266f, 18f);
            Cyl(t, M("Bile duct opening", new Color(0.55f, 0.6f, 0.25f)), "Bile duct opening", new Vector3(-9.2f, YI + 3f, 250f), 2f, 0.4f)
                .transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Card(t, "event:villi", new Vector3(0f, YI + 2f, 242f), new Vector3(18f, 8f, 10f),
                "Villi! The gut lining is covered in tiny fingers. Norovirus infects the cells on them.");
            Flow(t, "Peristalsis (pushes along the gut)", new Vector3(0f, YI, 251f), Vector3.forward, 4f, 26f, 0f, typeof(Peristalsis));
            var gDuo = Passage(t, 266f, 270f, YI);
            Room(t, "Jejunum", 270f, 310f, 18f, YI);
            Villi(t, villusMat, 270f, 310f, 18f);
            Flow(t, "Peristalsis (pushes along the gut)", new Vector3(0f, YI, 290f), Vector3.forward, 4f, 36f, 0f, typeof(Peristalsis));
            var gJej = Passage(t, 310f, 314f, YI);
            Room(t, "Ileum", 314f, 350f, 22f, YI);
            Villi(t, villusMat, 314f, 350f, 22f);
            // A Peyer's patch: a lump of immune tissue in the gut wall (fact 128).
            var patch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            patch.name = "Peyer's patch";
            patch.transform.SetParent(t, false);
            patch.transform.position = new Vector3(-6f, YI + 0.2f, 335f);
            patch.transform.localScale = new Vector3(5f, 1.4f, 8f);
            patch.GetComponent<Renderer>().sharedMaterial = patchMat;
            patch.isStatic = true;
            mats = baseMats;

            // ---------- Body cells (only in the small intestine: norovirus infects gut cells, fact 126) ----------
            CellsInRoom(236f, 266f, 18f, YI, 10);
            CellsInRoom(270f, 310f, 18f, YI, 14);
            CellsInRoom(314f, 350f, 22f, YI, 12);

            // ---------- Regions ----------
            var r = new List<Region>
            {
                MakeRegion("Door handle", 1, RegionKind.Cross, 0f, 26f, 12f, YH, gHandle, "Ali grabs the toilet door handle on his way out.", "Get viruses to where Ali's hand grabs the handle"),
                MakeRegion("Palm", 1, RegionKind.Cross, 26f, 70f, 26f, YH, gPalm, "Ali wipes his hands on his trousers.", "Get viruses across the palm to the fingers"),
                MakeRegion("Fingertips", 1, RegionKind.Cross, 70f, 98f, 18f, YH, gFinger, "Ali picks up his sandwich.", "Get viruses to the fingertips: they touch the sandwich"),
                MakeRegion("Mouth", 2, RegionKind.Cross, 98f, 134f, 20f, YM, gMouth, "Ali eats his sandwich. He didn't wash his hands.", "Get viruses to the back of the mouth, where Ali swallows"),
                MakeRegion("Food pipe", 2, RegionKind.Cross, 134f, 178f, 10f, YS, gPipe, "Ali's lunch slides down. So do you.", "Ride the food pipe down to the stomach", 3f, 18f),
                MakeRegion("Stomach", 2, RegionKind.Cross, 178f, 222f, 28f, YS, gStomach, "Ali's stomach feels a little strange.", "Get viruses to the stomach's exit"),
                MakeRegion("Duodenum", 3, RegionKind.InfectCells, 222f, 268f, 20f, YI, gDuo, "Ali feels sick and has stomach cramps.", "Infect cells in the duodenum", 3f, 16f),
                MakeRegion("Jejunum", 3, RegionKind.InfectCells, 268f, 312f, 20f, YI, gJej, "Ali keeps running to the toilet.", "Infect cells in the jejunum"),
                MakeRegion("Ileum", 3, RegionKind.InfectCells, 312f, 352f, 24f, YI, null, "Ali is in bed with a low fever, aching all over.", "Infect cells in the ileum"),
            };
            for (int i = 0; i < r.Count; i++) r[i].order = i;

            var map = new[]
            {
                new Vector2(0.14f, 0.17f), new Vector2(0.14f, 0.33f), new Vector2(0.14f, 0.25f),   // handle, palm, fingertips
                new Vector2(0.5f, 0.27f), new Vector2(0.5f, 0.45f), new Vector2(0.59f, 0.62f),      // mouth, food pipe, stomach
                new Vector2(0.68f, 0.72f), new Vector2(0.33f, 0.8f), new Vector2(0.5f, 0.82f),      // duodenum, jejunum, ileum
            };
            for (int i = 0; i < r.Count; i++) r[i].bodyMapPoints = new[] { map[i] };

            Goal(r[0], new Vector3(0f, YH, 21f), 8);
            Goal(r[1], new Vector3(0f, YH, 65f), 8);
            Goal(r[2], new Vector3(0f, YH, 93f), 8);
            Goal(r[3], new Vector3(0f, YM, 129f), 8);
            Goal(r[4], new Vector3(0f, YS + 0.3f, 172f), 8);
            Goal(r[5], new Vector3(0f, YS, 216f), 8);

            Rally(r[0], new Vector3(0f, YH, 3f)); Rally(r[1], new Vector3(0f, YH, 31f)); Rally(r[2], new Vector3(0f, YH, 75f));
            Rally(r[3], new Vector3(0f, YM, 111f)); Rally(r[4], new Vector3(0f, YM - 0.5f, 139f)); Rally(r[5], new Vector3(0f, YS, 183f));
            Rally(r[6], new Vector3(0f, YI, 239f)); Rally(r[7], new Vector3(0f, YI, 273f)); Rally(r[8], new Vector3(0f, YI, 317f));

            // Immune cells only where they really are: in the gut wall (act 3).
            Spawns(r[6], new Vector3(-5f, YI, 262f), new Vector3(5f, YI, 262f));
            Spawns(r[7], new Vector3(-5f, YI, 305f), new Vector3(5f, YI, 305f), new Vector3(0f, YI, 290f));
            Spawns(r[8], new Vector3(-6f, YI, 331f), new Vector3(-6f, YI, 339f), new Vector3(6f, YI, 345f));
            r[8].residentImmune = AssetDatabase.LoadAssetAtPath<UnitDefinition>($"{CoreTestSetup.UnitDir}/Macrophage.asset");
            r[8].residentCount = 3;

            var session = MakeSession(config);
            var vomit = session.gameObject.AddComponent<VomitEvent>();
            vomit.areas = new[]
            {
                new Bounds(new Vector3(0f, (YM + YS) / 2f + 2f, 156f), new Vector3(10f, 16f, 44f)),   // food pipe
                new Bounds(new Vector3(0f, YS + 3f, 200f), new Vector3(28f, 10f, 44f)),              // stomach
            };
            var mouth = new GameObject("Vomit goes this way (the mouth)").transform;
            mouth.position = new Vector3(0f, YM, 118f);
            vomit.mouth = mouth;
        }

        /// <summary>A low overhang (a fold of skin, a nail) with a SafeSpot under it: hand washing misses what hides here.</summary>
        static void Shelter(Transform parent, Material m, string name, Vector3 floorCenter, Vector3 size, bool missedByProperWash)
        {
            Box(parent, m, name + " (roof)", floorCenter + Vector3.up * (size.y + 0.25f), new Vector3(size.x, 0.5f, size.z));
            var spot = new GameObject(name + " (safe from washing)");
            spot.transform.SetParent(parent, false);
            spot.transform.position = floorCenter;
            var s = spot.AddComponent<SafeSpot>();
            s.size = size;
            s.missedByProperWash = missedByProperWash;
        }

        /// <summary>A push zone with no strands or droplets (saliva, peristalsis, churning). push 0 = set by its component.</summary>
        static void Flow(Transform parent, string name, Vector3 center, Vector3 dir, float width, float length, float push, System.Type driver)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center + Vector3.up * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(dir);
            go.AddComponent<BoxCollider>().size = new Vector3(width, 1f, length);
            var z = go.AddComponent<MucusZone>();
            z.pushSpeed = push;
            z.metresPerStrand = 0f;
            z.metresPerCloud = 0f;
            if (driver != null) go.AddComponent(driver);
        }

        static void Card(Transform parent, string id, Vector3 center, Vector3 size, string radio)
        {
            var go = new GameObject($"Encyclopedia card zone ({id})");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var c = go.AddComponent<CardZone>();
            c.cardId = id; c.size = size; c.radioLine = radio;
        }

        /// <summary>Villi: finger-like pillars in two strips, leaving the middle and the cells along the walls free.</summary>
        static void Villi(Transform parent, Material m, float z0, float z1, float width)
        {
            float inner = 2.4f, outer = width / 2f - 4.7f;
            for (float z = z0 + 3f; z < z1 - 2f; z += 3.2f)
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * Rand(inner, Mathf.Max(inner, outer));
                    Cyl(parent, m, "Villus", new Vector3(x, YI + 1.6f, z + Rand(-0.6f, 0.6f)), 1.1f, 3.2f);
                }
        }
    }
}
