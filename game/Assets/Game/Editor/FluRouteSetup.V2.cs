using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// Menu: Pathogen Commander → Flu → Create flu v2 scene (new map). The map redesign (design 19.3.5,
    /// docs/map_redesign_proposal.md) with Claude's picks until the team ticks the choices:
    ///   - Ali breathes: the air pushes you deeper on the in-breath and back on the out-breath (BreathingCycle).
    ///   - Act 1, option A: the nasal cavity has three floors, one per turbinate, joined by ramps, with holes to drop through.
    ///   - Act 2: the epiglottis closes when Ali swallows (SwallowGate) and a food-pipe dead end (FoodPipeEnd);
    ///     the vocal folds open and close with the breath and snap shut when Ali talks (VocalFolds);
    ///     the windpipe's cartilage rings make ledges.
    ///   - Act 3, option B: two big branches; the right one is wider and steeper (a slide), the heart beats
    ///     next to the left one (HeartWall); the air sacs swell with each breath (InflatingRoom).
    ///   - Marked grapple points for the HA hook (GrapplePoint).
    /// A new scene: the old Flu scene stays until v2 is playtested and better. Same data assets as the old one.
    /// Moving parts sit outside the level root, so they're not baked into the NavMesh: they carve it instead.
    /// </summary>
    public static partial class FluRouteSetup
    {
        const string ScenePathV2 = "Assets/Game/Scenes/Flu v2.unity";
        const float HN = 14f;               // the nasal cavity's walls: three floors high
        const float D1 = 4.5f, D2 = 9f;     // the middle and upper passages (on top of the lower turbinates)
        const float RightDrop = 5f;         // the right main bronchus goes this much further down (steeper)

        static Transform moving;

        [MenuItem("Pathogen Commander/Flu/Create flu v2 scene (new map)", true)]
        static bool NotPlaying2() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Flu/Create flu v2 scene (new map)", priority = 12)]
        public static void CreateSceneV2()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareMaterials();
            var config = CreateFluData();
            // The moving airway's numbers (only created if missing, so tuning is kept).
            var airway = CoreTestSetup.Asset<AirwaySettings>($"{CoreTestSetup.DataDir}/Airway settings.asset", a => { });
            if (config.airway == null) { config.airway = airway; EditorUtility.SetDirty(config); }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rnd = new System.Random(2204);
            BuildAirwayV2(config);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePathV2));
            EditorSceneManager.SaveScene(scene, ScenePathV2);
            TeachingTexts.FillUnitCards();
            AssetDatabase.SaveAssets();
            Debug.Log("Flu v2 scene (new map) created at " + ScenePathV2 + ". Press Play. The old Flu scene is unchanged.");
        }

        [MenuItem("Pathogen Commander/Flu/Open flu v2 scene (new map)", true)]
        static bool NotPlaying3() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Pathogen Commander/Flu/Open flu v2 scene (new map)", priority = 13)]
        public static void OpenSceneV2()
        {
            if (!File.Exists(ScenePathV2)) { CreateSceneV2(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePathV2);
        }

        static void BuildAirwayV2(GameConfig config)
        {
            var acts = LightAndRoots();
            moving = new GameObject("Moving airway (outside the level: not baked into the NavMesh)").transform;
            var grapples = new GameObject("Grapple points (HA hook)").transform;

            // ---------- Act 1: the nose ----------
            var t = acts[0];
            Room(t, "Nostril", 0f, 24f, 12f, Y1, closedStart: true);
            for (int i = 0, tries = 0; i < 16 && tries < 400; tries++)
            {
                var p = new Vector3(Rand(-4.6f, 4.6f), Y1, Rand(7f, 17f));
                if (Physics.CheckSphere(p + Vector3.up * 3f, 1.1f)) continue;
                var hair = Cyl(t, mats.ridge, "Nose hair", p + Vector3.up * 3f, 0.45f, 6f);
                hair.AddComponent<NoseHair>();
                Physics.SyncTransforms();
                i++;
            }
            var gNostril = Passage(t, 24f, 28f, Y1);
            NasalCavityThreeFloors(t, 28f, 68f, 24f);
            Grapple(grapples, new Vector3(-11.3f, D1 + 2.2f, 34f));   // up to the middle passage
            Grapple(grapples, new Vector3(11.3f, D2 + 2.2f, 40f));    // up to the upper passage
            Grapple(grapples, new Vector3(-11.3f, D2 + 2.2f, 47f));
            var gNasal = Passage(t, 68f, 72f, Y1);
            // The end wall's top part over the passage (the cavity is taller than the passage).
            Box(t, mats.wall, "End wall (top)", new Vector3(0f, Y1 + H + (HN - H) / 2f, 68f), new Vector3(6f, HN - H, 1f));
            Room(t, "Back of the nose", 72f, 92f, 16f, Y1);
            Mucus(t, "Mucus floor", new Vector3(0f, Y1, 82f), 14f, 16f, 2f);
            var gBack = Passage(t, 92f, 96f, Y1);
            Ramp(t, 96f, 104f, Y1, Y2, 6f);

            // ---------- Act 2: the throat ----------
            t = acts[1];
            RoomWithSideDoor(t, "Throat", 104f, 134f, 18f, Y2, 123.5f, 129.5f);
            FoodPipe(t, new Vector3(9.5f, Y2, 126.5f), new Vector3(32f, Y2, 126.5f));
            var gThroat = Passage(t, 134f, 138f, Y2);
            Epiglottis(new Vector3(0f, Y2, 134.4f));
            Room(t, "Voice box", 138f, 160f, 10f, Y2);
            VocalFoldsAt(new Vector3(0f, Y2, 150f), 10f);
            var gVoice = Passage(t, 160f, 164f, Y2);
            Room(t, "Windpipe", 164f, 214f, 12f, Y2);
            for (int i = 0; i < 7; i++)
            {
                // C-shaped cartilage rings: they stick out as ledges along the sides and over the top.
                float z = 169f + i * 7f;
                Box(t, mats.ridge, $"Cartilage ring {i + 1} (top)", new Vector3(0f, Y2 + H - 0.5f, z), new Vector3(12f, 0.6f, 0.8f));
                Box(t, mats.ridge, $"Cartilage ring {i + 1} (left ledge)", new Vector3(-5.3f, Y2 + 3.2f, z), new Vector3(1.4f, 0.4f, 1.6f));
                Box(t, mats.ridge, $"Cartilage ring {i + 1} (right ledge)", new Vector3(5.3f, Y2 + 3.2f, z), new Vector3(1.4f, 0.4f, 1.6f));
                if (i % 2 == 1) Grapple(grapples, new Vector3(0f, Y2 + H - 1.1f, z));
            }
            Mucus(t, "Mucus escalator (carries you back up)", new Vector3(0f, Y2, 189f), 10f, 38f, 2.8f);
            var gWind = Passage(t, 214f, 218f, Y2);
            Ramp(t, 218f, 226f, Y2, Y3, 6f);

            // ---------- Act 3: the lungs (option B: two big branches) ----------
            t = acts[2];
            var j0 = new Vector3(0f, Y3, 232f);
            Corridor(t, "Trunk", new Vector3(0f, Y3, 226f), j0, 6f);
            float yR = Y3 - RightDrop;
            var ra = new Vector3(10f, yR, 256f); var rb = new Vector3(18f, yR, 280f); var rc = new Vector3(24f, yR, 302f);
            var la = new Vector3(-9f, Y3, 256f); var lb = new Vector3(-16f, Y3, 280f); var lc = new Vector3(-22f, Y3, 302f);
            const float wR = 8f, wL = 6f, wBr = 4.5f, sac = 16f;

            var split = InnerWallStart(j0, ra, wR, la, wL);
            // The right bronchus stays level until it has left the left one, then slides down (so no floor overlaps).
            var drFlat = ra - j0; drFlat.y = 0f; drFlat.Normalize();
            var rMid = j0 + drFlat * (split + 2f);
            Corridor(t, "Right main bronchus (wider)", j0, rMid, wR, innerFrom: split, innerSide: -1);
            Corridor(t, "Right main bronchus (steeper: a slide)", rMid, ra, wR, capOpening: wBr);
            Corridor(t, "Left main bronchus (the heart beats next to it)", j0, la, wL, innerFrom: split, innerSide: +1, capOpening: wBr);
            {
                var dr = (ra - j0); dr.y = 0f; dr.Normalize();
                var dl = (la - j0); dl.y = 0f; dl.Normalize();
                var tipR = j0 + dr * split - Vector3.Cross(Vector3.up, dr) * (wR / 2f + 0.5f);
                var tipL = j0 + dl * split + Vector3.Cross(Vector3.up, dl) * (wL / 2f + 0.5f);
                var tip = (tipR + tipL) / 2f;
                Cyl(t, mats.wall, "Carina (where the airway splits)", new Vector3(tip.x, Y3 - RightDrop / 2f + H / 2f, tip.z),
                    Vector3.Distance(tipR, tipL) + 2.2f, H + RightDrop);
                Grapple(grapples, new Vector3(tip.x, Y3 + H + 0.5f, tip.z));   // on the carina ridge, above the split
                var patchAt = j0 + (dr + dl).normalized * (split - 2f);
                var patch = Cyl(t, mats.floor, "Floor (in front of the carina)", new Vector3(patchAt.x, Y3 - 0.25f, patchAt.z), 7f, 0.5f);
                Object.DestroyImmediate(patch.GetComponent<Collider>());
                patch.AddComponent<MeshCollider>();
            }
            Joint(t, j0, 4.6f, new[] { Vector3.back, (ra - j0).normalized, (la - j0).normalized }, new[] { 6f, wR, wL });
            Heart(t.Find("Left main bronchus (the heart beats next to it)/Wall left"), j0, la, wL);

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
            BreathingSacs("Air sacs (right) breathing", rc, (rc - rb).normalized, sac);
            BreathingSacs("Air sacs (left) breathing", lc, (lc - lb).normalized, sac);

            // ---------- Body cells ----------
            CellsInRoom(72f, 92f, 16f, Y1, 10);
            CellsInRoomWithDoor(104f, 134f, 18f, Y2, 12);
            CellsInRoom(164f, 214f, 12f, Y2, 14);
            CellsAlong(j0, rMid, wR, 3, 3f); CellsAlong(rMid, ra, wR, 4, 1f); CellsAlong(j0, la, wL, 6, 3f);
            CellsAlong(ra, rb, wBr, 6, 1f); CellsAlong(la, lb, wBr, 5, 1f);
            CellsInChamber(rc, (rc - rb).normalized, sac, 10);
            CellsInChamber(lc, (lc - lb).normalized, sac, 10);
            // (The nasal cavity's 16 cells are placed on its three floors by NasalCavityThreeFloors.)

            // ---------- Regions (the same 9, in route order) ----------
            var r = new List<Region>
            {
                MakeRegion("Nostril", 1, RegionKind.Cross, 0f, 26f, 14f, Y1, gNostril, "Ali sneezes. Then again.", "Walk viruses past the nose hairs"),
                MakeRegion("Nasal cavity", 1, RegionKind.InfectCells, 26f, 70f, 26f, Y1, gNasal, "Ali has a runny, stuffy nose.", "Infect cells in the nasal cavity", 3f, HN + 6f),
                MakeRegion("Back of the nose", 1, RegionKind.InfectCells, 70f, 94f, 18f, Y1, gBack, "Ali's nose is completely blocked.", "Infect cells at the back of the nose"),
                MakeRegion("Throat", 2, RegionKind.InfectCells, 94f, 136f, 20f, Y2, gThroat, "Ali's throat is sore.", "Infect cells in the throat"),
                MakeRegion("Voice box", 2, RegionKind.Cross, 136f, 162f, 12f, Y2, gVoice, "Ali's voice is hoarse.", "Get viruses through the voice box"),
                MakeRegion("Windpipe", 2, RegionKind.InfectCells, 162f, 226f, 14f, Y2, gWind, "Ali has a dry cough. He's staying home.", "Infect cells in the windpipe"),
                MakeRegion("Bronchi", 3, RegionKind.InfectCells, 226f, 258f, 70f, Y3, gBronchi, "Ali's chest feels tight.", "Infect cells in the bronchi", 3f + RightDrop, 12f + RightDrop),
                MakeRegion("Bronchioles", 3, RegionKind.InfectCells, 258f, 285f, 70f, Y3, gBronchioles, "Ali is short of breath.", "Infect cells in the bronchioles", 3f + RightDrop, 12f + RightDrop),
                MakeRegion("Air sacs", 3, RegionKind.InfectCells, 285f, 322f, 80f, Y3, null, "Ali is in bed with a high fever.", "Infect cells in the air sacs", 3f + RightDrop, 12f + RightDrop),
            };
            for (int i = 0; i < r.Count; i++) r[i].order = i;
            for (int i = 6; i < 9; i++) r[i].lowerAirway = true;
            var map = new[]
            {
                new[] { new Vector2(0.5f, 0.29f) }, new[] { new Vector2(0.5f, 0.17f) }, new[] { new Vector2(0.5f, 0.23f) },
                new[] { new Vector2(0.5f, 0.36f) }, new[] { new Vector2(0.5f, 0.43f) }, new[] { new Vector2(0.5f, 0.53f) },
                new[] { new Vector2(0.42f, 0.62f), new Vector2(0.58f, 0.62f) },
                new[] { new Vector2(0.36f, 0.72f), new Vector2(0.65f, 0.72f) },
                new[] { new Vector2(0.33f, 0.83f), new Vector2(0.67f, 0.83f) },
            };
            for (int i = 0; i < r.Count; i++) r[i].bodyMapPoints = map[i];

            Goal(r[0], new Vector3(0f, Y1, 21f), 10);
            Goal(r[4], new Vector3(0f, Y2, 156f), 14);   // past the vocal folds: time the crossing with the breath

            Rally(r[0], new Vector3(0f, Y1, 3f)); Rally(r[1], new Vector3(0f, Y1, 31f)); Rally(r[2], new Vector3(0f, Y1, 75f));
            Rally(r[3], new Vector3(0f, Y2, 107f)); Rally(r[4], new Vector3(0f, Y2, 141f)); Rally(r[5], new Vector3(0f, Y2, 167f));
            Rally(r[6], new Vector3(0f, Y3, 229f)); Rally(r[7], ra + (rb - ra).normalized * 3f); Rally(r[8], rFront + (rc - rb).normalized * 2f);

            Spawns(r[0], new Vector3(-3f, Y1, 22f), new Vector3(3f, Y1, 22f));
            Spawns(r[1], new Vector3(-8f, Y1, 64f), new Vector3(4f, D1, 62f), new Vector3(0f, D2, 64f));   // one per floor
            Spawns(r[2], new Vector3(-5f, Y1, 89f), new Vector3(5f, Y1, 89f));
            Spawns(r[3], new Vector3(-6f, Y2, 131f), new Vector3(-6f, Y2, 112f));
            Spawns(r[4], new Vector3(-2.5f, Y2, 158f), new Vector3(2.5f, Y2, 158f));
            Spawns(r[5], new Vector3(-4f, Y2, 210f), new Vector3(4f, Y2, 210f), new Vector3(0f, Y2, 195f));
            Spawns(r[6], ra, la);
            Spawns(r[7], rb, lb);
            Spawns(r[8], rc, lc);
            r[8].residentImmune = AssetDatabase.LoadAssetAtPath<UnitDefinition>($"{CoreTestSetup.UnitDir}/Alveolar macrophage.asset");
            r[8].residentCount = 4;

            // The swallowed commander comes back here (the start of the throat).
            var backUp = new GameObject("Food pipe: sent back to here").transform;
            backUp.position = new Vector3(0f, Y2 + 0.1f, 108f);
            foreach (var end in foodPipeEnds) if (end != null) end.sendBackTo = backUp;
            foodPipeEnds.Clear();

            var session = MakeSession(config);

            // Ali breathes: the airway's centre line, from the nose to each lung.
            var breath = session.gameObject.AddComponent<BreathingCycle>();
            breath.trunk = new[]
            {
                new Vector3(0f, Y1, 0f), new Vector3(0f, Y1, 96f), new Vector3(0f, Y2, 104f),
                new Vector3(0f, Y2, 218f), new Vector3(0f, Y3, 226f), j0,
            };
            breath.rightBranch = new[] { j0, rMid, ra, rb, rc };
            breath.leftBranch = new[] { j0, la, lb, lc };
        }

        // ================= New building blocks =================

        /// <summary>
        /// Act 1, option A: the turbinates split the nasal cavity into three passages, one above the other.
        /// Lower: short, with a mucus river. Middle: the main one. Upper: long and quiet, few cells.
        /// Ramps join them (units walk these), and holes let you drop down (a shortcut).
        /// </summary>
        static void NasalCavityThreeFloors(Transform parent, float z0, float z1, float width)
        {
            var room = new GameObject("Nasal cavity (three passages)").transform;
            room.SetParent(parent, false);
            float len = z1 - z0, cz = (z0 + z1) / 2f, half = width / 2f;
            Box(room, mats.floor, "Floor (lower passage)", new Vector3(0f, Y1 - 0.25f, cz), new Vector3(width, 0.5f, len));
            Box(room, mats.wall, "Wall left", new Vector3(-half - 0.5f, Y1 + HN / 2f, cz), new Vector3(1f, HN, len));
            Box(room, mats.wall, "Wall right", new Vector3(half + 0.5f, Y1 + HN / 2f, cz), new Vector3(1f, HN, len));
            float side = (width - 6f) / 2f;
            foreach (float z in new[] { z0, z1 })
            {
                // End walls: an opening at the bottom only (the passages in and out are on the lower floor).
                Box(room, mats.wall, "End wall", new Vector3(-(3f + side / 2f), Y1 + HN / 2f, z), new Vector3(side, HN, 1f));
                Box(room, mats.wall, "End wall", new Vector3(3f + side / 2f, Y1 + HN / 2f, z), new Vector3(side, HN, 1f));
            }
            Box(room, mats.wall, "End wall (top, entrance)", new Vector3(0f, Y1 + H + (HN - H) / 2f, z0), new Vector3(6f, HN - H, 1f));

            // The middle floor (on top of the lower turbinate). Gaps: the ramp up from below (left, front),
            // the ramp back down (right, back), and a hole in the middle to drop through.
            Deck(room, "Middle passage floor (lower turbinate)", D1, -8f, -2f, z0, 55f);
            Deck(room, "Middle passage floor (lower turbinate)", D1, 2f, 12f, z0, 55f);
            Deck(room, "Middle passage floor (lower turbinate)", D1, -2f, 2f, z0, 46f);
            Deck(room, "Middle passage floor (lower turbinate)", D1, -2f, 2f, 50f, 55f);
            Deck(room, "Middle passage floor (lower turbinate)", D1, -12f, -8f, 41f, z1);
            Deck(room, "Middle passage floor (lower turbinate)", D1, -8f, 8f, 55f, z1);
            // The upper floor (on top of the middle turbinate).
            Deck(room, "Upper passage floor (middle turbinate)", D2, -8f, 8f, z0, 58f);
            Deck(room, "Upper passage floor (middle turbinate)", D2, -8f, -2f, 58f, 62f);
            Deck(room, "Upper passage floor (middle turbinate)", D2, 2f, 8f, 58f, 62f);
            Deck(room, "Upper passage floor (middle turbinate)", D2, -8f, 8f, 62f, z1);
            Deck(room, "Upper passage floor (middle turbinate)", D2, 8f, 12f, 53f, z1);
            Deck(room, "Upper passage floor (middle turbinate)", D2, -12f, -8f, z0, 55f);

            // Ramps: up on one side, down on the other, so units can always walk to every floor.
            RampAt(room, "Ramp up to the middle passage", -10f, 30f, 41f, Y1, D1, 4f);
            RampAt(room, "Ramp up to the upper passage", 10f, 42f, 53f, D1, D2, 4f);
            RampAt(room, "Ramp down from the upper passage", -10f, 55f, 66f, D2, D1, 4f);
            RampAt(room, "Ramp down from the middle passage", 10f, 55f, 66f, D1, Y1, 4f);

            // Edges of the turbinates: low ridges you can see from below, and walk along above.
            Box(room, mats.ridge, "Turbinate edge (lower)", new Vector3(0f, D1 - 0.7f, 40f), new Vector3(10f, 0.9f, 1f), collider: false);
            Box(room, mats.ridge, "Turbinate edge (middle)", new Vector3(0f, D2 - 0.7f, 44f), new Vector3(10f, 0.9f, 1f), collider: false);

            // Lower passage: short but full of mucus (a river that pushes you back to the nostril).
            Mucus(room, "Mucus river (lower passage)", new Vector3(0f, Y1, 48f), 22f, 36f, 2.8f);

            // 16 cells: 6 below, 6 in the middle, 4 up top (quiet).
            // (Lower cells stay out of the ramp strips along the side walls, |x| > 8.)
            for (int i = 0; i < 6; i++) Cell(new Vector3(i % 2 == 0 ? -6f : 6f, Y1, Mathf.Lerp(z0 + 4f, z1 - 4f, (i + 0.5f) / 6f)));
            for (int i = 0; i < 6; i++) Cell(new Vector3(i % 2 == 0 ? -6.5f : 6.5f, D1, Mathf.Lerp(z0 + 3f, 53f, (i + 0.5f) / 6f)));
            for (int i = 0; i < 4; i++) Cell(new Vector3(i % 2 == 0 ? -6.5f : 6.5f, D2, Mathf.Lerp(z0 + 4f, z1 - 4f, (i + 0.5f) / 4f)));
        }

        /// <summary>A floor slab whose top is at y, from x0 to x1 and z0 to z1.</summary>
        static void Deck(Transform parent, string name, float y, float x0, float x1, float z0, float z1)
        {
            Box(parent, mats.floor, name, new Vector3((x0 + x1) / 2f, y - 0.25f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.5f, z1 - z0));
        }

        /// <summary>A ramp along +Z at x, from height yFrom at z0 to yTo at z1 (no walls).</summary>
        static void RampAt(Transform parent, string name, float x, float z0, float z1, float yFrom, float yTo, float width)
        {
            float len = z1 - z0, drop = yFrom - yTo;
            float slopeLen = Mathf.Sqrt(len * len + drop * drop);
            float angle = Mathf.Atan2(drop, len) * Mathf.Rad2Deg;
            Box(parent, mats.floor, name, new Vector3(x, (yFrom + yTo) / 2f - 0.25f, (z0 + z1) / 2f),
                new Vector3(width, 0.5f, slopeLen + 0.6f), Quaternion.Euler(angle, 0f, 0f));
        }

        /// <summary>A room like Room(), with a door in its right wall from doorZ0 to doorZ1 (the food pipe).</summary>
        static void RoomWithSideDoor(Transform parent, string name, float z0, float z1, float width, float y, float doorZ0, float doorZ1)
        {
            var room = new GameObject(name).transform;
            room.SetParent(parent, false);
            float len = z1 - z0, cz = (z0 + z1) / 2f;
            Box(room, mats.floor, "Floor", new Vector3(0f, y - 0.25f, cz), new Vector3(width, 0.5f, len));
            Box(room, mats.wall, "Wall left", new Vector3(-width / 2f - 0.5f, y + H / 2f, cz), new Vector3(1f, H, len));
            Box(room, mats.wall, "Wall right (front)", new Vector3(width / 2f + 0.5f, y + H / 2f, (z0 + doorZ0) / 2f), new Vector3(1f, H, doorZ0 - z0));
            Box(room, mats.wall, "Wall right (back)", new Vector3(width / 2f + 0.5f, y + H / 2f, (doorZ1 + z1) / 2f), new Vector3(1f, H, z1 - doorZ1));
            float side = (width - 6f) / 2f;
            foreach (float z in new[] { z0, z1 })
            {
                Box(room, mats.wall, "End wall", new Vector3(-(3f + side / 2f), y + H / 2f, z), new Vector3(side, H, 1f));
                Box(room, mats.wall, "End wall", new Vector3(3f + side / 2f, y + H / 2f, z), new Vector3(side, H, 1f));
            }
        }

        static void CellsInRoomWithDoor(float z0, float z1, float width, float y, int count)
        {
            // Like CellsInRoom, but none in the food pipe's doorway (right wall, z 123.5-129.5).
            for (int i = 0; i < count; i++)
            {
                bool left = i % 2 == 0;
                float z = Mathf.Lerp(z0 + 3f, z1 - 3f, (i + 0.5f) / count);
                if (!left && z > 121f && z < 132f) left = true;
                float x = (width / 2f - 1.4f - Rand(0f, 2.5f)) * (left ? -1f : 1f);
                Cell(new Vector3(x, y, z));
            }
        }

        /// <summary>The food pipe (oesophagus): a side path off the throat that ends in a dead end.</summary>
        static void FoodPipe(Transform parent, Vector3 from, Vector3 to)
        {
            Corridor(parent, "Food pipe (oesophagus): a dead end", from, to, 5f);
            var d = (to - from); d.y = 0f; d.Normalize();
            var cap = to + d * 0.5f;
            Box(parent, mats.wall, "Food pipe end", new Vector3(cap.x, to.y + H / 2f, cap.z), new Vector3(7f, H, 1f), Quaternion.LookRotation(d));
            var end = new GameObject("Food pipe end (swallowed: viruses lost, commander sent back)");
            end.transform.position = to - d * 3f + Vector3.up * 2f;
            end.transform.rotation = Quaternion.LookRotation(d);
            var pipeEnd = end.AddComponent<FoodPipeEnd>();
            pipeEnd.size = new Vector3(5f, 5f, 6f);
            foodPipeEnds.Add(pipeEnd);
        }

        // The food-pipe ends made while building, so the "sent back to" point can be set on them afterwards.
        static readonly System.Collections.Generic.List<FoodPipeEnd> foodPipeEnds = new System.Collections.Generic.List<FoodPipeEnd>();

        /// <summary>The epiglottis: a flap that drops across the way into the voice box when Ali swallows.</summary>
        static void Epiglottis(Vector3 at)
        {
            var root = new GameObject("Epiglottis (closes when Ali swallows)");
            root.transform.SetParent(moving, false);
            root.transform.position = at;
            var gate = root.AddComponent<SwallowGate>();

            var flap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flap.name = "Epiglottis flap";
            flap.transform.SetParent(root.transform, false);
            flap.transform.localScale = new Vector3(6.4f, H, 0.6f);
            flap.GetComponent<Renderer>().sharedMaterial = mats.ridge;
            Obstacle(flap);
            gate.flap = flap.transform;
            gate.closedPosition = at + Vector3.up * (H / 2f);
            gate.openPosition = at + Vector3.up * (H + H / 2f + 0.5f);   // raised out of the way, above the passage
            flap.transform.position = gate.openPosition;

            // While it's closed, the throat's far end slides everything toward the food pipe (to the right, back).
            var slide = new GameObject("Swallow slide (on only while the flap is closed)");
            slide.transform.SetParent(root.transform, false);
            var dir = new Vector3(9f, 0f, -5f).normalized;
            slide.transform.position = new Vector3(3f, at.y + 0.5f, 129f);
            slide.transform.rotation = Quaternion.LookRotation(dir);
            slide.AddComponent<BoxCollider>().size = new Vector3(12f, 1f, 16f);
            var zone = slide.AddComponent<MucusZone>();
            zone.metresPerStrand = 0f; zone.metresPerCloud = 0f;
            gate.slide = zone;

            var shadow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shadow.name = "Swallow warning (shadow)";
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.position = new Vector3(0f, at.y + 0.03f, 131f);
            shadow.transform.localScale = new Vector3(8f, 0.02f, 5f);
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.GetComponent<Renderer>().sharedMaterial = CoreTestSetup.Mat("Swallow shadow", new Color(0.05f, 0f, 0.02f));
            gate.shadow = shadow.GetComponent<Renderer>();
        }

        /// <summary>The vocal folds: two blocks across the voice box that open and close with the breath.</summary>
        static void VocalFoldsAt(Vector3 at, float roomWidth)
        {
            var root = new GameObject("Vocal folds (open on the in-breath, shut when Ali talks)");
            root.transform.SetParent(moving, false);
            root.transform.position = at + Vector3.up * 1.6f;
            var folds = root.AddComponent<VocalFolds>();
            folds.foldWidth = roomWidth / 2f;
            Transform Fold(string name, float x)
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Cube);
                f.name = name;
                f.transform.SetParent(root.transform, false);
                f.transform.localScale = new Vector3(roomWidth / 2f, 3.2f, 3f);
                f.transform.localPosition = new Vector3(x, 0f, 0f);
                f.GetComponent<Renderer>().sharedMaterial = mats.ridge;
                Obstacle(f);
                return f.transform;
            }
            folds.left = Fold("Vocal fold (left)", -roomWidth / 2f);
            folds.right = Fold("Vocal fold (right)", roomWidth / 2f);
        }

        /// <summary>A moving NavMesh obstacle: units walk around it, or wait while it blocks the way.</summary>
        static void Obstacle(GameObject go)
        {
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            o.size = Vector3.one;   // the object's scale makes it the right size
            o.carving = true;
            o.carveOnlyStationary = false;
        }

        /// <summary>The heart, next to the left main bronchus's outer wall: it swells with each beat.</summary>
        static void Heart(Transform wall, Vector3 a, Vector3 b, float width)
        {
            var d = b - a; d.y = 0f; d.Normalize();
            var right = Vector3.Cross(Vector3.up, d);
            var mid = (a + b) / 2f;
            var root = new GameObject("Heart (beats next to the left main bronchus)");
            root.transform.SetParent(moving, false);
            root.transform.position = mid - right * (width / 2f + 4f) + Vector3.up * 3f;
            var look = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            look.name = "Heart (look)";
            look.transform.SetParent(root.transform, false);
            look.transform.localScale = new Vector3(7.5f, 6.5f, 9f);
            Object.DestroyImmediate(look.GetComponent<Collider>());
            look.GetComponent<Renderer>().sharedMaterial = CoreTestSetup.Mat("Heart", new Color(0.75f, 0.08f, 0.12f));
            var heart = root.AddComponent<HeartWall>();
            heart.look = look.transform;
            heart.wall = wall != null ? wall.GetComponent<Collider>() : null;
            if (wall == null) Debug.LogWarning("Flu v2: couldn't find the left main bronchus's outer wall for the heart.");
        }

        /// <summary>Round sacs along an air-sac chamber's walls that swell and shrink with the breath (look only).</summary>
        static void BreathingSacs(string name, Vector3 c, Vector3 d, float size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(moving, false);
            var room = root.AddComponent<InflatingRoom>();
            var right = Vector3.Cross(Vector3.up, d);
            float half = size / 2f;
            for (int i = 0; i < 6; i++)
            {
                float along = Mathf.Lerp(-half + 2.5f, half - 2.5f, (i / 2) / 2f);
                var p = c + d * along + right * (i % 2 == 0 ? -1f : 1f) * (half + 0.6f);
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "Alveolus (breathes)";
                s.transform.SetParent(root.transform, false);
                s.transform.position = new Vector3(p.x, c.y + 3.2f, p.z);
                s.transform.localScale = new Vector3(3.2f, 4.5f, 3.2f);
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.GetComponent<Renderer>().sharedMaterial = mats.ridge;
                room.parts.Add(s.transform);
            }
        }

        /// <summary>A marked grapple point: a pink glow on a receptor-rich spot that the hook snaps to.</summary>
        static void Grapple(Transform parent, Vector3 at)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "Grapple point (sialic acid receptors)";
            g.transform.SetParent(parent, false);
            g.transform.position = at;
            g.transform.localScale = Vector3.one * 0.9f;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            var m = CoreTestSetup.Mat("Grapple point", new Color(1f, 0.45f, 0.8f));
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.9f, 0.25f, 0.6f));
                EditorUtility.SetDirty(m);
            }
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.AddComponent<GrapplePoint>();
        }
    }
}
